// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GeneratedAliasTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The wrapper methods that are generated into Texts: <c>&lt;SundewGetTextAlias Include="Tr" As="L" Generate="true" /&gt;</c>. They have the
/// overloads of the shorthand, look up in the domain of the project, and are checked like the shorthand.
/// </summary>
public class GeneratedAliasTest
{
    private const string AllAliases = "Tr=L=true||TrC=LC=true||TrN=LN=true||TrNC=LNC=true";

    private const string AllCalls = """
        using System.Collections.Generic;
        using Sundew.GetText;

        namespace App.Views
        {
            public static class Usage
            {
                public static object[] Run(string name, List<int> items, int n) => new object[]
                {
                    Tr("Open"), Tr($"Hello {name}"), Tr(Localizable("Later")), Tr(text: "Named"),
                    TrC("Menu", "Open"), TrC("Menu", $"Hello {name}"), TrC(text: "Open", context: "Menu"),
                    TrN("{0} file", "{0} files", n), TrN($"{n} file", $"{n} files", n), TrN("One file", $"{items.Count} files", items.Count),
                    TrNC("Menu", "{0} file", "{0} files", n), TrNC("Menu", $"{n} file", $"{n} files", n), TrNC("Menu", "One file", $"{n} files", n),
                };
            }
        }
        """;

    [Test]
    [Arguments("Tr=L=true", "L")]
    [Arguments("TrC=LC=true", "LC")]
    [Arguments("TrN=LN=true", "LN")]
    [Arguments("TrNC=LNC=true", "LNC")]
    [Arguments("L=Tr=true", "L")]
    [Arguments("LNC=TrNC=True", "LNC")]
    [Arguments(" Tr = L = TRUE ", "L")]
    public void Generate_When_AnAliasIsGenerated_Then_ItHasTheOverloadsDocumentationAttributesAndBodiesOfItsShorthand(string items, string kind)
    {
        var result = Run(items);

        result.GeneratorDiagnostics.Should().BeEmpty();
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        var name = "Tr" + kind.Substring(1);
        var expected = GetMembers(result, kind);
        expected.Should().HaveCount(kind == "LC" ? 2 : 3);
        GetMembers(result, name).Should().Equal(expected.Select(x => x.Replace(" " + kind + "(", " " + name + "(").Replace("<c>" + kind + "(", "<c>" + name + "(")));
        GetMembers(result, kind).Should().Equal(GetMembers(Run(string.Empty), kind));
    }

    [Test]
    public void Generate_When_SeveralAliasesHaveOneShape_Then_EachIsGeneratedOnce()
    {
        var result = Run("L=Tr=true||L=Translate=true||Tr=L=true||T=L=false||U=L=||V=LC=False");

        result.GeneratorDiagnostics.Should().BeEmpty();
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        GetMembers(result, "Tr").Should().HaveCount(3);
        GetMembers(result, "Translate").Should().HaveCount(3);
        result.Sources["Texts.g.cs"].Should().NotContain(" T(").And.NotContain(" U(").And.NotContain(" V(");
    }

    [Test]
    [Arguments(LanguageVersion.CSharp10, TargetKind.NetStandard21, false)]
    [Arguments(LanguageVersion.CSharp10, TargetKind.NetStandard21, true)]
    [Arguments(LanguageVersion.CSharp10, TargetKind.Net10, false)]
    [Arguments(LanguageVersion.Preview, TargetKind.Net10, false)]
    public async Task Generate_When_TheAliasesAreCalledWithoutAClassName_Then_EveryOverloadCompilesAndNothingIsReported(LanguageVersion languageVersion, TargetKind target, bool withPolySharp)
    {
        var project = CreateProject(AllAliases, AllCalls);
        project.LanguageVersion = languageVersion;
        project.Target = target;
        project.WithPolySharp = withPolySharp;

        var result = GeneratorHarness.Run(project);

        result.CompileDiagnostics.Should().BeEmpty(HarnessResult.Describe(result.CompileDiagnostics));
        result.GeneratorDiagnostics.Should().BeEmpty();
        (await result.GetAnalyzerDiagnosticsAsync()).Should().BeEmpty();
    }

