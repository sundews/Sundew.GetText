// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WpfGeneratorHarness.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Generator.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// Builds an in-memory WPF compilation and runs the WPF generator on it.
/// </summary>
/// <remarks>
/// References: every trusted platform assembly of the test process, which is a WPF app, so WPF, the core and the built
/// Sundew.GetText.Wpf.dll are among them (real references, not stubs).
/// </remarks>
public static class WpfGeneratorHarness
{
    private static readonly Lazy<ImmutableArray<MetadataReference>> References = new(() =>
    {
        var paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries).ToList();
        paths.Add(typeof(LocalizationManager).Assembly.Location);
        return paths.Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(x => !string.Equals(Path.GetFileName(x), RuntimeFileName, StringComparison.OrdinalIgnoreCase))
            .Select(x => (MetadataReference)MetadataReference.CreateFromFile(x))
            .ToImmutableArray();
    });

    private static readonly Lazy<MetadataReference> Runtime = new(() => MetadataReference.CreateFromFile(typeof(LocalizeExtension).Assembly.Location));

    private static string RuntimeFileName => Path.GetFileName(typeof(LocalizeExtension).Assembly.Location);

    public static CSharpParseOptions ParseOptions { get; } = new CSharpParseOptions(LanguageVersion.Latest);

    /// <summary>
    /// Runs the generator.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <returns>The result.</returns>
    public static WpfHarnessResult Run(WpfTestProject project)
    {
        var compilation = CreateCompilation(project, project.Sources.Select(x => CSharpSyntaxTree.ParseText(x, ParseOptions)));
        var additionalTexts = project.XamlFiles.Select(x => (AdditionalText)new InMemoryAdditionalText(x.Path, x.Text)).ToImmutableArray();
        var driver = CreateDriver(project, additionalTexts);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var driverDiagnostics);
        return new WpfHarnessResult(project, compilation, (CSharpCompilation)outputCompilation, driver, driverDiagnostics, additionalTexts);
    }

    public static CSharpCompilation CreateCompilation(WpfTestProject project, IEnumerable<SyntaxTree> trees)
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
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
    }

    public static GeneratorDriver CreateDriver(WpfTestProject project, ImmutableArray<AdditionalText> additionalTexts)
    {
        var options = project.Properties.ToDictionary(x => "build_property." + x.Key, x => x.Value);
        var fileOptions = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        return CSharpGeneratorDriver.Create(
            new[] { new WpfLocalizationGenerator().AsSourceGenerator() },
            additionalTexts,
            ParseOptions,
            new TestAnalyzerConfigOptionsProvider(options, fileOptions),
            new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));
    }
}
