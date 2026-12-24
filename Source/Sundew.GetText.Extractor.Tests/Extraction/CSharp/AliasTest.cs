// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AliasTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Extraction.CSharp;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Extraction;
using Sundew.GetText.Extractor.Extraction.CSharp;
using Sundew.GetText.Extractor.Po;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Aliases: the user's own wrapper methods, declared with <c>&lt;SundewGetTextAlias Include="Tr" As="L" /&gt;</c> or <c>--alias Tr=L</c>,
/// are extracted like the shorthand they are declared as, into the calling project's domain. Keys are <c>domain|context|msgid|plural</c>.
/// </summary>
public class AliasTest
{
    private static readonly Dictionary<string, AliasKind> All = new Dictionary<string, AliasKind>(StringComparer.Ordinal)
    {
        ["Tr"] = AliasKind.L,
        ["TrC"] = AliasKind.LC,
        ["TrN"] = AliasKind.LN,
        ["TrNC"] = AliasKind.LNC,
    };

    [Test]
    [Arguments("Tr(\"Open\");", "~|~|Open|~")]
    [Arguments("this.Tr(\"Open\");", "~|~|Open|~")]
    [Arguments("Strings.Tr(\"Open\");", "~|~|Open|~")]
    [Arguments("Tr(text: \"Open\");", "~|~|Open|~")]
    [Arguments("Tr(\"Open\", 1, 2);", "~|~|Open|~")]
    [Arguments("TrC(\"Menu\", \"Open\");", "~|Menu|Open|~")]
    [Arguments("TrC(text: \"Open\", context: \"Menu\");", "~|Menu|Open|~")]
    [Arguments("TrC(context: \"Menu\", \"Open\");", "~|Menu|Open|~")]
    [Arguments("TrN(\"One\", pluralText: \"Many\", count);", "~|~|One|Many")]
    [Arguments("TrC(category: \"Menu\", \"Open\");", "~|Menu|Open|~")]
    [Arguments("TrC(text: \"Open\", \"Menu\");", "~|Menu|Open|~")]
    [Arguments("TrC(\"Open\", context: \"Menu\");", "~|Menu|Open|~")]
    [Arguments("TrN(singular: \"One\", \"Many\", count);", "~|~|One|Many")]
    [Arguments("TrNC(\"Disk\", singular: \"One\", \"Many\", n: count);", "~|Disk|One|Many")]
    [Arguments("TrN(\"One file\", \"{count} files\", count);", "~|~|One file|{count} files")]
    [Arguments("TrN($\"{count} file\", $\"{count} files\", count);", "~|~|{count} file|{count} files")]
    [Arguments("TrNC(\"Disk\", \"One file\", $\"{count} files\", count);", "~|Disk|One file|{count} files")]
    [Arguments("Tr($\"Hello {name}\");", "~|~|Hello {name}|~")]
    public void Extract_When_AnAliasIsCalledAndNotDeclaredInTheProject_Then_ItIsReadLikeItsShorthand(string call, string expected)
    {
        var result = ExtractionHarness.ExtractCSharp(Wrap(call), All);

        result.Keys.Should().Equal(expected);
        result.DiagnosticIds.Should().Equal(new[] { SgxDiagnostics.AliasByName }, "an alias with no declaration in the project is read by name alone, which -v says once");
        result.Diagnostics[0].Message.Should().Contain("has no declaration in this project").And.Contain("a wrapper declared in a referenced project looks its texts up in that project's domain");
    }

    [Test]
    public void Extract_When_AnAliasHasTranslatorCommentsAndHoles_Then_TheyAreKeptAndTheTextIsFormatted()
    {
        var result = ExtractionHarness.ExtractCSharp(Wrap("// TRANSLATORS: the user's name\n        Tr($\"Hello {name}\");"), All);

        var text = result.Texts.Single();
        text.Comments.Should().Equal("TRANSLATORS: the user's name");
        text.IsFormatted.Should().BeTrue();
    }

    [Test]
    public void Extract_When_TheAliasIsDeclaredInTheProject_Then_ItsParameterNamesWorkAndItsBodyPassesThroughSilently()
    {
        var result = ExtractionHarness.ExtractCSharp(
            """
            using Sundew.GetText;

            public static class Strings
            {
                public static string TrC(string menu, string caption) => Texts.LC(menu, caption);

                public static string TrNC(string ctx, string one, string many, long n, params object[] args)
                {
                    string Local() => Texts.LNC(ctx, one, many, n);
                    return Local();
                }

                public static void Run(long n)
                {
                    TrC(caption: "Open", menu: "File");
                    TrNC("Disk", "One file", "{0} files", n, n);
                }
            }
            """,
            All);

        result.Keys.Should().Equal("~|File|Open|~", "~|Disk|One file|{0} files");
        result.Diagnostics.Should().BeEmpty();
    }

