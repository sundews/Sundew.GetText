// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HarnessResult.cs" company="Sundews">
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
using System.Runtime.Loader;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// The result of a generator run.
/// </summary>
public sealed class HarnessResult
{
    public HarnessResult(TestProject project, CSharpCompilation inputCompilation, CSharpCompilation outputCompilation, GeneratorDriver driver, ImmutableArray<Diagnostic> driverDiagnostics, ImmutableArray<AdditionalText> additionalTexts)
    {
        this.Project = project;
        this.InputCompilation = inputCompilation;
        this.OutputCompilation = outputCompilation;
        this.Driver = driver;
        this.DriverDiagnostics = driverDiagnostics;
        this.AdditionalTexts = additionalTexts;
        this.Run = driver.GetRunResult().Results.Single(x => x.Generator.GetGeneratorType() == typeof(LocalizationGenerator));
    }

    public TestProject Project { get; }

    public CSharpCompilation InputCompilation { get; }

    public CSharpCompilation OutputCompilation { get; }

    public GeneratorDriver Driver { get; }

    public ImmutableArray<AdditionalText> AdditionalTexts { get; }

    /// <summary>
    /// Gets the diagnostics of every generator in the driver.
    /// </summary>
    public ImmutableArray<Diagnostic> DriverDiagnostics { get; }

    /// <summary>
    /// Gets the run of the Sundew.GetText generator.
    /// </summary>
    public GeneratorRunResult Run { get; }

    /// <summary>
    /// Gets the diagnostics of the Sundew.GetText generator.
    /// </summary>
    public ImmutableArray<Diagnostic> GeneratorDiagnostics => this.Run.Diagnostics;

    /// <summary>
    /// Gets the generated sources of the Sundew.GetText generator by hint name.
    /// </summary>
    public IReadOnlyDictionary<string, string> Sources => this.Run.GeneratedSources.ToDictionary(x => x.HintName, x => x.SourceText.ToString());

    /// <summary>
    /// Gets the compiler errors of the output compilation.
    /// </summary>
    public IReadOnlyList<Diagnostic> CompileErrors => this.OutputCompilation.GetDiagnostics().Where(x => x.Severity == DiagnosticSeverity.Error).ToList();

    /// <summary>
    /// Gets the compiler warnings and errors of the output compilation.
    /// </summary>
    public IReadOnlyList<Diagnostic> CompileDiagnostics => this.OutputCompilation.GetDiagnostics().Where(x => x.Severity >= DiagnosticSeverity.Warning).ToList();

    /// <summary>
    /// Runs the Sundew.GetText analyzer on the output compilation.
    /// </summary>
    /// <returns>The analyzer's diagnostics.</returns>
    public async Task<ImmutableArray<Diagnostic>> GetAnalyzerDiagnosticsAsync()
    {
        var options = new AnalyzerOptions(ImmutableArray<AdditionalText>.Empty, new TestAnalyzerConfigOptionsProvider(this.Project.Properties.ToDictionary(x => "build_property." + x.Key, x => x.Value)));
        var withAnalyzers = this.OutputCompilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new LocalizationAnalyzer()), options);
        return await withAnalyzers.GetAnalyzerDiagnosticsAsync();
    }

    /// <summary>
    /// Emits the output compilation and loads it into a load context.
    /// </summary>
    /// <param name="context">The load context, usually a collectible one.</param>
    /// <returns>The assembly.</returns>
    public Assembly LoadInto(AssemblyLoadContext context)
    {
        return this.LoadInto(context, Array.Empty<ResourceDescription>());
    }

    /// <summary>
    /// Emits the output compilation with manifest resources, such as embedded catalogs, and loads it into a load context.
    /// </summary>
    /// <param name="context">The load context, usually a collectible one.</param>
    /// <param name="manifestResources">The manifest resources.</param>
    /// <returns>The assembly.</returns>
    public Assembly LoadInto(AssemblyLoadContext context, IEnumerable<ResourceDescription> manifestResources)
    {
        using var stream = new MemoryStream();
        var result = this.OutputCompilation.Emit(stream, manifestResources: manifestResources);
        if (!result.Success)
        {
            throw new InvalidOperationException("Emit failed:" + Environment.NewLine + Describe(result.Diagnostics.Where(x => x.Severity == DiagnosticSeverity.Error)));
        }

        stream.Position = 0;
        return context.LoadFromStream(stream);
    }

    /// <summary>
    /// Describes diagnostics for assertion messages.
    /// </summary>
    /// <param name="diagnostics">The diagnostics.</param>
    /// <returns>One line per diagnostic.</returns>
    public static string Describe(IEnumerable<Diagnostic> diagnostics)
    {
        return string.Join(Environment.NewLine, diagnostics.Select(x => x.ToString()));
    }
}
