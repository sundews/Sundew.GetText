// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralRuleGeneratorTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests;

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using AwesomeAssertions;
using Sundew.GetText.Generator.Tests.Infrastructure;
using Sundew.GetText.Plural;
using TUnit.Core;

/// <summary>
/// The optional plural-formula generator (decision 14, design 3.6).
/// </summary>
public class PluralRuleGeneratorTest
{
    // Formulas of this class only: registrations are process wide.
    private const string Formula = "n%5==0 ? 0 : n/7==1 ? 1 : (n-3)%4 > 1 ? 2 : 3";
    private const string DivisionFormula = "n%(n/10)==1 ? 0 : !(n/(n%3)) ? 1 : n==1<2 ? 2 : 3";

    [Test]
    public void Generate_When_FormulaIsNotBuiltIn_Then_MethodsEqualTheClosureCompilerAndAreRegistered()
    {
        var project = CreateProject(("Locales/br.po", Po(Formula)), ("Locales/xx.po", Po(DivisionFormula)), ("Locales/again.po", Po("(" + Formula + ")")));
        var result = GeneratorHarness.Run(project);
        result.CompileDiagnostics.Should().BeEmpty(HarnessResult.Describe(result.CompileDiagnostics));
        result.GeneratorDiagnostics.Should().BeEmpty();
        var source = result.Sources["PluralRules.g.cs"];
        source.Should().Contain("Rule0").And.Contain("Rule1").And.NotContain("Rule2").And.Contain("Divide(").And.Contain("Remainder(");
        var context = new AssemblyLoadContext(project.AssemblyName, isCollectible: true);
        try
        {
            var type = result.LoadInto(context).GetType("Probe.GeneratedPluralRules", true)!;
            RuntimeHelpers.RunModuleConstructor(type.Module.ModuleHandle);
            foreach (var (name, formula) in new[] { ("Rule0", Formula), ("Rule1", DivisionFormula) })
            {
                var rule = type.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<PluralRuleEvaluatorDelegate>();
                var closure = PluralRules.FromFormula(4, "0+(" + formula + ")");
                var registered = PluralRules.FromFormula(4, formula);
                foreach (var n in Counts())
                {
                    rule(n).Should().Be(closure.Evaluate(n), "{0} for {1}", formula, n);
                    registered.Evaluate(n).Should().Be(rule(n));
                }
            }
        }
        finally
        {
            context.Unload();
        }
    }

    [Test]
    public void Generate_When_FormulaIsBuiltIn_Then_NothingIsGenerated()
    {
        var result = GeneratorHarness.Run(CreateProject(("da.po", Po("(n != 1)")), ("ru.po", Po("n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2"))));

        result.GeneratorDiagnostics.Should().BeEmpty();
        result.Sources.Should().NotContainKey("PluralRules.g.cs");
    }

    [Test]
    public void Generate_When_HeadersAreBroken_Then_Sgt1201Sgt1202Sgt1203()
    {
        var result = GeneratorHarness.Run(CreateProject(
            ("none.po", "msgid \"\"\nmsgstr \"\"\n\"Language: da\\n\"\n\nmsgid \"Open\"\nmsgstr \"Åbn\"\n"),
            ("bad.po", Po("n %% 2")),
            ("count.po", "msgid \"\"\nmsgstr \"\"\n\"Plural-Forms: nplurals=x; plural=n>2;\\n\"\n")));

        result.GeneratorDiagnostics.Select(x => (x.Id, x.Location.GetLineSpan().Path)).Should().BeEquivalentTo(new[] { ("SGT1201", "none.po"), ("SGT1202", "bad.po"), ("SGT1203", "count.po") });
        result.GeneratorDiagnostics.Single(x => x.Id == "SGT1203").Location.GetLineSpan().StartLinePosition.Line.Should().Be(2);
        result.Sources.Should().NotContainKey("PluralRules.g.cs");
    }

    [Test]
    public void Generate_When_PluralRulesIsOff_Then_PoFilesAreNotRead()
    {
        var project = CreateProject(("br.po", Po(Formula)), ("none.po", "msgid \"x\"\nmsgstr \"y\"\n"));
        project.Properties["SundewGetTextPluralRules"] = "false";

        var result = GeneratorHarness.Run(project);

        result.Sources.Should().NotContainKey("PluralRules.g.cs");
        result.GeneratorDiagnostics.Should().BeEmpty();
        (result.Run.TrackedSteps.TryGetValue(LocalizationGenerator.PoHeaderStep, out var steps) ? steps.Length : 0).Should().Be(0);
    }

    internal static string Po(string formula)
    {
        return "# Translation\nmsgid \"\"\nmsgstr \"\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\"Plural-Forms: nplurals=4; plural=" + formula + ";\\n\"\n\nmsgid \"Open\"\nmsgstr \"Open\"\n";
    }

    internal static TestProject CreateProject(params (string Path, string Text)[] files)
    {
        var project = new TestProject("namespace Probe; public static class Usage { }");
        project.Properties["SundewGetTextPluralRules"] = "true";
        project.AdditionalFiles.AddRange(files);
        return project;
    }

    private static IEnumerable<long> Counts()
    {
        for (long n = 0; n <= 10000; n++)
        {
            yield return n;
        }

        yield return long.MaxValue;
        yield return long.MinValue;
        yield return -1;
        yield return -22;
        yield return int.MaxValue + 1L;
    }
}