    [Test]
    [Arguments("var", LanguageVersion.CSharp10)]
    [Arguments("__", LanguageVersion.Latest)]
    [Arguments("await", LanguageVersion.Latest)]
    [Arguments("field", LanguageVersion.Preview)]
    [Arguments("\u00dcbersetze", LanguageVersion.Latest)]
    public void Generate_When_TheNameIsAnIdentifierThatIsAKeywordSomewhere_Then_ItIsGenerated(string name, LanguageVersion languageVersion)
    {
        var project = CreateProject(name + "=L=true", "namespace Probe; public static class Usage { public static object Run() => Texts.@" + name + "(\"Open\"); }");
        project.LanguageVersion = languageVersion;

        var result = GeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty();
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
    }

    [Test]
    [Arguments("Tr=L=yes", "the alias 'Tr' has Generate 'yes': write true or false")]
    [Arguments("Tr=L=1", "the alias 'Tr' has Generate '1': write true or false")]
    [Arguments("Tr==true", "the alias 'Tr' has no As")]
    [Arguments("Tr=X=true", "the alias 'Tr' has As 'X': one of them must be L, LC, LN or LNC")]
    [Arguments("L=LC=true", "the alias 'L' has As 'LC', and both are built in")]
    [Arguments("Tr it=L=true", "the alias 'Tr it' is not a method name")]
    [Arguments("L=Tr|T=true", "the alias 'Tr;T' is more than one method name")]
    [Arguments("class=L=true", "the alias 'class' is a keyword of C#")]
    [Arguments("string=L=true", "the alias 'string' is a keyword of C#")]
    [Arguments("_=L=true", "the alias '_' would make every discard of the project, such as '_ = Save()', a compile error; choose another name")]
    [Arguments("L=nameof=true", "the alias 'nameof' would make every 'nameof(...)' of the project a compile error; choose another name")]
    [Arguments("Texts=L=true", "the alias 'Texts' has the name of the generated Texts class or of a member of it")]
    [Arguments("Domain=L=true", "the alias 'Domain' has the name of the generated Texts class or of a member of it")]
    [Arguments("For=L=true", "the alias 'For' has the name of the generated Texts class or of a member of it")]
    [Arguments("RegisterCatalogs=L=true", "the alias 'RegisterCatalogs' has the name of the generated Texts class or of a member of it")]
    [Arguments("Tr=LC=true||Tr=L=true", "the alias 'Tr' is declared again, with the shape L; the first, with LC, is generated")]
    public void Generate_When_AnItemGivesNoMethod_Then_Sgt1005SaysWhyAndTheOthersAreGenerated(string items, string expected)
    {
        var result = Run(items + "||Good=L=true");

        result.GeneratorDiagnostics.Select(x => x.Id).Should().Equal("SGT1005");
        result.GeneratorDiagnostics[0].Severity.Should().Be(DiagnosticSeverity.Warning);
        result.GeneratorDiagnostics[0].GetMessage().Should().StartWith("No method is generated for a SundewGetTextAlias item: " + expected);
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        GetMembers(result, "Good").Should().HaveCount(3);
    }

    [Test]
    [Arguments("_")]
    [Arguments("nameof")]
    public void Generate_When_TheGlobalUsingIsOff_Then_ANameThatHidesALanguageElementIsGenerated(string name)
    {
        var project = CreateProject(name + "=L=true", "namespace Probe; public static class Usage { public static object Run() { _ = System.Environment.TickCount; return new object[] { nameof(Usage), Texts." + name + "(\"Open\") }; } }");
        project.Properties["SundewGetTextGlobalUsing"] = "false";

        var result = GeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty();
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
    }

