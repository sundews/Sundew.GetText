// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WinUILocalizationGenerator.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator;

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Sundew.GetText.WinUI.Generator.Emit;
using Sundew.GetText.WinUI.Generator.Model;
using Sundew.GetText.WinUI.Generator.Resolution;
using Sundew.GetText.WinUI.Generator.Xaml;

/// <summary>
/// Generates, in every project that references Sundew.GetText.WinUI, the table of the properties {sgt:Localize} and {sgt:Plural} keep live
/// (decision 18), the argument names of each XAML file (route 1), a library's own {l:Localize} and {l:Plural} (decision 25) and an
/// application's domain, and checks the XAML.
/// </summary>
/// <remarks>
/// WinUI compiles the C# twice: XamlPreCompile (pass 1, before the XAML compiler's pass 2) and CoreCompile; the generator runs in both. Every
/// source is emitted in both passes, because the XAML compiler resolves {l:Localize} from the pass 1 assembly, but diagnostics are reported
/// in CoreCompile only: an error in pass 1 makes the XAML compiler run pass 2 without the local assembly (WMC1509 and a cascade).
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class WinUILocalizationGenerator : IIncrementalGenerator
{
    /// <summary>The tracking name of the options step.</summary>
    internal const string OptionsStep = "Options";

    /// <summary>The tracking name of the per-file XAML step.</summary>
    internal const string XamlFileStep = "XamlFile";

    /// <summary>The tracking name of the project step.</summary>
    internal const string ProjectStep = "Project";

    /// <summary>The tracking name of the resolve step.</summary>
    internal const string ResolveStep = "Resolve";

    private const string UriMetadata = "build_metadata.AdditionalFiles.SundewGetTextUri";
    private const string IsApplicationMetadata = "build_metadata.AdditionalFiles.SundewGetTextIsApplication";

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var options = context.AnalyzerConfigOptionsProvider
            .Select(static (provider, _) => WinUIGeneratorOptions.From(provider.GlobalOptions))
            .WithTrackingName(OptionsStep);
        var files = context.AdditionalTextsProvider
            .Where(static text => text.Path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
            .Combine(context.AnalyzerConfigOptionsProvider)
            .Select(static (input, cancellationToken) =>
            {
                var fileOptions = input.Right.GetOptions(input.Left);
                fileOptions.TryGetValue(UriMetadata, out var uri);
                fileOptions.TryGetValue(IsApplicationMetadata, out var isApplication);
                return XamlFileScanner.Scan(
                    input.Left.Path,
                    input.Left.GetText(cancellationToken)?.ToString(),
                    string.IsNullOrWhiteSpace(uri) ? null : uri!.Trim(),
                    string.Equals(isApplication?.Trim(), "true", StringComparison.OrdinalIgnoreCase));
            })
            .WithTrackingName(XamlFileStep);
        var project = context.CompilationProvider
            .Combine(options)
            .Select(static (input, cancellationToken) => ProjectFactsReader.Read(input.Left, input.Right, cancellationToken))
            .WithTrackingName(ProjectStep);
        var result = files.Collect()
            .Combine(project)
            .Combine(options)
            .Combine(context.CompilationProvider)
            .Select(static (input, cancellationToken) => WinUIResolver.Resolve(input.Left.Left.Left, input.Left.Left.Right, input.Left.Right, input.Right, cancellationToken))
            .WithTrackingName(ResolveStep);

        context.RegisterSourceOutput(result, static (productionContext, generation) => Emit(productionContext, generation));
    }

    private static void Emit(SourceProductionContext context, WinUIGenerationResult result)
    {
        if (!result.Facts.HasRuntime)
        {
            return;
        }

        if (!result.Facts.IsXamlPass1)
        {
            foreach (var diagnostic in result.Diagnostics)
            {
                context.ReportDiagnostic(diagnostic.ToDiagnostic());
            }
        }

        var extensions = SourceEmitter.EmitExtensions(result);
        if (extensions != null)
        {
            context.AddSource(SourceEmitter.ExtensionsHintName, extensions);
        }

        // The tables register in module initializers.
        if (!result.Facts.HasModuleInitializer)
        {
            return;
        }

        if (result.Properties.Count != 0)
        {
            context.AddSource(SourceEmitter.PropertiesHintName, SourceEmitter.EmitProperties(result));
        }

        if (result.Roots.Count != 0)
        {
            context.AddSource(SourceEmitter.ArgumentNamesHintName, SourceEmitter.EmitArgumentNames(result));
        }
    }
}
