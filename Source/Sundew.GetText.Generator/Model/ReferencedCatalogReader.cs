// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ReferencedCatalogReader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Model;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;

/// <summary>
/// Finds the referenced assemblies whose generated Texts registers catalogs: the generator marks them with
/// <c>[assembly: AssemblyMetadata("Sundew.GetText.Catalogs", domain)]</c>.
/// </summary>
/// <remarks>
/// Every referenced assembly is read, direct and transitive: a reference assembly keeps the assembly's attributes, but not always its
/// reference to Sundew.GetText, so that reference cannot narrow the search. The attributes of a referenced assembly are read once per
/// assembly symbol, and the compiler keeps those symbols while the references do not change.
/// </remarks>
internal static class ReferencedCatalogReader
{
    /// <summary>The key of the AssemblyMetadataAttribute that marks an assembly whose module initializer registers catalogs.</summary>
    public const string MarkerKey = "Sundew.GetText.Catalogs";

    private const string AssemblyMetadataAttributeName = "System.Reflection.AssemblyMetadataAttribute";
    private const string ObsoleteAttributeName = "System.ObsoleteAttribute";
    private const string ExperimentalAttributeName = "System.Diagnostics.CodeAnalysis.ExperimentalAttribute";
    private const string RequiresPreviewFeaturesAttributeName = "System.Runtime.Versioning.RequiresPreviewFeaturesAttribute";
    private const string EmbeddedAttributeName = "Microsoft.CodeAnalysis.EmbeddedAttribute";
    private const string CompilerFeatureRequiredAttributeName = "System.Runtime.CompilerServices.CompilerFeatureRequiredAttribute";
    private const string GlobalAlias = "global";

    /// <summary>
    /// Reads the marked assemblies, ordered by name.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="diagnostics">Receives SGT1004 for a marked assembly that this assembly cannot name a type of.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The marked assemblies.</returns>
    public static EquatableArray<ReferencedCatalog> Read(Compilation compilation, ImmutableArray<DiagnosticInfo>.Builder diagnostics, CancellationToken cancellationToken)
    {
        var found = new List<ReferencedCatalog>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var domain = GetMarkedDomain(assembly);
            if (domain is null || !seen.Add(assembly.Identity.Name))
            {
                continue;
            }

            var typeName = IsNamedThroughGlobal(compilation, assembly) && !RequiresOptIn(assembly)
                ? FindType(compilation, assembly.GlobalNamespace, string.Empty, cancellationToken)
                : null;
            if (typeName is null)
            {
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.ReferencedCatalogsWithoutType, null, assembly.Identity.Name));
                continue;
            }

            found.Add(new ReferencedCatalog(assembly.Identity.Name, domain, typeName));
        }

        return new EquatableArray<ReferencedCatalog>(found.OrderBy(x => x.AssemblyName, StringComparer.Ordinal).ToImmutableArray());
    }

    /// <summary>
    /// Gets the domain whose catalogs an assembly registers.
    /// </summary>
    /// <param name="assembly">The assembly.</param>
    /// <returns>The domain, or <see langword="null"/> when the assembly has no generated Texts.</returns>
    public static string? GetMarkedDomain(IAssemblySymbol assembly)
    {
        foreach (var attribute in assembly.GetAttributes())
        {
            if (attribute.ConstructorArguments.Length == 2
                && attribute.ConstructorArguments[0].Value is MarkerKey
                && attribute.AttributeClass?.ToDisplayString() == AssemblyMetadataAttributeName)
            {
                return attribute.ConstructorArguments[1].Value as string ?? string.Empty;
            }
        }

        return null;
    }

    // A reference with aliases only (extern alias) is not reachable through global::.
    private static bool IsNamedThroughGlobal(Compilation compilation, IAssemblySymbol assembly)
    {
        var aliases = compilation.GetMetadataReference(assembly)?.Properties.Aliases ?? ImmutableArray<string>.Empty;
        return aliases.IsDefaultOrEmpty || aliases.Contains(GlobalAlias);
    }

    // Naming any type of such an assembly is an error by default: [Experimental] on the assembly or its module (EXP...), and
    // [RequiresPreviewFeatures] (CA2252) in a project without preview features.
    private static bool RequiresOptIn(IAssemblySymbol assembly)
    {
        return HasOptInAttribute(assembly.GetAttributes()) || assembly.Modules.Any(x => HasOptInAttribute(x.GetAttributes()));
    }

    private static bool HasOptInAttribute(ImmutableArray<AttributeData> attributes)
    {
        return HasAttribute(attributes, ExperimentalAttributeName) || HasAttribute(attributes, RequiresPreviewFeaturesAttributeName);
    }

    /// <summary>
    /// Finds the first type, by ordinal name, namespace by namespace, that this assembly can name in <c>typeof</c> without a diagnostic.
    /// </summary>
    private static string? FindType(Compilation compilation, INamespaceSymbol @namespace, string prefix, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        foreach (var type in @namespace.GetTypeMembers().OrderBy(x => x.MetadataName, StringComparer.Ordinal))
        {
            if (CanName(compilation, type, prefix + type.MetadataName))
            {
                return type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            }
        }

        // A namespace C# cannot name, such as one an IL compiler wrote.
        foreach (var child in @namespace.GetNamespaceMembers().Where(x => x.CanBeReferencedByName).OrderBy(x => x.MetadataName, StringComparer.Ordinal))
        {
            var typeName = FindType(compilation, child, prefix + child.MetadataName + ".", cancellationToken);
            if (typeName is not null)
            {
                return typeName;
            }
        }

        return null;
    }

    private static bool CanName(Compilation compilation, INamedTypeSymbol type, string metadataName)
    {
        // CanBeReferencedByName: a name that is a C# identifier, unlike Avalonia's public CompiledAvaloniaXaml.!AvaloniaResources.
        if (type.DeclaredAccessibility != Accessibility.Public || type.Arity != 0 || !type.CanBeReferencedByName || !compilation.IsSymbolAccessibleWithin(type, compilation.Assembly))
        {
            return false;
        }

        var attributes = type.GetAttributes();
        if (HasAttribute(attributes, ObsoleteAttributeName)
            || HasOptInAttribute(attributes)
            || HasAttribute(attributes, EmbeddedAttributeName)
            || HasAttribute(attributes, CompilerFeatureRequiredAttributeName))
        {
            return false;
        }

        // Null when another assembly, or this one, declares a type of the same name: global:: would then not name this one alone.
        return SymbolEqualityComparer.Default.Equals(compilation.GetTypeByMetadataName(metadataName), type);
    }

    private static bool HasAttribute(ImmutableArray<AttributeData> attributes, string name)
    {
        return attributes.Any(x => x.AttributeClass?.ToDisplayString() == name);
    }
}
