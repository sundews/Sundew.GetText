// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IncrementalityTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Tests;

using System.Linq;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.WinUI.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The per-file XAML step caches: it holds no symbols, locations or compilations.
/// </summary>
public class IncrementalityTest
{
    private static WinUITestProject CreateProject()
    {
        return new WinUITestProject()
            .AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Done} files'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" />""")
            .AddPage("Other", """<TextBlock Text="{sgt:Localize Text='Open'}" />""");
    }

    [Test]
    public void Run_When_AnUnrelatedTreeIsAdded_Then_TheXamlStepsAreCachedAndTheOutputsUnchanged()
    {
        var result = WinUIGeneratorHarness.Run(CreateProject());

        var driver = result.Driver.RunGenerators(result.InputCompilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("namespace Probe; public static class Unrelated { }", WinUIGeneratorHarness.ParseOptions)));

        var run = driver.GetRunResult().Results.Single();
        run.TrackedSteps[WinUILocalizationGenerator.XamlFileStep].SelectMany(x => x.Outputs).Select(x => x.Reason).Should().OnlyContain(x => x == IncrementalStepRunReason.Cached);
        run.TrackedSteps[WinUILocalizationGenerator.ResolveStep].SelectMany(x => x.Outputs).Select(x => x.Reason).Should().Equal(IncrementalStepRunReason.Unchanged);
        run.TrackedSteps[WinUILocalizationGenerator.ProjectStep].SelectMany(x => x.Outputs).Select(x => x.Reason).Should().Equal(IncrementalStepRunReason.Unchanged);
    }

    [Test]
    public void Run_When_OneXamlFileIsEdited_Then_OnlyItsStepRuns()
    {
        var project = CreateProject();
        var result = WinUIGeneratorHarness.Run(project);
        var edited = project.XamlFiles[1];
        var replacement = new InMemoryAdditionalText(edited.Path, edited.Text.Replace("'Open'", "'Close'"));

        var driver = result.Driver.ReplaceAdditionalText(result.AdditionalTexts[1], replacement).RunGenerators(result.InputCompilation);

        var run = driver.GetRunResult().Results.Single();
        run.TrackedSteps[WinUILocalizationGenerator.XamlFileStep].SelectMany(x => x.Outputs).Select(x => x.Reason).Should().BeEquivalentTo(new[] { IncrementalStepRunReason.Cached, IncrementalStepRunReason.Modified });
    }
}
