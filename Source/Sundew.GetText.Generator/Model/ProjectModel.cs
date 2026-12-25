// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProjectModel.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Model;

using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Sundew.GetText.Generator.Naming;

/// <summary>
/// What the generator needs to know about the project, computed once per compilation and compared by value.
/// </summary>
/// <param name="Namespace">The sanitized root namespace, where the generated classes go; empty for the global namespace.</param>
/// <param name="Domain">The catalog domain.</param>
/// <param name="EmitTexts">Whether the Texts class is generated.</param>
/// <param name="EmitGlobalUsing">Whether the global using static of Texts is generated.</param>
/// <param name="EnumTexts">Whether enum texts are generated.</param>
/// <param name="PluralRules">Whether plural formulas are generated.</param>
/// <param name="EmitModuleInitializerPolyfill">Whether ModuleInitializerAttribute is emitted when a module initializer is generated.</param>
/// <param name="EmitCallerArgumentExpressionPolyfill">Whether CallerArgumentExpressionAttribute, which the plurals of Texts use, is emitted.</param>
/// <param name="ReferencedCatalogs">The referenced assemblies whose module initializers this assembly's module initializer runs, so their catalogs are registered before their code runs; empty when SundewGetTextReferencedCatalogs is off.</param>
/// <param name="DeclareEmbeddedAttribute">Whether Microsoft.CodeAnalysis.EmbeddedAttribute, which marks the polyfills, is declared with them; false when the compilation can already see one.</param>
/// <param name="Aliases">The wrapper methods generated into Texts besides the shorthand.</param>
/// <param name="Diagnostics">Diagnostics about the project.</param>
internal sealed record ProjectModel(
    string Namespace,
    string Domain,
    bool EmitTexts,
    bool EmitGlobalUsing,
    bool EnumTexts,
    bool PluralRules,
    bool EmitModuleInitializerPolyfill,
    bool EmitCallerArgumentExpressionPolyfill,
    EquatableArray<ReferencedCatalog> ReferencedCatalogs,
    bool DeclareEmbeddedAttribute,
    EquatableArray<GeneratedAlias> Aliases,
    EquatableArray<DiagnosticInfo> Diagnostics)
{
    /// <summary>The metadata name of the localization manager, whose presence means the core is referenced.</summary>
    public const string LocalizationManagerName = "Sundew.GetText.LocalizationManager";

    private const string LocalizationDomainAttributeName = "Sundew.GetText.LocalizationDomainAttribute";
    private const string EmbeddedAttributeName = "Microsoft.CodeAnalysis.EmbeddedAttribute";
    private const string TextsName = "Texts";

    /// <summary>
    /// Creates the model.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="options">The options.</param>
    /// <param name="languageVersion">The language version.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The model.</returns>
    public static ProjectModel Create(Compilation compilation, GeneratorOptions options, LanguageVersion languageVersion, CancellationToken cancellationToken)
    {
        var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();
        var hasCore = compilation.GetTypeByMetadataName(LocalizationManagerName) is not null;
        var @namespace = ProjectNamespace.Get(options.RootNamespace, options.ProjectName, options.TargetAssemblyProjectName, compilation.AssemblyName ?? string.Empty);
        var domain = compilation.AssemblyName ?? string.Empty;
        var validDomain = domain.Trim().Length != 0;
        if (!hasCore)
        {
            return Nothing(@namespace, domain, EquatableArray<DiagnosticInfo>.Empty);
        }

        if (languageVersion < LanguageVersion.CSharp10)
        {
            // C# 10 or later is required. Projects that did not import the props (transitive consumers) stay silent.
            var requested = options.Texts || options.EnumTexts || options.PluralRules;
            return Nothing(
                @namespace,
                domain,
                requested ? new EquatableArray<DiagnosticInfo>(ImmutableArray.Create(DiagnosticInfo.Create(Generator.Diagnostics.RequiresCSharp10, null, languageVersion.ToDisplayString()))) : EquatableArray<DiagnosticInfo>.Empty);
        }

        foreach (var attribute in compilation.Assembly.GetAttributes())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (attribute.AttributeClass?.ToDisplayString() != LocalizationDomainAttributeName)
            {
                continue;
            }

            var value = attribute.ConstructorArguments.Length == 1 ? attribute.ConstructorArguments[0].Value as string : null;
            if (string.IsNullOrWhiteSpace(value))
            {
                validDomain = false;
                diagnostics.Add(DiagnosticInfo.Create(Generator.Diagnostics.InvalidDomain, attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation()));
            }
            else
            {
                domain = value!;
                validDomain = true;
            }
        }

        var emitTexts = options.Texts && validDomain;
        INamedTypeSymbol? texts = null;
        if (emitTexts)
        {
            texts = compilation.Assembly.GetTypeByMetadataName(@namespace.Length == 0 ? TextsName : @namespace.Replace("@", string.Empty) + "." + TextsName);
            if (texts is not null && !IsPartialClass(texts, cancellationToken))
            {
                emitTexts = false;
                diagnostics.Add(DiagnosticInfo.Create(Generator.Diagnostics.TextsNotPartial, texts.Locations.FirstOrDefault(), texts.ToDisplayString()));
            }
        }

        // Without Texts because of an error, that error says enough.
        var aliases = emitTexts || !options.Texts ? GeneratedAliasReader.Read(options.GeneratedAliases, options.Texts, options.GlobalUsing, texts, diagnostics) : EquatableArray<GeneratedAlias>.Empty;
        var referencedCatalogs = options.ReferencedCatalogs ? ReferencedCatalogReader.Read(compilation, diagnostics, cancellationToken) : EquatableArray<ReferencedCatalog>.Empty;
        var emitModuleInitializerPolyfill = options.ModuleInitializerPolyfill == PolyfillMode.Always
            || (options.ModuleInitializerPolyfill == PolyfillMode.Auto && !IsTypeAccessible(compilation, GeneratorOptions.ModuleInitializerAttributeName) && !options.PolySharpWillGenerateModuleInitializer);
        var emitCallerArgumentExpressionPolyfill = emitTexts
            && (options.CallerArgumentExpressionPolyfill == PolyfillMode.Always
                || (options.CallerArgumentExpressionPolyfill == PolyfillMode.Auto && !IsTypeAccessible(compilation, GeneratorOptions.CallerArgumentExpressionAttributeName) && !options.PolySharpWillGenerateCallerArgumentExpression));
        return new ProjectModel(
            @namespace,
            domain,
            emitTexts,
            emitTexts && options.GlobalUsing,
            options.EnumTexts && validDomain,
            options.PluralRules,
            emitModuleInitializerPolyfill,
            emitCallerArgumentExpressionPolyfill,
            referencedCatalogs,
            (emitModuleInitializerPolyfill || emitCallerArgumentExpressionPolyfill) && !IsTypeAccessible(compilation, EmbeddedAttributeName),
            aliases,
            new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
    }

    private static ProjectModel Nothing(string @namespace, string domain, EquatableArray<DiagnosticInfo> diagnostics)
    {
        return new ProjectModel(@namespace, domain, false, false, false, false, false, false, EquatableArray<ReferencedCatalog>.Empty, false, EquatableArray<GeneratedAlias>.Empty, diagnostics);
    }

    private static bool IsPartialClass(INamedTypeSymbol type, CancellationToken cancellationToken)
    {
        return type.TypeKind == TypeKind.Class
            && type.DeclaringSyntaxReferences.Any(x => x.GetSyntax(cancellationToken) is TypeDeclarationSyntax declaration && declaration.Modifiers.Any(SyntaxKind.PartialKeyword));
    }

    /// <summary>
    /// Determines whether code of the compilation can use the type: declared in it, or accessible in a referenced assembly and not hidden by
    /// <c>Microsoft.CodeAnalysis.EmbeddedAttribute</c>. The compiler never binds to an embedded type of another assembly, so the internal
    /// polyfills of a library (Sundew.GetText's and PolySharp's are embedded, as is the EmbeddedAttribute declared for them) do not count
    /// even when the library gives this assembly access to its internals.
    /// </summary>
    private static bool IsTypeAccessible(Compilation compilation, string metadataName)
    {
        return compilation.GetTypesByMetadataName(metadataName).Any(x =>
            SymbolEqualityComparer.Default.Equals(x.ContainingAssembly, compilation.Assembly)
            || (compilation.IsSymbolAccessibleWithin(x, compilation.Assembly) && !IsEmbedded(x)));
    }

    private static bool IsEmbedded(INamedTypeSymbol type)
    {
        // An EmbeddedAttribute of another assembly is internal there, and the compiler embeds it whether or not its source says so.
        return (type.DeclaredAccessibility != Accessibility.Public && type.ToDisplayString() == EmbeddedAttributeName)
            || type.GetAttributes().Any(x => x.AttributeClass?.ToDisplayString() == EmbeddedAttributeName);
    }
}
