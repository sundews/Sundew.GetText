// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GeneratorHarness.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Sundew.Base.Notifications;

/// <summary>
/// Builds an in-memory compilation and runs the Sundew.GetText generator on it, optionally together with PolySharp's generators.
/// </summary>
/// <remarks>
/// References are deterministic: for net10.0 every trusted platform assembly of the test process (the core and Sundew.Base.Notifications among them);
/// for netstandard2.1 the reference assemblies of the NETStandard.Library.Ref 2.1.0 package and the core's netstandard2.1 build.
/// </remarks>
public static class GeneratorHarness
{
    private static readonly Lazy<ImmutableArray<MetadataReference>> Net10References = new(() =>
    {
        var paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries).ToList();
        paths.Add(typeof(LocalizationManager).Assembly.Location);
        paths.Add(typeof(Subscription).Assembly.Location);
        return paths.Distinct(StringComparer.OrdinalIgnoreCase).Select(x => (MetadataReference)MetadataReference.CreateFromFile(x)).ToImmutableArray();
    });

    private static readonly Lazy<ImmutableArray<MetadataReference>> NetStandardReferences = new(() =>
    {
        var folder = GetMetadata("NetStandardReferences");
        var paths = Directory.GetFiles(folder, "*.dll").ToList();
        return paths.Select(x => (MetadataReference)MetadataReference.CreateFromFile(x)).ToImmutableArray();
    });

    private static readonly Lazy<MetadataReference> NetStandardCore = new(() => MetadataReference.CreateFromFile(GetMetadata("NetStandardCore")));

    private static readonly Lazy<ImmutableArray<ISourceGenerator>> PolySharpGenerators = new(() =>
        new AnalyzerFileReference(GetMetadata("PolySharpGenerator"), new AnalyzerAssemblyLoader()).GetGenerators(LanguageNames.CSharp));

    /// <summary>
    /// Runs the generator.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <returns>The result.</returns>
    public static HarnessResult Run(TestProject project)
    {
        var parseOptions = CreateParseOptions(project);
        var compilation = CreateCompilation(project, project.Sources.Select(x => CSharpSyntaxTree.ParseText(x, parseOptions)));
        var additionalTexts = project.AdditionalFiles.Select(x => (AdditionalText)new InMemoryAdditionalText(x.Path, x.Text)).ToImmutableArray();
        var driver = CreateDriver(project, parseOptions, additionalTexts);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var driverDiagnostics);
        return new HarnessResult(project, compilation, (CSharpCompilation)outputCompilation, driver, driverDiagnostics, additionalTexts);
    }

    /// <summary>
    /// Creates the parse options of a project.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <returns>The parse options.</returns>
    public static CSharpParseOptions CreateParseOptions(TestProject project)
    {
        return new CSharpParseOptions(project.LanguageVersion);
    }

    /// <summary>
    /// Creates a compilation of a project with the given trees.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <param name="trees">The syntax trees.</param>
    /// <returns>The compilation.</returns>
    public static CSharpCompilation CreateCompilation(TestProject project, IEnumerable<SyntaxTree> trees)
    {
        IEnumerable<MetadataReference> references = project.Target == TargetKind.Net10
            ? Net10References.Value
            : NetStandardReferences.Value.Add(NetStandardCore.Value);
        if (project.WithoutCore)
        {
            references = references.Where(x => !string.Equals(Path.GetFileName(x.Display), "Sundew.GetText.dll", StringComparison.OrdinalIgnoreCase));
        }

        return CSharpCompilation.Create(
            project.AssemblyName,
            trees,
            references.Concat(project.References),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
    }

    /// <summary>
    /// Creates a driver with step tracking.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <param name="parseOptions">The parse options.</param>
    /// <param name="additionalTexts">The additional files.</param>
    /// <returns>The driver.</returns>
    public static GeneratorDriver CreateDriver(TestProject project, CSharpParseOptions parseOptions, ImmutableArray<AdditionalText> additionalTexts)
    {
        var generators = new List<ISourceGenerator> { new LocalizationGenerator().AsSourceGenerator() };
        var options = project.Properties.ToDictionary(x => "build_property." + x.Key, x => x.Value);
        if (project.WithPolySharp)
        {
            generators.AddRange(PolySharpGenerators.Value);
            foreach (var name in new[] { "PolySharpUsePublicAccessibilityForGeneratedTypes", "PolySharpUseEmbeddedAttributeForGeneratedTypes", "PolySharpIncludeRuntimeSupportedAttributes", "PolySharpUseInteropServices2NamespaceForUnmanagedCallersOnlyAttribute", "PolySharpExcludeGeneratedTypes", "PolySharpIncludeGeneratedTypes", "PolySharpExcludeTypeForwardedToDeclarations" })
            {
                options.TryAdd("build_property." + name, string.Empty);
            }
        }

        return CSharpGeneratorDriver.Create(
            generators,
            additionalTexts,
            parseOptions,
            new TestAnalyzerConfigOptionsProvider(options),
            new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));
    }

    private static string GetMetadata(string key)
    {
        return typeof(GeneratorHarness).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(x => x.Key == key).Value
            ?? throw new InvalidOperationException("No assembly metadata " + key);
    }
}