    [Test]
    [Arguments("L", "public static LocalizedText Tr(string caption) => L(caption);", true)]
    [Arguments("L", "public static string Tr(LocalizeFormat text) => L(text);", true)]
    [Arguments("L", "private static LocalizedText Tr(LocalizableText text) => L(text);", true)]
    [Arguments("L", "public const string Tr = \"x\";", true)]
    [Arguments("L", "public static string Tr { get; } = \"x\";", true)]
    [Arguments("L", "public static class Tr { }", true)]
    [Arguments("L", "public static LocalizedText Tr(string text, int size) => L(text);", false)]
    [Arguments("L", "public static LocalizedText Tr<T>(string text) => L(text);", false)]
    [Arguments("L", "public static LocalizedText Tr(object text) => L(\"x\");", false)]
    [Arguments("LC", "public static LocalizedText Tr(string text) => L(text);", false)]
    [Arguments("LC", "public static LocalizedText Tr(string a, string b) => LC(a, b);", true)]
    [Arguments("LC", "public static LocalizedText Tr(string a, LocalizeFormat b) => LC(a, b);", true)]
    [Arguments("LN", "public static LocalizedPlural Tr(string a, string b, long n) => LN(a, b, n);", false)]
    [Arguments("LN", "public static LocalizedPlural Tr(string a, string b, long n, string? e) => LN(a, b, n);", true)]
    [Arguments("LN", "public static LocalizedPlural Tr(string a, LocalizeFormat b, long n, string? e) => LN(a, b, n);", true)]
    [Arguments("LN", "public static LocalizedPlural Tr(LocalizeFormat a, LocalizeFormat b, long n, string? e) => LN(a, b, n);", true)]
    [Arguments("LNC", "public static LocalizedPlural Tr(string c, string a, string b, long n, string? e) => LNC(c, a, b, n);", true)]
    [Arguments("LNC", "public static LocalizedPlural Tr(string a, string b, long n, string? e) => LN(a, b, n);", false)]
    public void Generate_When_TheProjectsPartOfTextsHasTheName_Then_OnlyTheSameSignatureIsReportedThere(string kind, string member, bool isReported)
    {
        var result = Run("Tr=" + kind + "=true", "namespace Probe;\nusing Sundew.GetText;\ninternal static partial class Texts\n{\n    " + member + "\n}\n");

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.GeneratorDiagnostics.Select(x => x.Id).Should().Equal(isReported ? new[] { "SGT1005" } : System.Array.Empty<string>());
        if (isReported)
        {
            result.GeneratorDiagnostics[0].Location.GetLineSpan().StartLinePosition.Line.Should().Be(4);
            result.GeneratorDiagnostics[0].GetMessage().Should().Contain("already exists in the project; remove it, or leave out Generate to use it as the alias 'Tr'");
        }
    }

    [Test]
    public void Generate_When_AnotherClassHasTheMethod_Then_TheAliasIsGeneratedAndInsideThatClassTheOwnOneIsCalled()
    {
        var result = Run("Tr=L=true", "namespace Probe; public static class Strings { public static string Tr(string text) => text; public static string Run() => Tr(\"Open\"); }");

        result.GeneratorDiagnostics.Should().BeEmpty();
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        GetMembers(result, "Tr").Should().HaveCount(3);
    }

    [Test]
    public void Generate_When_TheProjectHasNoGeneratedTexts_Then_Sgt1005SaysSo()
    {
        var project = CreateProject("Tr=L=true||T=L=false");
        project.Properties["SundewGetTextTexts"] = "false";

        var result = GeneratorHarness.Run(project);

        result.Sources.Should().BeEmpty();
        result.GeneratorDiagnostics.Select(x => x.Id + ": " + x.GetMessage()).Should().Equal("SGT1005: No method is generated for a SundewGetTextAlias item: SundewGetTextTexts is false, so this project has no generated Texts class for the alias 'Tr'");
    }

    [Test]
    [Arguments("namespace Probe; public static class Texts { public static string Tr(string text) => text; }", LanguageVersion.Latest, "SGT1001")]
    [Arguments("[assembly: Sundew.GetText.LocalizationDomain(\"\")]", LanguageVersion.Latest, "SGT1002")]
    [Arguments("namespace Probe { }", LanguageVersion.CSharp9, "SGT1003")]
    public void Generate_When_AnErrorSaysWhyThereIsNoTexts_Then_TheAliasIsNotReportedToo(string source, LanguageVersion languageVersion, string expected)
    {
        var project = CreateProject("Tr=L=true||Bad=X=true", source);
        project.LanguageVersion = languageVersion;

        GeneratorHarness.Run(project).GeneratorDiagnostics.Select(x => x.Id).Should().Equal(expected);
    }

