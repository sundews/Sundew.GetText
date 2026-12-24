// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationGenerator.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Sundew.GetText.Generator.Emit;
using Sundew.GetText.Generator.Model;
using Sundew.GetText.Generator.Po;

/// <summary>
/// Generates, in every project that references Sundew.GetText directly, the Texts class with its domain, the shorthand and the catalog registration,
/// the global using static of it, the texts of [LocalizedEnum] enums, the registration of the referenced assemblies' catalogs and, optionally,
/// C# methods for the plural formulas of the project's .po files.
/// </summary>
/// <remarks>
/// Every pipeline turns symbols and files into records of strings before its output, so its steps cache; diagnostics travel as <see cref="DiagnosticInfo"/>.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class LocalizationGenerator : IIncrementalGenerator
{
    /// <summary>The tracking name of the options step.</summary>
    internal const string OptionsStep = "Options";

    /// <summary>The tracking name of the project step.</summary>
    internal const string ProjectStep = "Project";

    /// <summary>The tracking name of the per-enum step.</summary>
    internal const string EnumStep = "LocalizedEnum";

    /// <summary>The tracking name of the collected enums step.</summary>
    internal const string EnumsStep = "EnumTexts";

    /// <summary>The tracking name of the [Localized] member check.</summary>
    internal const string LocalizedMemberStep = "LocalizedMember";

    /// <summary>The tracking name of the .po header step.</summary>
    internal const string PoHeaderStep = "PoHeader";

    /// <summary>The tracking name of the per-file formula step.</summary>
    internal const string PluralFormulaStep = "PluralFormula";

    /// <summary>The tracking name of the collected formulas step.</summary>
    internal const string PluralFormulasStep = "PluralFormulas";

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var options = context.AnalyzerConfigOptionsProvider
            .Select(static (provider, _) => GeneratorOptions.From(provider.GlobalOptions))
            .WithTrackingName(OptionsStep);
        var languageVersion = context.ParseOptionsProvider
            .Select(static (parseOptions, _) => parseOptions is CSharpParseOptions csharpParseOptions ? csharpParseOptions.LanguageVersion : LanguageVersion.Latest);
        var project = context.CompilationProvider
            .Combine(options)
            .Combine(languageVersion)
            .Select(static (input, cancellationToken) => ProjectModel.Create(input.Left.Left, input.Left.Right, input.Right, cancellationToken))
            .WithTrackingName(ProjectStep);

        var enums = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                EnumModel.LocalizedEnumAttributeName,
                static (node, _) => node is EnumDeclarationSyntax,
                static (attributeContext, cancellationToken) => EnumModel.Create((INamedTypeSymbol)attributeContext.TargetSymbol, cancellationToken))
            .WithTrackingName(EnumStep)
            .Collect()
            .Select(static (models, _) => new EquatableArray<EnumModel>(models))
            .WithTrackingName(EnumsStep);
        var strayLocalized = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                EnumModel.LocalizedAttributeName,
                static (node, _) => node is EnumMemberDeclarationSyntax,
                static (attributeContext, _) => CheckLocalizedMember(attributeContext.TargetSymbol))
            .WithTrackingName(LocalizedMemberStep)
            .Where(static diagnostic => diagnostic is not null)
            .Collect()
            .Select(static (diagnostics, _) => new EquatableArray<DiagnosticInfo>(diagnostics.Select(x => x!).ToImmutableArray()));

        var pluralRulesEnabled = project.Select(static (model, _) => model.PluralRules);
        var formulas = context.AdditionalTextsProvider
            .Where(static text => text.Path.EndsWith(".po", StringComparison.OrdinalIgnoreCase))
            .Combine(pluralRulesEnabled)
            .Where(static input => input.Right)
            .Select(static (input, cancellationToken) => PoHeaderReader.Read(input.Left.Path, input.Left.GetText(cancellationToken), cancellationToken))
            .WithTrackingName(PoHeaderStep)
            .Select(static (header, _) => PluralFormulaModel.Create(header))
            .WithTrackingName(PluralFormulaStep)
            .Collect()
            .Select(static (models, _) => new EquatableArray<PluralFormulaModel>(models))
            .WithTrackingName(PluralFormulasStep);

        var generatesEnums = project.Combine(enums).Select(static (input, _) => input.Left.EnumTexts && input.Right.Any(x => x.IsGenerated));
        var generatesPluralRules = project.Combine(formulas).Select(static (input, _) => input.Left.PluralRules && input.Right.Any(x => x.Expression is not null));

        context.RegisterSourceOutput(
            project.Combine(generatesEnums).Combine(generatesPluralRules),
            static (productionContext, input) => EmitProject(productionContext, input.Left.Left, input.Left.Right, input.Right));
        context.RegisterSourceOutput(
            project.Combine(enums).Combine(strayLocalized),
            static (productionContext, input) => EmitEnums(productionContext, input.Left.Left, input.Left.Right, input.Right));
        context.RegisterSourceOutput(
            project.Combine(formulas),
            static (productionContext, input) => EmitPluralRules(productionContext, input.Left, input.Right));
    }

    private static DiagnosticInfo? CheckLocalizedMember(ISymbol member)
    {
        var type = member.ContainingType;
        if (type is null || type.TypeKind != TypeKind.Enum || type.GetAttributes().Any(x => x.AttributeClass?.ToDisplayString() == EnumModel.LocalizedEnumAttributeName))
        {
            return null;
        }

        return DiagnosticInfo.Create(Diagnostics.LocalizedWithoutLocalizedEnum, member.Locations.FirstOrDefault(), member.Name, type.ToDisplayString());
    }

    private static void EmitProject(SourceProductionContext context, ProjectModel project, bool generatesEnums, bool generatesPluralRules)
    {
        foreach (var diagnostic in project.Diagnostics)
        {
            context.ReportDiagnostic(diagnostic.ToDiagnostic());
        }

        if (project.EmitTexts)
        {
            AddSource(context, TextsEmitter.HintName, TextsEmitter.Emit(project));
            if (project.EmitGlobalUsing)
            {
                AddSource(context, TextsEmitter.GlobalUsingHintName, TextsEmitter.EmitGlobalUsing(project));
            }
        }

        if (project.ReferencedCatalogs.Count != 0)
        {
            AddSource(context, ReferencedCatalogsEmitter.HintName, ReferencedCatalogsEmitter.Emit(project));
        }

        // Texts, the enum texts, the plural formulas and the referenced catalogs each register in a module initializer.
        var emitModuleInitializer = project.EmitModuleInitializerPolyfill && (project.EmitTexts || generatesEnums || generatesPluralRules || project.ReferencedCatalogs.Count != 0);
        if (emitModuleInitializer)
        {
            AddSource(context, PolyfillEmitter.ModuleInitializerHintName, PolyfillEmitter.EmitModuleInitializer());
        }

        if (project.EmitCallerArgumentExpressionPolyfill)
        {
            AddSource(context, PolyfillEmitter.CallerArgumentExpressionHintName, PolyfillEmitter.EmitCallerArgumentExpression());
        }

        if (project.DeclareEmbeddedAttribute && (emitModuleInitializer || project.EmitCallerArgumentExpressionPolyfill))
        {
            AddSource(context, PolyfillEmitter.EmbeddedAttributeHintName, PolyfillEmitter.EmitEmbeddedAttribute());
        }
    }

    private static void EmitEnums(SourceProductionContext context, ProjectModel project, EquatableArray<EnumModel> enums, EquatableArray<DiagnosticInfo> strayLocalized)
    {
        if (!project.EnumTexts)
        {
            return;
        }

        foreach (var diagnostic in strayLocalized.Concat(enums.SelectMany(x => x.Diagnostics)))
        {
            context.ReportDiagnostic(diagnostic.ToDiagnostic());
        }

        var generated = enums.Where(x => x.IsGenerated).ToList();
        if (generated.Count != 0)
        {
            AddSource(context, EnumTextsEmitter.HintName, EnumTextsEmitter.Emit(project, generated));
        }
    }

    private static void EmitPluralRules(SourceProductionContext context, ProjectModel project, EquatableArray<PluralFormulaModel> formulas)
    {
        if (!project.PluralRules)
        {
            return;
        }

        var generated = new List<PluralFormulaModel>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var formula in formulas)
        {
            if (formula.Diagnostic is not null)
            {
                context.ReportDiagnostic(formula.Diagnostic.ToDiagnostic());
            }

            if (formula.Expression is not null && seen.Add(formula.Canonical!))
            {
                generated.Add(formula);
            }
        }

        if (generated.Count != 0)
        {
            AddSource(context, PluralRulesEmitter.HintName, PluralRulesEmitter.Emit(project, generated));
        }
    }

    private static void AddSource(SourceProductionContext context, string hintName, string source)
    {
        context.AddSource(hintName, SourceText.From(source, Encoding.UTF8));
    }
}
