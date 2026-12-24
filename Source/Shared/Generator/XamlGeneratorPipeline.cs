// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlGeneratorPipeline.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator;

using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Sundew.GetText.Xaml.Generator.Emit;
using Sundew.GetText.Xaml.Generator.Model;
using Sundew.GetText.Xaml.Generator.Resolution;
using Sundew.GetText.Xaml.Generator.Xaml;

/// <summary>
/// The incremental pipeline of the WPF and Avalonia generators: the options, each XAML file, the project facts, the targets that
/// are translated once, and the result, which holds the diagnostics and what to emit.
/// </summary>
internal static class XamlGeneratorPipeline
{
    /// <summary>The tracking name of the options step.</summary>
    public const string OptionsStep = "Options";

    /// <summary>The tracking name of the per-file XAML step.</summary>
    public const string XamlFileStep = "XamlFile";

    /// <summary>The tracking name of the project step.</summary>
    public const string ProjectStep = "Project";

    /// <summary>The tracking name of the step that finds the targets that are translated once.</summary>
    public const string OnceTargetsStep = "OnceTargets";

    /// <summary>The tracking name of the result step.</summary>
    public const string ResultStep = "Result";

    /// <summary>
    /// Builds the pipeline.
    /// </summary>
    /// <param name="context">The generator context.</param>
    /// <param name="platform">The platform.</param>
    /// <param name="isXaml">Whether an additional file is a XAML file of the platform, given its options.</param>
    public static void Initialize(IncrementalGeneratorInitializationContext context, XamlPlatform platform, Func<AdditionalText, AnalyzerConfigOptions, bool> isXaml)
    {
        var dialect = platform.Dialect;
        var options = context.AnalyzerConfigOptionsProvider
            .Select(static (provider, _) => XamlGeneratorOptions.From(provider.GlobalOptions))
            .WithTrackingName(OptionsStep);
        var files = context.AdditionalTextsProvider
            .Combine(context.AnalyzerConfigOptionsProvider)
            .Where(input => isXaml(input.Left, input.Right.GetOptions(input.Left)))
            .Select((input, cancellationToken) => XamlScan.Scan(input.Left.Path, input.Left.GetText(cancellationToken)?.ToString(), dialect))
            .WithTrackingName(XamlFileStep);
        var project = context.CompilationProvider
            .Combine(options)
            .Select(static (input, cancellationToken) => ProjectFactsReader.Read(input.Left, input.Right, cancellationToken))
            .WithTrackingName(ProjectStep);
        var allFiles = files.Collect();
        var onceTargets = allFiles
            .Combine(context.CompilationProvider)
            .Select((input, cancellationToken) => OnceTargetResolver.Resolve(input.Left, input.Right, dialect, cancellationToken))
            .WithTrackingName(OnceTargetsStep);
        var result = allFiles
            .Combine(onceTargets)
            .Combine(project)
            .Combine(options)
            .Select((input, cancellationToken) => XamlResolver.Resolve(input.Left.Left.Left, input.Left.Left.Right, input.Left.Right, input.Right, dialect, cancellationToken))
            .WithTrackingName(ResultStep);

        context.RegisterSourceOutput(result, (productionContext, generation) => Emit(productionContext, generation, platform));
    }

    private static void Emit(SourceProductionContext context, XamlGenerationResult result, XamlPlatform platform)
    {
        if (!result.Facts.HasRuntime)
        {
            return;
        }

        // WPF compiles a temporary assembly before its second markup pass when XAML uses a type of its own project. The extensions are emitted
        // there too, because that pass resolves {l:Localize} from it, but the diagnostics are reported once, by the real compilation.
        if (result.ReportDiagnostics)
        {
            foreach (var diagnostic in result.Diagnostics)
            {
                context.ReportDiagnostic(diagnostic.ToDiagnostic());
            }
        }

        var extensions = ExtensionEmitter.Emit(result, platform);
        if (extensions != null)
        {
            context.AddSource(platform.ExtensionsHintName, extensions);
        }
    }
}
