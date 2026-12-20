// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WinUIGeneratorHarness.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.Base.Notifications;

/// <summary>
/// Builds an in-memory WinUI compilation and runs the WinUI generator on it.
/// </summary>
/// <remarks>
/// References: every trusted platform assembly of the test process (the core and Sundew.Base.Notifications among them), the WinUI and
/// Windows SDK reference assemblies from the NuGet cache, and the built Sundew.GetText.WinUI.dll (real references, not stubs).
/// </remarks>
public static class WinUIGeneratorHarness
{
    private static readonly Lazy<ImmutableArray<MetadataReference>> References = new(() =>
    {
        var paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries).ToList();
        paths.Add(typeof(LocalizationManager).Assembly.Location);
        paths.Add(typeof(Subscription).Assembly.Location);
        paths.AddRange(GetMetadata("WinUIReferences").Split(';', StringSplitOptions.RemoveEmptyEntries));
        return paths.Distinct(StringComparer.OrdinalIgnoreCase).Select(x => (MetadataReference)MetadataReference.CreateFromFile(x)).ToImmutableArray();
    });

    // The SDK suppresses the assembly unification warnings (WinUI references an older WinRT.Runtime than the Windows SDK projection has).
    private static readonly ImmutableDictionary<string, ReportDiagnostic> SuppressedBySdk = ImmutableDictionary.CreateRange(new[] { KeyValuePair.Create("CS1701", ReportDiagnostic.Suppress), KeyValuePair.Create("CS1702", ReportDiagnostic.Suppress) });

    private static readonly Lazy<MetadataReference> Runtime = new(() => MetadataReference.CreateFromFile(GetMetadata("WinUIRuntime")));

    public static CSharpParseOptions ParseOptions { get; } = new CSharpParseOptions(LanguageVersion.Latest);

    /// <summary>
    /// Runs the generator.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <returns>The result.</returns>
    public static WinUIHarnessResult Run(WinUITestProject project)
    {
        var compilation = CreateCompilation(project, CreateTrees(project));
        var additionalTexts = CreateAdditionalTexts(project);
        var driver = CreateDriver(project, additionalTexts);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var driverDiagnostics);
        return new WinUIHarnessResult(project, compilation, (CSharpCompilation)outputCompilation, driver, driverDiagnostics, additionalTexts);
    }

    public static IEnumerable<SyntaxTree> CreateTrees(WinUITestProject project)
    {
        var trees = project.Sources.Select(x => CSharpSyntaxTree.ParseText(x, ParseOptions)).ToList();
        if (project.XamlPass1)
        {
            trees.Add(CSharpSyntaxTree.ParseText(string.Empty, ParseOptions, "C:/Probe/obj/Debug/XamlTypeInfo.g.cs"));
        }

        return trees;
    }

    public static CSharpCompilation CreateCompilation(WinUITestProject project, IEnumerable<SyntaxTree> trees)
    {
        IEnumerable<MetadataReference> references = References.Value;
        if (!project.WithoutRuntime)
        {
            references = references.Append(Runtime.Value);
        }

        return CSharpCompilation.Create(
            project.AssemblyName,
            trees,
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
                .WithSpecificDiagnosticOptions(SuppressedBySdk));
    }

    public static ImmutableArray<AdditionalText> CreateAdditionalTexts(WinUITestProject project)
    {
        return project.XamlFiles.Select(x => (AdditionalText)new InMemoryAdditionalText(x.Path, x.Text)).ToImmutableArray();
    }

    public static GeneratorDriver CreateDriver(WinUITestProject project, ImmutableArray<AdditionalText> additionalTexts)
    {
        var options = project.Properties.ToDictionary(x => "build_property." + x.Key, x => x.Value);
        if (project.XamlPass1 && project.Properties.TryGetValue("SundewGetTextXamlPasses", out var passes) && passes == "marked" && !project.Properties.ContainsKey("SundewGetTextXamlPreCompile"))
        {
            // What the package's targets add to the XamlPreCompile pass only.
            options["build_property.SundewGetTextXamlPreCompile"] = "true";
        }

        var fileOptions = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in project.XamlFiles)
        {
            var metadata = new Dictionary<string, string> { ["build_metadata.AdditionalFiles.SundewGetTextIsApplication"] = file.IsApplication ? "true" : "false" };
            if (file.Uri != null)
            {
                metadata["build_metadata.AdditionalFiles.SundewGetTextUri"] = file.Uri;
            }

            fileOptions[file.Path] = metadata;
        }

        return CSharpGeneratorDriver.Create(
            new[] { new WinUILocalizationGenerator().AsSourceGenerator() },
            additionalTexts,
            ParseOptions,
            new TestAnalyzerConfigOptionsProvider(options, fileOptions),
            new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));
    }

    private static string GetMetadata(string key)
    {
        return typeof(WinUIGeneratorHarness).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(x => x.Key == key).Value
            ?? throw new InvalidOperationException("No assembly metadata " + key);
    }
}
