// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationDomains.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Analysis;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Sundew.GetText.Generator.Model;

/// <summary>
/// What a compilation tells about the domains that the wrapper methods of other projects look their texts up in.
/// </summary>
internal sealed class LocalizationDomains
{
    private const string DomainWord = "domain";
    private const string LocalizationDomainAttributeName = "Sundew.GetText.LocalizationDomainAttribute";
    private readonly Compilation compilation;
    private readonly string ownDomain;
    private readonly Lazy<HashSet<string>?> registeredDomains;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizationDomains"/> class.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    public LocalizationDomains(Compilation compilation)
    {
        this.compilation = compilation;
        this.ownDomain = ReferencedCatalogReader.GetMarkedDomain(compilation.Assembly) ?? GetDeclaredDomain(compilation.Assembly) ?? compilation.AssemblyName ?? string.Empty;
        this.registeredDomains = new Lazy<HashSet<string>?>(this.GetRegisteredDomains);
    }

    /// <summary>
    /// Gets the domain of another project, when a text of this project is certainly not found in it.
    /// </summary>
    /// <param name="assembly">The assembly of the other project.</param>
    /// <returns>
    /// The domain, or <see langword="null"/> when the assembly has none of its own, when it is also this project's, or when this project
    /// registers catalogs for it, or for a domain that is no constant and so may be this one.
    /// </returns>
    public string? GetOtherDomain(IAssemblySymbol assembly)
    {
        var domain = ReferencedCatalogReader.GetMarkedDomain(assembly);
        return domain is null || domain == this.ownDomain || this.registeredDomains.Value?.Contains(domain) != false ? null : domain;
    }

    /// <summary>
    /// Determines whether a type may be told at run time which domain its methods use, such as with <c>Strings.Domain = "App"</c> or
    /// <c>Strings.Initialize(domain)</c>.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> if it may.</returns>
    public static bool MayBeGivenADomain(INamedTypeSymbol type)
    {
        return type.GetMembers().Any(x => x switch
        {
            IFieldSymbol field => !field.IsConst && !field.IsReadOnly && NamesADomain(field),
            IPropertySymbol property => property.SetMethod is not null && NamesADomain(property),
            IMethodSymbol { MethodKind: MethodKind.Ordinary, Parameters.IsEmpty: false } method => NamesADomain(method) || (method.ReturnsVoid && method.Parameters.Any(NamesADomain)),
            _ => false,
        });
    }

    // A project without a generated Texts has no marker.
    private static string? GetDeclaredDomain(IAssemblySymbol assembly)
    {
        return assembly.GetAttributes()
            .Where(x => x.AttributeClass?.ToDisplayString() == LocalizationDomainAttributeName && x.ConstructorArguments.Length == 1)
            .Select(x => x.ConstructorArguments[0].Value as string)
            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));
    }

    private static bool NamesADomain(ISymbol symbol)
    {
        return symbol.Name.IndexOf(DomainWord, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // LocalizationManager.RegisterCatalogs("Library", ...), or null when a domain is no constant. Looked for only when a call is about to be reported.
    private HashSet<string>? GetRegisteredDomains()
    {
        var domains = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tree in this.compilation.SyntaxTrees)
        {
            SemanticModel? semanticModel = null;
            foreach (var invocation in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                if (CallSyntax.GetMethodName(invocation.Expression, out _) != "RegisterCatalogs")
                {
                    continue;
                }

                var arguments = invocation.ArgumentList.Arguments;
                var argument = arguments.FirstOrDefault(x => x.NameColon?.Name.Identifier.ValueText == DomainWord) ?? arguments.FirstOrDefault();
                semanticModel ??= this.compilation.GetSemanticModel(tree);
                if (argument is null
                    || semanticModel.GetSymbolInfo(invocation).Symbol is not IMethodSymbol { ContainingType.Name: "LocalizationManager" })
                {
                    continue;
                }

                if (semanticModel.GetConstantValue(argument.Expression) is not { HasValue: true, Value: string domain })
                {
                    return null;
                }

                domains.Add(domain);
            }
        }

        return domains;
    }
}
