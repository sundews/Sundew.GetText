// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IncrementalityTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Generator.Tests;

using System.Linq;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.Avalonia.Generator.Tests.Infrastructure;
using Sundew.GetText.Xaml.Generator;
using TUnit.Core;

/// <summary>
/// The per-file XAML step caches: it holds no symbols, locations or compilations.
/// </summary>
public class IncrementalityTest
{
    private static AvaloniaTestProject CreateProject()
    {
        return new AvaloniaTestProject().AsLibrary()
            .AddControl("Main", """<TextBlock Text="{l:Localize '{}{Done} files', {Binding Done}}" />""", "xmlns:l=\"using:Probe.Library\"")
            .AddControl("Other", """<TextBlock ToolTip.Tip="{Binding Done, TargetNullValue={l:Localize Open}}" Text="{l:Localize Open}" />""", "xmlns:l=\"using:Probe.Library\"");
    }

    [Test]
    public void Run_When_AnUnrelatedTreeIsAdded_Then_TheXamlStepsAreCachedAndTheOutputsUnchanged()
    {
        var result = AvaloniaGeneratorHarness.Run(CreateProject());

        var driver = result.Driver.RunGenerators(result.InputCompilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("namespace Probe.Library; public static class Unrelated { }", AvaloniaGeneratorHarness.ParseOptions)));

        var run = driver.GetRunResult().Results.Single();
        run.TrackedSteps[XamlGeneratorPipeline.XamlFileStep].SelectMany(x => x.Outputs).Select(x => x.Reason).Should().OnlyContain(x => x == IncrementalStepRunReason.Cached);
        run.TrackedSteps[XamlGeneratorPipeline.ProjectStep].SelectMany(x => x.Outputs).Select(x => x.Reason).Should().Equal(IncrementalStepRunReason.Unchanged);
        run.TrackedSteps[XamlGeneratorPipeline.OnceTargetsStep].SelectMany(x => x.Outputs).Select(x => x.Reason).Should().Equal(IncrementalStepRunReason.Unchanged);
        run.TrackedSteps[XamlGeneratorPipeline.ResultStep].SelectMany(x => x.Outputs).Select(x => x.Reason).Should().OnlyContain(x => x == IncrementalStepRunReason.Cached || x == IncrementalStepRunReason.Unchanged);
    }

    [Test]
    public void Run_When_OneXamlFileIsEdited_Then_OnlyItsStepRuns()
    {
        var project = CreateProject();
        var result = AvaloniaGeneratorHarness.Run(project);
        var edited = project.XamlFiles[1];
        var replacement = new InMemoryAdditionalText(edited.Path, edited.Text.Replace("Open", "Close"));

        var driver = result.Driver.ReplaceAdditionalText(result.AdditionalTexts[1], replacement).RunGenerators(result.InputCompilation);

        var run = driver.GetRunResult().Results.Single();
        run.TrackedSteps[XamlGeneratorPipeline.XamlFileStep].SelectMany(x => x.Outputs).Select(x => x.Reason).Should().BeEquivalentTo(new[] { IncrementalStepRunReason.Cached, IncrementalStepRunReason.Modified });
        run.TrackedSteps[XamlGeneratorPipeline.ResultStep].SelectMany(x => x.Outputs).Select(x => x.Reason).Should().Equal(IncrementalStepRunReason.Unchanged);
    }
}
