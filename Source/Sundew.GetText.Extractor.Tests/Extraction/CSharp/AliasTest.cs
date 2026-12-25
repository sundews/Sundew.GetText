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
using Sundew.GetText.Generator.Analysis;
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
    public void Extract_When_TheWrapperGivesAManagerPluralTheTextOfItsCount_Then_ThatCallTellsTheRoles()
    {
        var result = ExtractionHarness.ExtractCSharp(
            """
            using System.Runtime.CompilerServices;
            using Sundew.GetText;

            public static class Strings
            {
                public static LocalizedPlural TrN(LocalizeFormat many, LocalizeFormat one, long n, [CallerArgumentExpression(nameof(n))] string? e = null) => LocalizationManager.Current.Plural(Texts.Domain, one, many, n, e);

                public static object Run(long n) => TrN($"{n} files", $"{n} file", n);
            }
            """,
            new Dictionary<string, AliasKind> { ["TrN"] = AliasKind.LN });

        result.Keys.Should().Equal("~|~|{n} file|{n} files");
        result.Diagnostics.Should().BeEmpty();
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
    [Arguments("html.Tr(\"Row\")", "html.Tr")]
    [Arguments("html?.Tr(\"Row\")", "html.Tr")]
    [Arguments("new Html().Tr(\"Row\")", "new Html().Tr")]
    [Arguments("Create().Tr(\"Row\")", "Create().Tr")]
    [Arguments("Html.Default.Tr(\"Row\")", "Html.Default.Tr")]
    public void Extract_When_AStaticAliasIsCalledOnAnObject_Then_AnInfoSaysThatItIsReadByName(string call, string method)
    {
        const string Html = "public class Html { public static Html Default = new Html(); public string Tr(string row) => row; static Html Create() => new Html(); static object Run(Html html) => ";
        var aliases = new Dictionary<string, AliasKind> { ["Tr"] = AliasKind.L };

        var generated = ExtractionHarness.ExtractCSharp(Html + call + "; }", aliases, aliases.Keys.ToHashSet());
        var written = ExtractionHarness.ExtractCSharp("static class Own { public static string Tr(string text) => Texts.L(text); } " + Html + call + "; }", aliases);

        generated.Keys.Should().Equal("~|~|Row|~");
        generated.Diagnostics.Select(x => x.Id + ": " + x.Message).Should().Equal("SGX0022: '" + method + "' is read as the alias 'Tr', which this project declares in Texts; sgx matches an alias by its name alone");
        written.Diagnostics.Select(x => x.Id).Should().Equal("SGX0022");
    }

    [Test]
    [Arguments("static string Tr(string text) => Tr(text, 1); static string Tr(string text, int x) => Texts.L(text);", "Tr(\"A\"), Tr(\"B\", 1)", "~|~|A|~,~|~|B|~")]
    [Arguments("static string Tr(int x, string text) => Tr(text, x); static string Tr(string text, int x) => Texts.L(text);", "Tr(\"A\", 1), Tr(1, \"B\")", "~|~|A|~,~|~|B|~")]
    [Arguments("static string TrC(string text) => TrC(text, null); static string TrC(string text, string context) => Texts.LC(context, text);", "TrC(\"A\"), TrC(\"B\", \"Menu\")", "~|~|A|~,~|Menu|B|~")]
    [Arguments("static string TrC(string text, string context = null) => context is null ? Texts.L(text) : Texts.LC(context, text);", "TrC(\"A\"), TrC(\"B\", \"Menu\")", "~|~|A|~,~|Menu|B|~")]
    [Arguments("static string Tr(string text) => text.Length == 0 ? Texts.L(\"Empty\") : Texts.L(text);", "Tr(\"A\")", "~|~|Empty|~,~|~|A|~")]
    [Arguments("static string TrN(string one, string many, int count) => Texts.LN(one, many, count); static string TrN(string one, string many, System.Collections.Generic.IReadOnlyList<int> xs) => Texts.LN(one, many, xs.Count);", "TrN(\"{0} f\", \"{0} fs\", xs)", "~|~|{0} f|{0} fs")]
    [Arguments("static string Tr(string text) => Texts.L(text); static string Tr(string message, object arg) => string.Format(message, arg);", "Tr(\"A\")", "~|~|A|~")]
    [Arguments("static string Tr(string text, object tag = null) => Texts.L(text); static string Tr(object arg, string message) => string.Format(message, arg);", "Tr(\"A\", arg)", "~|~|A|~")]
    [Arguments("static string Tr(string text, params object[] args) => string.Format(Tr(text), args); static string Tr(string text) => Texts.L(text);", "Tr(\"Hi {0} {1}\", 1, 2)", "~|~|Hi {0} {1}|~")]
    public void Extract_When_TheBodyHasOtherCallsOrTheWrapperIsOverloaded_Then_ItsTextsAreExtracted(string members, string calls, string expected)
    {
        var result = ExtractionHarness.ExtractCSharp(
            "using Sundew.GetText; public static class Strings { " + members + " static object[] Run(System.Collections.Generic.List<int> xs, object arg) => new object[] { " + calls + " }; }",
            All);

        string.Join(",", result.Keys).Should().Be(expected);
        result.Diagnostics.Should().BeEmpty();
    }

    [Test]
    public void Extract_When_AnOverrideOrADecoratorPassesTheTextOn_Then_ItIsAWrapperToo()
    {
        var result = ExtractionHarness.ExtractCSharp(
            """
            using Sundew.GetText;

            public class Strings
            {
                public virtual string TrC(string text, string context) => Texts.LC(context, text);
            }

            public class Derived : Strings
            {
                public override string TrC(string label, string category) => base.TrC(label, category);
            }

            public class Decorator
            {
                public static string TrC(Strings inner, string label, string category) => inner.TrC(label, category);

                public object[] Run(Derived derived) => new object[] { derived.TrC(category: "Menu", label: "Open"), Decorator.TrC(derived, "Save", "File") };
            }
            """,
            All);

        result.Keys.Should().Equal("~|Menu|Open|~", "~|File|Save|~");
        result.Diagnostics.Should().BeEmpty();
    }

    [Test]
    public void Extract_When_AnOverloadFixesAPartForAnother_Then_ItsCallsAreReported()
    {
        var result = ExtractionHarness.ExtractCSharp(
            """
            using Sundew.GetText;

            public static class Strings
            {
                public static string TrC(string text) => TrC("Menu", text);

                public static string TrC(string context, string text) => Texts.LC(context, text);

                public static string TrC(bool isOpen) => TrC("Menu", isOpen ? "Opened" : "Closed");

                public static object Run() => TrC("Open");
            }
            """,
            All);

        result.Keys.Should().BeEmpty();
        result.Diagnostics.Should().ContainSingle(x => x.Id == SgxDiagnostics.InvalidUsage).Which.Message.Should().StartWith("Strings.TrC(string text) passes a fixed context ('\"Menu\"') to LC");
    }

    [Test]
    public void Extract_When_AnotherMethodOfTheNameCallsOneOfAnotherClass_Then_ItIsNoWrapper()
    {
        var result = ExtractionHarness.ExtractCSharp(
            """
            using Sundew.GetText;

            public static class Strings
            {
                public static string Write(string text) => Texts.L(text);
            }

            public static class Log
            {
                public static void Write(string message, int level) => System.Console.Write(message);

                public static void Run() => Log.Write("Started", 1);
            }
            """,
            new Dictionary<string, AliasKind> { ["Write"] = AliasKind.L });

        result.Keys.Should().BeEmpty();
        result.DiagnosticIds.Should().OnlyContain(x => x == SgxDiagnostics.AliasByName);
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
    [Arguments("Tr(\"Open\")", "~|Open|")]
    [Arguments("Tr($\"Hello {name}\")", "~|Hello {name}|")]
    [Arguments("Tr(text: \"Open\")", "~|Open|")]
    [Arguments("Texts.Tr(\"Open\")", "~|Open|")]
    [Arguments("App.Texts.Tr(\"Open\")", "~|Open|")]
    [Arguments("TrC(\"Menu\", \"Open\")", "Menu|Open|")]
    [Arguments("TrC(text: \"Open\", context: \"Menu\")", "Menu|Open|")]
    [Arguments("TrN(\"{0} file\", \"{0} files\", n)", "~|{0} file|{0} files")]
    [Arguments("TrN($\"{n} file\", $\"{n} files\", count: n)", "~|{n} file|{n} files")]
    [Arguments("TrN(pluralText: \"{0} files\", text: \"{0} file\", count: n)", "~|{0} file|{0} files")]
    [Arguments("TrNC(\"Menu\", \"{0} file\", \"{0} files\", n)", "Menu|{0} file|{0} files")]
    public void ExtractCSharp_When_TheAliasIsGenerated_Then_ItsCallsAreReadLikeTheShorthandAndNothingIsReported(string call, string expected)
    {
        var aliases = new Dictionary<string, AliasKind> { ["Tr"] = AliasKind.L, ["TrC"] = AliasKind.LC, ["TrN"] = AliasKind.LN, ["TrNC"] = AliasKind.LNC };
        var code = "namespace App; public static class Usage { public static object Run(string name, int n) => " + call + "; }";

        var generated = ExtractionHarness.ExtractCSharp(code, aliases, aliases.Keys.ToHashSet());
        var shorthand = ExtractionHarness.ExtractCSharp(code.Replace("Tr", "L"));
        var notGenerated = ExtractionHarness.ExtractCSharp(code, aliases);

        generated.Diagnostics.Should().BeEmpty();
        generated.Texts.Select(x => (x.Context ?? "~") + "|" + x.Id + "|" + x.IdPlural).Should().Equal(expected);
        generated.Texts.Should().BeEquivalentTo(shorthand.Texts);
        notGenerated.Diagnostics.Select(x => x.Id).Should().Contain("SGX0022");
    }

    [Test]
    public void ExtractCSharp_When_AGeneratedAliasIsCalledOfAnotherType_Then_Sgx0022StillSaysThatItIsReadByName()
    {
        var aliases = new Dictionary<string, AliasKind> { ["Tr"] = AliasKind.L };

        var result = ExtractionHarness.ExtractCSharp("public static class Usage { public static object Run() => Library.Strings.Tr(\"Open\"); }", aliases, aliases.Keys.ToHashSet());

        result.Diagnostics.Select(x => x.Id).Should().Equal("SGX0022");
        result.Texts.Select(x => x.Id).Should().Equal("Open");
    }

    [Test]
    public void ExtractCSharp_When_AWrapperCallsAGeneratedAlias_Then_ItIsReadThroughIt()
    {
        var aliases = new Dictionary<string, AliasKind> { ["Tr"] = AliasKind.L, ["Say"] = AliasKind.L };

        var result = ExtractionHarness.ExtractCSharp("public static class Usage { static object Say(int size, string caption) => Tr(caption); public static object Run() => Say(1, \"Open\"); }", aliases, new HashSet<string> { "Tr" });

        result.Diagnostics.Should().BeEmpty();
        result.Texts.Select(x => x.Id).Should().Equal("Open");
    }

    [Test]
    public async Task Run_When_TheProjectGeneratesItsWrappers_Then_TheirCallsAreExtractedWithoutADiagnostic()
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup>
              <ItemGroup>
                <SundewGetTextAlias Include="Tr;T" As="L" Generate="true" />
                <SundewGetTextAlias Include="LC"><As>TrC</As><Generate>True</Generate></SundewGetTextAlias>
                <SundewGetTextAlias Include="TrX" As="L" Generate="yes" />
                <SundewGetTextAlias Include="TrY" As="L" Generate="false" />
              </ItemGroup>
            </Project>
            """);
        folder.Write("App/Code.cs", "namespace App; public static class Code { public static object[] Run() => new object[] { Tr(\"Open\"), T(\"Save\"), TrC(\"Menu\", \"Close\"), TrX(\"Exit\"), TrY(\"Yes\") }; }");

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "-v", "App/App.csproj");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        var errors = result.All.Split('\n').Where(x => x.Contains("SGX")).ToList();
        errors.Should().HaveCount(3);
        errors.Should().ContainSingle(x => x.Contains("App.csproj(6,5): warning SGX0021: the alias 'TrX' has Generate 'yes': write true or false; no method is generated for it"));
        errors.Where(x => x.Contains("SGX0022")).Should().HaveCount(2).And.OnlyContain(x => (x.Contains("'TrX'") || x.Contains("'TrY'")) && x.Contains("with Generate=\"true\" on its item, it is generated in this project"));
        PoReader.ReadFile(folder.GetPath("App/Catalogs/App.pot")).Entries.Select(x => (x.Context ?? "~") + "|" + x.Id).Should().BeEquivalentTo("~|Open", "~|Save", "Menu|Close", "~|Exit", "~|Yes");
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
        result.Error.Should().Contain(project + "(4,5): warning SGX0021: the alias 'Tr' has As 'X': one of them must be L, LC, LN or LNC; it is ignored")
            .And.Contain(project + "(5,5): warning SGX0021: the alias 'L' has As 'L', and both are built in: one of them must be the name of your own method; it is ignored")
            .And.Contain(project + "(6,5): warning SGX0021: the alias 'Tn' has no As");
        PoReader.ReadFile(folder.GetPath("App/Catalogs/App.pot")).Entries.Select(x => x.Id).Should().Equal("C");
    }

    [Test]
    [Arguments("Include=\"L\" As=\"LC\"", "the alias 'L' has As 'LC', and both are built in: one of them must be the name of your own method; it is ignored")]
    [Arguments("Include=\"Translate\" As=\"Tr\"", "the alias 'Translate' has As 'Tr': one of them must be L, LC, LN or LNC; it is ignored")]
    [Arguments("Include=\"L\" As=\"GetString\"", "the alias 'GetString' is a method name sgx already extracts; it is ignored")]
    [Arguments("Include=\"GetString\" As=\"L\"", "the alias 'GetString' is a method name sgx already extracts; it is ignored")]
    [Arguments("Include=\"L\"", "the alias 'L' has no As: write the name of your own method there; it is ignored")]
    [Arguments("Include=\"L\" As=\"Translate it\"", "the alias 'Translate it' is not a method name; it is ignored")]
    [Arguments("Include=\"L\" As=\"Translate;T\"", "the alias 'Translate;T' is more than one method name: declare each on its own, or write Include=\"Translate;T\" As=\"L\"; it is ignored")]
    public async Task Run_When_TheSidesOfAnAliasItemCannotBeUsed_Then_Sgx0021SaysWhyAndTheOtherAliasesCount(string attributes, string expected)
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup>
              <ItemGroup>
                <SundewGetTextAlias {attributes} />
                <SundewGetTextAlias Include="L" As="Tr" />
              </ItemGroup>
            </Project>
            """);
        folder.Write("App/Code.cs", "public static class Code { public static object Run(Strings s) => new object[] { s.Tr(\"Open\"), s.Translate(\"Save\") }; }");

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "App/App.csproj");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Error.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Should().Equal(folder.GetPath("App/App.csproj") + "(4,5): warning SGX0021: " + expected);
        PoReader.ReadFile(folder.GetPath("App/Catalogs/App.pot")).Entries.Select(x => x.Id).Should().Equal("Open");
    }

    [Test]
    public async Task Run_When_TheShapeOfAnAliasIsWrittenFirst_Then_ItIsTheSameAliasAsAnItemAndAsAnOption()
    {
        using var folder = new TempFolder();
        const string Reference = "<ItemGroup><PackageReference Include=\"Sundew.GetText\" /></ItemGroup>";
        folder.Write("Items/Items.csproj", $"""
            <Project Sdk="Microsoft.NET.Sdk">
              {Reference}
              <ItemGroup>
                <SundewGetTextAlias Include="L" As="Tr" />
                <SundewGetTextAlias Include="L" As="Translate" />
                <SundewGetTextAlias Include="Tr" As="L" />
                <SundewGetTextAlias Include="LC"><As>TrC</As></SundewGetTextAlias>
                <SundewGetTextAlias Include="LN" As="TrN" />
              </ItemGroup>
            </Project>
            """);
        folder.Write("Options/Options.csproj", $"<Project Sdk=\"Microsoft.NET.Sdk\">{Reference}</Project>");
        foreach (var name in new[] { "Items", "Options" })
        {
            folder.Write(name + "/Code.cs", "public static class Code { public static object Run(Strings s) => new object[] { s.Tr(\"Open\"), s.Translate(\"Save\"), s.TrC(\"Menu\", \"Close\"), s.TrN(\"One file\", \"{0} files\", 2) }; }");
        }

        var items = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "Items/Items.csproj");
        var options = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "Options/Options.csproj", "--alias", "L=Tr", "L=Translate", "Tr=L", "LC=TrC", "LN = TrN");

        foreach (var (result, name) in new[] { (items, "Items"), (options, "Options") })
        {
            result.ExitCode.Should().Be(ExitCodes.Success, result.All);
            result.Error.Should().BeEmpty();
            PoReader.ReadFile(folder.GetPath(name + "/Catalogs/" + name + ".pot")).Entries.Select(x => (x.Context ?? "~") + "|" + x.Id + "|" + x.IdPlural).Should().BeEquivalentTo("~|Open|", "~|Save|", "Menu|Close|", "~|One file|{0} files");
        }
    }

    [Test]
    public async Task Run_When_AnAliasIsGivenAgainInTheOtherOrderWithAnotherShape_Then_ItIsAConflict()
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup>
              <ItemGroup>
                <SundewGetTextAlias Include="Tr" As="L" />
                <SundewGetTextAlias Include="LC" As="Tr" />
              </ItemGroup>
            </Project>
            """);
        folder.Write("App/Code.cs", "public static class Code { public static object Run(Strings s) => s.Tr(\"Open\"); }");

        var option = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "App/App.csproj", "--alias", "L=Tn", "Tn=LC");
        var item = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "App/App.csproj");

        option.ExitCode.Should().Be(ExitCodes.Usage);
        option.Error.Should().Contain("--alias Tn=LC: the alias 'Tn' is already given as Tn=L; an alias has one shape.");
        item.ExitCode.Should().Be(ExitCodes.Success, item.All);
        item.Error.Should().Contain(folder.GetPath("App/App.csproj") + "(5,5): warning SGX0021: the alias 'Tr' is declared again, with the shape LC; the first, with L, is used");
    }

    [Test]
    [Arguments("Tr=X")]
    [Arguments("Tr")]
    [Arguments("L")]
    [Arguments("L=L")]
    [Arguments("L=LC")]
    [Arguments("L=Text")]
    [Arguments("Text=L")]
    [Arguments("Tr=Translate")]
    [Arguments("=L")]
    [Arguments("L=")]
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
    [Arguments("LC=Tr;Translate")]
    [Arguments("Tr; Translate;=LC")]
    public async Task Run_When_AnAliasOptionHasSeveralNames_Then_TheErrorShowsHowToGiveThem(string alias)
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><PackageReference Include=\"Sundew.GetText\" /></ItemGroup></Project>");
        var names = alias.Replace("LC=", string.Empty).Replace("=LC", string.Empty);

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "App/App.csproj", "--alias", alias);

        result.ExitCode.Should().Be(ExitCodes.Usage);
        result.Error.Should().Contain("--alias " + alias + ": the alias '" + names + "' is more than one method name: declare each on its own, as in --alias LC=Tr LC=Translate (write --alias").And.NotContain("Include");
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
        asAlias.Error.Should().Contain("--alias App/App.csproj: the alias 'App/App.csproj' is not a method name (write --alias Name=L, LC, LN or LNC, or the other way round; an input goes before --alias).");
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
        item.Error.Should().Contain(folder.GetPath("App/App.csproj") + "(5,5): warning SGX0021: the alias 'Tr' is declared again, with the shape LC; the first, with L, is used");
        PoReader.ReadFile(folder.GetPath("App/Catalogs/App.pot")).Entries.Select(x => x.Id).Should().Equal("Open");
    }

    private static string Wrap(string call)
    {
        return "using Sundew.GetText;\n\npublic sealed class Strings\n{\n    public void Run(long count, string name)\n    {\n        " + call + "\n    }\n}\n";
    }
}