    [Test]
    public void Run_When_AnUnrelatedTreeIsAddedOrAnotherAliasChanges_Then_NothingIsGeneratedAgain()
    {
        var project = CreateProject(AllAliases + "||Bad=X=true", "namespace Probe; internal static partial class Texts { }");
        var result = GeneratorHarness.Run(project);
        var tree = CSharpSyntaxTree.ParseText("namespace Probe; public static class Unrelated { }", GeneratorHarness.CreateParseOptions(project));

        AssertUnchanged(result.Driver.RunGenerators(result.InputCompilation.AddSyntaxTrees(tree)));
        AssertUnchanged(WithProperty(result, "SundewGetTextAliases", "Tr=L||Other=LC").RunGenerators(result.InputCompilation));
        AssertUnchanged(WithProperty(result, "SundewGetTextGeneratedAliases", "L=Tr=TRUE||Off=L=False||LC=TrC=true||TrN=LN=true||TrNC=LNC=true||Bad=X=true").RunGenerators(result.InputCompilation));
    }

    [Test]
    public void Run_When_AGeneratedAliasIsAdded_Then_TextsIsGeneratedAgain()
    {
        var result = Run("Tr=L=true");

        var run = GetRun(WithProperty(result, "SundewGetTextGeneratedAliases", "Tr=L=true||T=L=true").RunGenerators(result.InputCompilation));

        run.TrackedSteps[LocalizationGenerator.ProjectStep].SelectMany(x => x.Outputs).Select(x => x.Reason).Should().Equal(IncrementalStepRunReason.Modified);
        run.GeneratedSources.Single(x => x.HintName == "Texts.g.cs").SourceText.ToString().Should().Contain(" T(string text)");
    }

    [Test]
    [Arguments("Tr(name)", "L(name)")]
    [Arguments("Tr($\"{name + 1} and {name + 2}\")", "L($\"{name + 1} and {name + 2}\")")]
    [Arguments("Tr($\"Constant {Constant}\")", "L($\"Constant {Constant}\")")]
    [Arguments("TrC(name, \"Open\")", "LC(name, \"Open\")")]
    [Arguments("TrN(\"One file\", \"{0} of {1} files\", n)", "LN(\"One file\", \"{0} of {1} files\", n)")]
    [Arguments("TrN($\"{n} file\", $\"{m} files\", n)", "LN($\"{n} file\", $\"{m} files\", n)")]
    [Arguments("TrN(name, \"{0} files\", n)", "LN(name, \"{0} files\", n)")]
    [Arguments("TrN(\"One\", \"{0} files\", n, \"n\")", "LN(\"One\", \"{0} files\", n, \"n\")")]
    [Arguments("TrNC(\"Menu\", \"One file\", \"{0} of {1} files\", n)", "LNC(\"Menu\", \"One file\", \"{0} of {1} files\", n)")]
    [Arguments("string.Format(TrN(\"One of {1}\", \"{0} of {1} files\", n), n, name)", "string.Format(LN(\"One of {1}\", \"{0} of {1} files\", n), n, name)")]
    [Arguments("((System.Func<string, LocalizedText>)Tr)", "((System.Func<string, LocalizedText>)L)")]
    [Arguments("((System.Func<string, LocalizedText>)Texts.Tr)", "((System.Func<string, LocalizedText>)Texts.L)")]
    [Arguments("Tr(Localizable(name))", "L(Localizable(name))")]
    public async Task Analyze_When_AGeneratedAliasIsCalled_Then_ItIsReportedExactlyLikeItsShorthand(string call, string shorthand)
    {
        static string Code(string x) => "namespace Probe; using Sundew.GetText; public static class Usage { private const string Constant = \"c\"; public static object Run(string name, long n, long m) => " + x + "; }";
        var actual = await AnalyzeAsync(CreateProject(AllAliases, Code(call)));
        var expected = await AnalyzeAsync(CreateProject(AllAliases, Code(shorthand)));

        string Normalize(string x) => new[] { "NC", "N", "C", string.Empty }.Aggregate(x, (y, z) => y.Replace("Tr" + z + "(", "L" + z + "(").Replace("'Tr" + z + "'", "'L" + z + "'").Replace("Tr)", "L)"));
        actual.Select(Normalize).Should().Equal(expected);
        if (!call.StartsWith("string.Format", System.StringComparison.Ordinal))
        {
            expected.Should().NotBeEmpty();
        }
    }

