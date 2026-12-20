// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WinUIHarnessResult.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.WinUI.Generator.Model;

/// <summary>
/// The result of a WinUI generator run.
/// </summary>
public sealed class WinUIHarnessResult
{
    public WinUIHarnessResult(WinUITestProject project, CSharpCompilation inputCompilation, CSharpCompilation outputCompilation, GeneratorDriver driver, ImmutableArray<Diagnostic> driverDiagnostics, ImmutableArray<AdditionalText> additionalTexts)
    {
        this.Project = project;
        this.InputCompilation = inputCompilation;
        this.OutputCompilation = outputCompilation;
        this.Driver = driver;
        this.DriverDiagnostics = driverDiagnostics;
        this.AdditionalTexts = additionalTexts;
        this.Run = driver.GetRunResult().Results.Single();
    }

    public WinUITestProject Project { get; }

    public CSharpCompilation InputCompilation { get; }

    public CSharpCompilation OutputCompilation { get; }

    public GeneratorDriver Driver { get; }

    public ImmutableArray<Diagnostic> DriverDiagnostics { get; }

    public ImmutableArray<AdditionalText> AdditionalTexts { get; }

    public GeneratorRunResult Run { get; }

    public ImmutableArray<Diagnostic> GeneratorDiagnostics => this.Run.Diagnostics;

    public IReadOnlyDictionary<string, string> Sources => this.Run.GeneratedSources.ToDictionary(x => x.HintName, x => x.SourceText.ToString());

    public string Properties => this.Sources.TryGetValue("Sundew.GetText.WinUI.LocalizableProperties.g.cs", out var source) ? source : string.Empty;

    public string ArgumentNames => this.Sources.TryGetValue("Sundew.GetText.WinUI.ArgumentNames.g.cs", out var source) ? source : string.Empty;

    public string Extensions => this.Sources.TryGetValue("Sundew.GetText.WinUI.Extensions.g.cs", out var source) ? source : string.Empty;

    /// <summary>
    /// Gets the result of the Resolve step.
    /// </summary>
    internal WinUIGenerationResult Result => (WinUIGenerationResult)this.Run.TrackedSteps[WinUILocalizationGenerator.ResolveStep].Single().Outputs.Single().Value;

    /// <summary>
    /// Gets the compiler warnings and errors of the output compilation.
    /// </summary>
    public IReadOnlyList<Diagnostic> CompileDiagnostics => this.OutputCompilation.GetDiagnostics().Where(x => x.Severity >= DiagnosticSeverity.Warning).ToList();

    public IReadOnlyList<string> Ids => this.GeneratorDiagnostics.Select(x => x.Id).ToList();

    public static string Describe(IEnumerable<Diagnostic> diagnostics)
    {
        return string.Join(Environment.NewLine, diagnostics.Select(x => x.ToString()));
    }
}
