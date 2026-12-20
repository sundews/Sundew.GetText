// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IncrementalityTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests;

using System.Linq;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The pipelines cache: their models hold no symbols, locations or compilations (design 3, review 15).
/// </summary>
public class IncrementalityTest
{
    private const string Sources = """
        namespace Probe;

        [Sundew.GetText.LocalizedEnum]
        public enum Status
        {
            [Sundew.GetText.Localized("Waiting")]
            Idle,
            [Sundew.GetText.Localized("Paused")]
            Paused = Idle,
        }

        public enum Plain
        {
            [Sundew.GetText.Localized("Some text")]
            A,
        }
        """;

    [Test]
    public void Run_When_AnUnrelatedTreeIsAdded_Then_EveryStepIsCachedOrUnchanged()
    {
        var project = PluralRuleGeneratorTest.CreateProject(("br.po", PluralRuleGeneratorTest.Po("n%6==0 ? 0 : n%6==1 ? 1 : n%6==2 ? 2 : 3")), ("none.po", "msgid \"\"\nmsgstr \"\"\n\"Language: da\\n\"\n"));
        project.Sources.Add(Sources.Replace("namespace Probe;", "namespace Probe.Enums;"));
        var result = GeneratorHarness.Run(project);
        result.GeneratorDiagnostics.Select(x => x.Id).Should().BeEquivalentTo("SGT1103", "SGT1102", "SGT1201");
        var parseOptions = GeneratorHarness.CreateParseOptions(project);

        var driver = result.Driver.RunGenerators(result.InputCompilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("namespace Probe; public static class Unrelated { }", parseOptions)));

        var run = driver.GetRunResult().Results.Single(x => x.Generator.GetGeneratorType() == typeof(LocalizationGenerator));
        run.Diagnostics.Select(x => x.Id).Should().BeEquivalentTo("SGT1103", "SGT1102", "SGT1201");
        foreach (var step in new[] { LocalizationGenerator.ProjectStep, LocalizationGenerator.EnumStep, LocalizationGenerator.EnumsStep, LocalizationGenerator.LocalizedMemberStep, LocalizationGenerator.PoHeaderStep, LocalizationGenerator.PluralFormulaStep, LocalizationGenerator.PluralFormulasStep })
        {
            var reasons = run.TrackedSteps[step].SelectMany(x => x.Outputs).Select(x => x.Reason).ToList();
            reasons.Should().NotBeEmpty(step);
            reasons.Should().OnlyContain(x => x == IncrementalStepRunReason.Cached || x == IncrementalStepRunReason.Unchanged, step);
        }
    }

    [Test]
    public void Run_When_TheLanguageVersionChangesAboveCSharp10_Then_TheProjectModelIsUnchanged()
    {
        var project = new TestProject(Sources) { LanguageVersion = LanguageVersion.CSharp10 };
        var result = GeneratorHarness.Run(project);
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        var parseOptions = new CSharpParseOptions(LanguageVersion.CSharp12);
        var compilation = result.InputCompilation.RemoveAllSyntaxTrees().AddSyntaxTrees(result.InputCompilation.SyntaxTrees.Select(x => x.WithRootAndOptions(x.GetRoot(), parseOptions)));

        var driver = result.Driver.WithUpdatedParseOptions(parseOptions).RunGenerators(compilation);

        var run = driver.GetRunResult().Results.Single(x => x.Generator.GetGeneratorType() == typeof(LocalizationGenerator));
        run.TrackedSteps[LocalizationGenerator.ProjectStep].SelectMany(x => x.Outputs).Select(x => x.Reason).Should().Equal(IncrementalStepRunReason.Unchanged);
    }

    [Test]
    public void Run_When_APoFileChangesOutsideItsHeader_Then_TheFormulaStepIsNotRerun()
    {
        var before = PluralRuleGeneratorTest.Po("n%6==0 ? 0 : n%6==1 ? 1 : n%6==2 ? 2 : 3");
        var project = PluralRuleGeneratorTest.CreateProject(("br.po", before));
        var result = GeneratorHarness.Run(project);
        var driver = result.Driver.ReplaceAdditionalText(
            result.AdditionalTexts.Single(),
            new InMemoryAdditionalText("br.po", before + "\nmsgid \"Close\"\nmsgstr \"Close\"\n"));
        driver = driver.RunGenerators(result.InputCompilation);

        var run = driver.GetRunResult().Results.Single(x => x.Generator.GetGeneratorType() == typeof(LocalizationGenerator));
        run.TrackedSteps[LocalizationGenerator.PoHeaderStep].SelectMany(x => x.Outputs).Select(x => x.Reason).Should().Equal(IncrementalStepRunReason.Unchanged);
        run.TrackedSteps[LocalizationGenerator.PluralFormulaStep].SelectMany(x => x.Outputs).Select(x => x.Reason).Should().Equal(IncrementalStepRunReason.Cached);
    }

    [Test]
    public void Run_When_TheCompilationHasNoSyntaxTrees_Then_NothingThrows()
    {
        var project = new TestProject();
        var compilation = GeneratorHarness.CreateCompilation(project, Enumerable.Empty<SyntaxTree>());
        var driver = GeneratorHarness.CreateDriver(project, GeneratorHarness.CreateParseOptions(project), System.Collections.Immutable.ImmutableArray<AdditionalText>.Empty);

        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);

        diagnostics.Should().BeEmpty();
        output.GetDiagnostics().Where(x => x.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        output.SyntaxTrees.Should().HaveCount(2);
    }
}