    [Test]
    public void Extract_When_TheDeclaredAliasTakesAStringAndGetsAnInterpolatedString_Then_ItIsFormattedBeforeTheCall()
    {
        var result = ExtractionHarness.ExtractCSharp(
            """
            using Sundew.GetText;

            public static class Strings
            {
                public static string Tr(string text) => Texts.L(text);

                public static void Run(string name) => Tr($"Hello {name}");
            }
            """,
            All);

        result.Keys.Should().BeEmpty();
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.FormattedBeforeCall);
    }

    [Test]
    public void Extract_When_AWrapperIsNotAnAlias_Then_ThePassThroughIsReportedWithAHint()
    {
        var result = ExtractionHarness.ExtractCSharp(
            """
            using Sundew.GetText;

            public static class Strings
            {
                public static string Tr(string text) => Texts.L(text);

                public static string TrC(string context, string text) => Texts.LC(context, text);
            }
            """);

        result.Diagnostics.Select(x => x.Id).Should().Equal(SgxDiagnostics.NotExtracted, SgxDiagnostics.NotConstant);
        result.Diagnostics[0].Message.Should().EndWith("; if Tr is your own wrapper, declare it with <SundewGetTextAlias Include=\"Tr\" As=\"L\" /> in the project, so sgx extracts its calls");
        result.Diagnostics[1].Message.Should().Contain("<SundewGetTextAlias Include=\"TrC\" As=\"LC\" />");
    }

    [Test]
    public void Extract_When_AnArgumentInTheAliasBodyIsNotAParameter_Then_ItIsStillReported()
    {
        var result = ExtractionHarness.ExtractCSharp(
            """
            using Sundew.GetText;

            public static class Strings
            {
                private static string field = "x";

                public static string TrC(string text) => Texts.LC(field, text);
            }
            """,
            All);

        result.DiagnosticIds.Should().Equal(SgxDiagnostics.NotConstant);
    }

    [Test]
    public void Extract_When_AWrapperFixesTheContext_Then_TheHintSaysItCannotBeAnAliasAndItsCallsAreReported()
    {
        const string Code = """
            using Sundew.GetText;

            public static class Strings
            {
                public static string Tr(string text) => Texts.LC("Menu", text);

                public static string A(string context) => Texts.LC(context, "A");

                public static object Run() => Tr("Open");
            }
            """;

        var noAlias = ExtractionHarness.ExtractCSharp(Code);
        var asL = ExtractionHarness.ExtractCSharp(Code, new Dictionary<string, AliasKind> { ["Tr"] = AliasKind.L });
        var asLc = ExtractionHarness.ExtractCSharp(Code, new Dictionary<string, AliasKind> { ["Tr"] = AliasKind.LC });

        noAlias.Diagnostics.Select(x => x.Message).Should().Contain(x => x.EndsWith("; Tr passes a fixed context ('\"Menu\"') to LC, so it cannot be declared as an alias: call LC where the text is, or write #pragma warning disable SGX0013 here", StringComparison.Ordinal))
            .And.Contain(x => x.EndsWith("; A passes a fixed text ('\"A\"') to LC, so it cannot be declared as an alias: call LC where the text is, or write #pragma warning disable SGX0001 here", StringComparison.Ordinal))
            .And.NotContain(x => x.Contains("SundewGetTextAlias", StringComparison.Ordinal));
        foreach (var result in new[] { asL, asLc })
        {
            result.Keys.Should().BeEmpty("extracting 'Open' without its context, or 'Open' as a context, would look up a text the run time never asks for");
            result.Diagnostics.Should().ContainSingle(x => x.Id == SgxDiagnostics.InvalidUsage).Which.Message.Should().StartWith("Strings.Tr(string text) passes a fixed context ('\"Menu\"') to LC, so the alias 'Tr' cannot say what it looks up; this call is not extracted");
        }
    }

    [Test]
    public void Extract_When_AnAliasCallGivesNoText_Then_ItIsReported()
    {
        var result = ExtractionHarness.ExtractCSharp(Wrap("TrC(\"Open\"); TrN(\"One file\", count: count);"), All);

        result.Keys.Should().BeEmpty();
        result.Diagnostics.Where(x => x.Id == SgxDiagnostics.InvalidUsage).Select(x => x.Message).Should().Equal(
            "this call to the alias 'TrC' (As=\"LC\": context, text) gives no text; nothing is extracted",
            "this call to the alias 'TrN' (As=\"LN\": text, pluralText, count) gives no plural text; nothing is extracted");
    }

    [Test]
    public void Extract_When_AnAliasIsOverloadedWithAnotherShape_Then_TheMatchingOverloadIsReadAndTheOtherIsReported()
    {
        var result = ExtractionHarness.ExtractCSharp(
            """
            using System;
            using Sundew.GetText;

            public static class Strings
            {
                public static string Over(string text) => Texts.L(text);

                public static string Over(FormattableString text) => Texts.L(text);

                public static string Over(string context, string text) => Texts.LC(context, text);

                public static object[] Run() => new object[] { Over("A"), Over("ctx", "B") };
            }
            """,
            new Dictionary<string, AliasKind> { ["Over"] = AliasKind.L });

        result.Keys.Should().Equal("~|~|A|~");
        result.Diagnostics.Should().ContainSingle().Which.Message.Should().Be("Strings.Over(string context, string text) passes its texts to LC, but the alias 'Over' is declared As=\"L\"; this call is not extracted (declare As=\"LC\", or give an overload with another shape its own name and alias)");
    }

    [Test]
    public void Extract_When_TheWrapperTakesItsParametersInAnotherOrderOrAsAnExtension_Then_TheBodyTellsTheirRoles()
    {
        var result = ExtractionHarness.ExtractCSharp(
            """
            using Sundew.GetText;

            public static class Strings
            {
                public static string TrC(string text, string context) => Texts.LC(context, text);

                public static string Tx(this string text) => Texts.L(text);

                public static object[] Run() => new object[] { TrC("Open", "Menu"), "Extension".Tx(), Strings.Tx("Static"), TrC(context: "File", text: "Save"), TrC(text: "Find", "Edit") };
            }
            """,
            new Dictionary<string, AliasKind> { ["TrC"] = AliasKind.LC, ["Tx"] = AliasKind.L });

        result.Keys.Should().Equal("~|Menu|Open|~", "~|~|Extension|~", "~|~|Static|~", "~|File|Save|~", "~|Edit|Find|~");
        result.Diagnostics.Should().BeEmpty();
    }

    [Test]
    [Arguments("TrC(category: \"Menu\", text: \"Open\");", "context")]
    [Arguments("\"Menu\".TrC(text: \"Open\");", "context")]
    [Arguments("TrN(count: count, \"One\", \"Many\");", "text")]
    public void Extract_When_AnUndeclaredAliasesNamesDoNotTellAPart_Then_NothingIsExtractedAndItIsReported(string call, string part)
    {
        var result = ExtractionHarness.ExtractCSharp(Wrap(call), All);

        result.Keys.Should().BeEmpty();
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.AliasByName, SgxDiagnostics.InvalidUsage);
        result.Diagnostics[1].Message.Should().Contain("gives no " + part + "; nothing is extracted");
    }

    [Test]
    public void Extract_When_TheWrappersBodyCallsAManagerOrAnotherWrapper_Then_ThatCallTellsTheRoles()
    {
        var result = ExtractionHarness.ExtractCSharp(
            """
            using Sundew.GetText;

            public static class Strings
            {
                public static string TrM(string text, string context) => LocalizationManager.Current.Particular(Texts.Domain, context, text);

                public static string TrG(string text, string context) => LocalizationManager.Current.GetParticularString(Texts.Domain, context, text);

                public static string TrA(string category, string label) => TrM(label, category);

                public static string TrO(string text, string context = "Default") => Texts.LC(context, text);

                public static object[] Run() => new object[] { TrM("A", "Menu"), TrM(text: "B", "Menu"), TrG("C", "Menu"), TrA("Menu", "D"), TrA(category: "Menu", "E"), TrO("F"), TrO(text: "G", "Menu") };
            }
            """,
            new Dictionary<string, AliasKind> { ["TrM"] = AliasKind.LC, ["TrG"] = AliasKind.LC, ["TrA"] = AliasKind.LC, ["TrO"] = AliasKind.LC });

        result.Keys.Should().Equal("~|Menu|A|~", "~|Menu|B|~", "~|Menu|C|~", "~|Menu|D|~", "~|Menu|E|~", "~|Default|F|~", "~|Menu|G|~");
        result.Diagnostics.Should().NotContain(x => x.Id == SgxDiagnostics.InvalidUsage);
    }

    [Test]
    public void Extract_When_TheWrapperGivesItsTextsToACatalogWithArguments_Then_TheTextIsNotReadAsADomain()
    {
        var result = ExtractionHarness.ExtractCSharp(
            """
            using Sundew.GetText;

            public sealed class Strings
            {
                private readonly ICatalog catalog = CatalogManager.Catalog;

                public string Tr(string text, params object[] args) => this.catalog.GetString(text, args);

                public object[] Run() => new object[] { this.Tr("Open"), this.Tr(text: "Hi {0}", "you") };
            }
            """,
            new Dictionary<string, AliasKind> { ["Tr"] = AliasKind.L });

        result.Keys.Should().Equal("~|~|Open|~", "~|~|Hi {0}|~");
    }

    [Test]
    public void Extract_When_OnlyOneOverloadCanTakeTheNamedArguments_Then_ThatOneIsRead()
    {
        var result = ExtractionHarness.ExtractCSharp(
            """
            using Sundew.GetText;

            public static class Strings
            {
                public static string Tr(string text, string context) => Texts.LC(context, text);

                public static string Tr(string context, int size, string text = "x") => Texts.LC(context, text);

                public static object[] Run() => new object[] { Tr(context: "Menu", text: "Open") };
            }
            """,
            new Dictionary<string, AliasKind> { ["Tr"] = AliasKind.LC });

        result.Keys.Should().Equal("~|Menu|Open|~");
        result.Diagnostics.Should().BeEmpty();
    }

    [Test]
    public void Extract_When_AnotherClassHasAMethodOfTheAliasName_Then_TheWrapperIsStillTheDeclaration()
    {
        var result = ExtractionHarness.ExtractCSharp(
            """
            using Sundew.GetText;

            public static class Strings
            {
                public static string TrN(string singular, string plural, long n) => Texts.LN(singular, plural, n);

                public static object[] Run(long k) => new object[] { TrN(n: k, plural: "files-1", singular: "file-1"), TrN($"{k} file-2", $"{k} files-2", k) };
            }

            public static class Other
            {
                public static string TrN(string a, string b, long c, int d) => a + b + c + d;
            }
            """,
            new Dictionary<string, AliasKind> { ["TrN"] = AliasKind.LN });

        result.Keys.Should().Equal("~|~|file-1|files-1");
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.FormattedBeforeCall);
    }

    [Test]
    public void Extract_When_AnAliasCallFitsNoDeclarationOrHasAnotherReceiver_Then_AnInfoSaysSo()
    {
        var result = ExtractionHarness.ExtractCSharp(
            """
            using Sundew.GetText;

            public static class Strings
            {
                public static string Write(string text) => Texts.L(text);

                public static void Run()
                {
                    System.Console.Write("Console", 1);
                    System.Console.Write("Console text");
                    Strings.Write("Own");
                }
            }
            """,
            new Dictionary<string, AliasKind> { ["Write"] = AliasKind.L });

        result.Keys.Should().Equal("~|~|Console text|~", "~|~|Own|~");
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.AliasByName, SgxDiagnostics.AliasByName);
        result.Diagnostics[0].Message.Should().Be("this call to 'Write' fits no declaration of the alias in this project (Strings.Write(string text)), so it is another method and is not extracted");
        result.Diagnostics[1].Message.Should().Be("'System.Console.Write' is read as the alias 'Write', which this project declares in Strings; sgx matches an alias by its name alone");
    }

    [Test]
    public async Task Run_When_TheProjectDeclaresAliases_Then_TheirCallsAreInThePotOfTheCallingProject()
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup>
              <ItemGroup>
                <SundewGetTextAlias Include="Tr;T" As="L" />
                <SundewGetTextAlias Include="TrC"><As>LC</As></SundewGetTextAlias>
              </ItemGroup>
            </Project>
            """);
        folder.Write("App/Code.cs", """
            using Sundew.GetText;

            public static class Code
            {
                public static string Tr(string text) => Texts.L(text);

                public static string T(string text) => Texts.L(text);

                public static string TrC(string context, string text) => Texts.LC(context, text);

                public static object[] Run() => new object[] { Tr("Open"), T("Save"), TrC("Menu", "Close") };
            }
            """);

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "-v", "App/App.csproj");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Error.Should().BeEmpty();
        PoReader.ReadFile(folder.GetPath("App/Catalogs/App.pot")).Entries.Select(x => (x.Context ?? "~") + "|" + x.Id).Should().Equal("~|Open", "~|Save", "Menu|Close");
    }

    [Test]
    public async Task Run_When_AliasesAreGivenOnTheCommandLine_Then_TheyApplyAndTheProjectsOwnWins()
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup>
              <ItemGroup><SundewGetTextAlias Include="TrC" As="LC" /></ItemGroup>
            </Project>
            """);
        folder.Write("App/Code.cs", """
            public static class Code
            {
                public static object[] Run(Strings s) => new object[] { s.Tr("Open"), s.TrC("Menu", "Close") };
            }
            """);

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "App/App.csproj", "--alias", "Tr=L", "--alias", "TrC=L");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        PoReader.ReadFile(folder.GetPath("App/Catalogs/App.pot")).Entries.Select(x => (x.Context ?? "~") + "|" + x.Id).Should().Equal("~|Open", "Menu|Close");
    }

    [Test]
    public async Task Run_When_AnAliasItemCannotBeUsed_Then_Sgx0021NamesTheProjectLineAndTheAliasIsIgnored()
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup>
              <ItemGroup>
                <SundewGetTextAlias Include="Tr" As="X" />
                <SundewGetTextAlias Include="L" As="L" />
                <SundewGetTextAlias Include="Tn" />
              </ItemGroup>
            </Project>
            """);
        folder.Write("App/Code.cs", "public static class Code { public static object[] Run(Strings s) => new object[] { s.Tr(\"A\"), s.Tn(\"B\"), Sundew.GetText.Texts.L(\"C\") }; }");

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "App/App.csproj");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        var project = folder.GetPath("App/App.csproj");
        result.Error.Should().Contain(project + "(4,5): warning SGX0021: the alias 'Tr' has As 'X': As must be L, LC, LN or LNC; it is ignored")
            .And.Contain(project + "(5,5): warning SGX0021: the alias 'L' is a method name sgx already extracts; it is ignored")
            .And.Contain(project + "(6,5): warning SGX0021: the alias 'Tn' has no As");
        PoReader.ReadFile(folder.GetPath("App/Catalogs/App.pot")).Entries.Select(x => x.Id).Should().Equal("C");
    }

    [Test]
    [Arguments("Tr=X")]
    [Arguments("Tr")]
    [Arguments("L=L")]
    [Arguments("=L")]
    public async Task Run_When_AnAliasOptionCannotBeUsed_Then_ExitCodeIs2(string alias)
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><PackageReference Include=\"Sundew.GetText\" /></ItemGroup></Project>");

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "App/App.csproj", "--alias", alias);

        result.ExitCode.Should().Be(ExitCodes.Usage);
        result.Error.Should().Contain("--alias " + alias);
        File.Exists(folder.GetPath("App/Catalogs/App.pot")).Should().BeFalse();
    }

    [Test]
    public async Task Run_When_TheInputFollowsTheAliases_Then_ItIsStillAnInput()
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><PackageReference Include=\"Sundew.GetText\" /></ItemGroup></Project>");
        folder.Write("App/Code.cs", "public static class Code { public static object Run(Strings s) => s.Tr(\"Open\"); }");

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "--alias", "Tr=L", "App/App.csproj");
        var asAlias = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "--alias", "App/App.csproj");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        PoReader.ReadFile(folder.GetPath("App/Catalogs/App.pot")).Entries.Select(x => x.Id).Should().Equal("Open");
        asAlias.ExitCode.Should().Be(ExitCodes.Usage);
        asAlias.Error.Should().Contain("--alias App/App.csproj: the alias 'App/App.csproj' is not a method name (write --alias Name=L, LC, LN or LNC; an input goes before --alias).");
    }

    [Test]
    public async Task Run_When_AnAliasIsGivenTwiceWithAnotherShape_Then_TheOptionIsAUsageErrorAndTheItemIsReported()
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup>
              <ItemGroup>
                <SundewGetTextAlias Include="Tr" As="L" />
                <SundewGetTextAlias Include="Tr" As="LC" />
              </ItemGroup>
            </Project>
            """);
        folder.Write("App/Code.cs", "public static class Code { public static object Run(Strings s) => s.Tr(\"Open\"); }");

        var option = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "App/App.csproj", "--alias", "Tn=L", "Tn=LC");
        var item = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "App/App.csproj");

        option.ExitCode.Should().Be(ExitCodes.Usage);
        option.Error.Should().Contain("--alias Tn=LC: the alias 'Tn' is already given as Tn=L; an alias has one shape.");
        item.ExitCode.Should().Be(ExitCodes.Success, item.All);
        item.Error.Should().Contain(folder.GetPath("App/App.csproj") + "(5,5): warning SGX0021: the alias 'Tr' is declared again with As 'LC'; the first, As 'L', is used");
        PoReader.ReadFile(folder.GetPath("App/Catalogs/App.pot")).Entries.Select(x => x.Id).Should().Equal("Open");
    }

    private static string Wrap(string call)
    {
        return "using Sundew.GetText;\n\npublic sealed class Strings\n{\n    public void Run(long count, string name)\n    {\n        " + call + "\n    }\n}\n";
    }
}