    [Test]
    [Arguments("public static LocalizedText Say(string text) => Tr(text);", "Say(\"Open\")", "")]
    [Arguments("public static LocalizedText Say(string text) => Tr(text);", "Say(name)", "SGT0001: text")]
    [Arguments("public static LocalizedText Say(LocalizeFormat text) => Tr(text);", "Say($\"Hello {name}\")", "")]
    public async Task Analyze_When_AnotherWrapperCallsAGeneratedOne_Then_ItIsReadThroughIt(string wrapper, string call, string expected)
    {
        var project = CreateProject(AllAliases, "namespace Probe; using Sundew.GetText; public static class Strings { " + wrapper + " public static object Run(string name) => " + call + "; }");
        project.Properties["SundewGetTextAliases"] += "||Say=L";

        string.Join(",", (await AnalyzeAsync(project)).Select(x => x.Split('\'')[0].Trim() + " " + x.Split('\'').ElementAtOrDefault(1))).Trim().Should().Be(expected);
    }

    [Test]
    public async Task Analyze_When_TheProjectWritesAnotherOverloadInTexts_Then_ThatOneIsReadByItsBody()
    {
        var project = CreateProject("Tr=L=true", "namespace Probe; using Sundew.GetText; internal static partial class Texts { public static string Tr(int size, string caption) => L(caption).Text + size; } public static class Usage { public static object Run(string name) => new object[] { Tr(1, name), Tr(2, \"Open\"), Tr(name) }; }");

        (await AnalyzeAsync(project)).Should().HaveCount(2).And.OnlyContain(x => x.StartsWith("SGT0001"));
    }

    /// <summary>
    /// Creates a project with the aliases that build/Sundew.GetText.targets passes on.
    /// </summary>
    /// <param name="generated">The items with a Generate, such as <c>Tr=L=true</c>.</param>
    /// <param name="sources">The sources.</param>
    /// <returns>The project.</returns>
    internal static TestProject CreateProject(string generated, params string[] sources)
    {
        var project = new TestProject(sources);
        project.Properties["SundewGetTextGeneratedAliases"] = generated;
        project.Properties["SundewGetTextAliases"] = string.Join("||", generated.Split("||").Select(x => x.Substring(0, System.Math.Max(0, x.LastIndexOf('=')))));
        return project;
    }

    private static HarnessResult Run(string generated, params string[] sources)
    {
        return GeneratorHarness.Run(CreateProject(generated, sources));
    }

    // Every overload with its documentation and its attributes, one text each.
    private static List<string> GetMembers(HarnessResult result, string name)
    {
        var members = new List<string>();
        var documentation = string.Empty;
        foreach (var line in result.Sources["Texts.g.cs"].Split('\n').Select(x => x.Trim()))
        {
            documentation = line.StartsWith("///", System.StringComparison.Ordinal) || line.StartsWith('[') ? documentation + line + "\n" : line.Contains(" " + name + "(") ? Add(line) : string.Empty;
        }

        return members;

        string Add(string line)
        {
            members.Add(documentation + line);
            return string.Empty;
        }
    }

    private static GeneratorDriver WithProperty(HarnessResult result, string name, string value)
    {
        var options = result.Project.Properties.ToDictionary(x => "build_property." + x.Key, x => x.Value);
        options["build_property." + name] = value;
        return result.Driver.WithUpdatedAnalyzerConfigOptions(new TestAnalyzerConfigOptionsProvider(options));
    }

    private static GeneratorRunResult GetRun(GeneratorDriver driver)
    {
        return driver.GetRunResult().Results.Single(x => x.Generator.GetGeneratorType() == typeof(LocalizationGenerator));
    }

    private static void AssertUnchanged(GeneratorDriver driver)
    {
        var run = GetRun(driver);
        run.Diagnostics.Select(x => x.Id).Should().Equal("SGT1005");
        run.TrackedSteps[LocalizationGenerator.ProjectStep].Concat(run.TrackedOutputSteps.SelectMany(x => x.Value)).SelectMany(x => x.Outputs).Select(x => x.Reason)
            .Should().NotBeEmpty().And.OnlyContain(x => x == IncrementalStepRunReason.Cached || x == IncrementalStepRunReason.Unchanged);
    }

    private static async Task<string[]> AnalyzeAsync(TestProject project)
    {
        var result = GeneratorHarness.Run(project);
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        return (await result.GetAnalyzerDiagnosticsAsync()).OrderBy(x => x.Location.SourceSpan.Start).ThenBy(x => x.GetMessage()).Select(x => x.Id + ": " + x.GetMessage()).ToArray();
    }
}
