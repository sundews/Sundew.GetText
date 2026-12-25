// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OtherProjectWrapperTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Sundew.GetText.Generator.Tests.Infrastructure;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// A wrapper such as <c>static LocalizedText Tr(string text) => L(text)</c> looks up in the domain of the project it is compiled in, while sgx
/// puts the texts of its calls into the catalog of the project that calls it. SGT0012 reports a call where the two certainly differ.
/// </summary>
public class OtherProjectWrapperTest
{
    private const string Library = """
        namespace Library
        {
            using System;
            using System.Globalization;
            using System.Runtime.CompilerServices;
            using Sundew.GetText;

            public static class Strings
            {
                public static LocalizedText Tr(string text) => L(text);
                public static LocalizedText Tr(LocalizeFormat text) => L(text);
                public static LocalizedText Tr(LocalizableText text) => L(text);
                public static string Tr(string text, CultureInfo culture) => L(text);
                public static LocalizedText Tr(string text, string? context = null, int size = 0) => context is null ? L(text) : LC(context, text);
                public static LocalizedPlural TrN(string text, string pluralText, long count, [CallerArgumentExpression("count")] string? countExpression = null) => LN(text, pluralText, count, countExpression);
                public static string TrS(string text) => L(text);
                public static LocalizedText TrX(this string text) => L(text);
                public static string ExtS(this string text) => L(text);
                public static string TrA(string text, params object[] args) => string.Format(L(text), args);
                public static LocalizedText TrC(string text, string context) => LC(context, text);
                public static LocalizedText TrO(string caption) => L(caption);
                public static LocalizedText TrM(string text, LocalizationManager manager) => manager.Text(Texts.Domain, text);
            }

            public static class DomainStrings
            {
                public static LocalizedText Tr(string text, string domain) => LocalizationManager.Current.Text(domain, text);
                public static LocalizedText Tr(string text, Type owner) => LocalizationManager.Current.Text(owner.Assembly.GetName().Name!, text);
                public static LocalizedText Tr<TOwner>(string text) => LocalizationManager.Current.Text(typeof(TOwner).Assembly.GetName().Name!, text);
                public static LocalizedText Tr(DomainTexts texts, string text) => texts.L(text);
                public static LocalizedText Tr(string text, object owner) => LocalizationManager.Current.Text(owner.GetType().Name, text);
            }

            public static class OwnedStrings<TOwner>
            {
                public static LocalizedText Tr(string text) => LocalizationManager.Current.Text(typeof(TOwner).Assembly.GetName().Name!, text);
            }

            public static class SettableStrings
            {
                public static string CatalogDomain { get; set; } = "Library";
                public static LocalizedText Tr(string text) => LocalizationManager.Current.Text(CatalogDomain, text);
            }

            public static class InitializedStrings
            {
                private static string used = "Library";
                public static void Initialize(string domain) => used = domain;
                public static LocalizedText Tr(string text) => LocalizationManager.Current.Text(used, text);
            }

            public class Translator
            {
                private readonly string domain;
                public Translator(string domain) => this.domain = domain;
                public LocalizedText Tr(string text) => LocalizationManager.Current.Text(this.domain, text);
            }

            public interface ITranslator
            {
                LocalizedText Tr(string text);
            }

            public static class Dialog
            {
                public static void Show(string text) => Console.Write(text);
                public static void ShowLive(ILocalized text) => Console.Write(text);
                public static string Quote(string text) => "\"" + text + "\"";
                public static object Tr(string text) => text;
                public static LocalizedText TrLive(ILocalized text) => L("Library");
            }

            internal static partial class Texts
            {
                public static LocalizedText Tr(string text) => L(text);
            }
        }
        """;

    private const string Aliases = "Tr=L||TrN=LN||TrS=L||TrX=L||TrM=L||ExtS=L||TrA=L||TrC=LC||TrO=L||Show=L||ShowLive=L||TrLive=L||Quote=L";

    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da");

    [Test]
    [Arguments("Strings.Tr(\"Open\")")]
    [Arguments("Tr(\"Open\")")]
    [Arguments("Tr($\"Hello {name}\")")]
    [Arguments("Tr($\"Hello {L(\"Save\")}\")")]
    [Arguments("Tr(name)")]
    [Arguments("Tr(\"Open\", CultureInfo.CurrentUICulture)")]
    [Arguments("Tr(\"Open\", \"Menu\")")]
    [Arguments("TrN(\"One of {1}\", \"{0} of {1} files\", n)")]
    [Arguments("TrS(\"Open\")")]
    [Arguments("\"Open\".TrX()")]
    [Arguments("TrM(\"Open\", LocalizationManager.Default)")]
    public async Task Analyze_When_AnAliasBindsToTheWrapperOfAnotherProject_Then_OnlySgt0012IsReported(string call)
    {
        var diagnostics = await AnalyzeAsync(CreateApp(call));

        diagnostics.Select(x => x.Id + ":" + x.Location.SourceTree!.GetText().ToString(x.Location.SourceSpan)).Should().Equal("SGT0012:" + call);
        diagnostics[0].Severity.Should().Be(DiagnosticSeverity.Warning);
    }

    [Test]
    public async Task Analyze_When_TheProjectHasNoWrapper_Then_TheMessageNamesBothProjectsAndTheItemThatGeneratesOne()
    {
        var project = CreateApp("Tr(\"Open\")");

        (await AnalyzeAsync(project)).Single().GetMessage().Should().Be("'Tr' is a method of 'Library' and looks its texts up in that project's catalog 'library-texts', while sgx puts the texts of this call into the catalog of this project; generate 'Tr' in this project with <SundewGetTextAlias Include=\"Tr\" As=\"L\" Generate=\"true\" />");
    }

    [Test]
    [Arguments("", "Tr=L=true", "Library.Strings.Tr(\"Open\")", "call 'Texts.Tr' of this project")]
    [Arguments("public static class Own { public static LocalizedText Tr(string text) => L(text); }", "", "Library.Strings.Tr(\"Open\")", "call 'Own.Tr' of this project")]
    [Arguments("public static class Own { public static LocalizedText Tr(string text) => Library.Strings.Tr(text); }", "", "Own.Tr(\"Open\")", "call 'L' in this wrapper")]
    public async Task Analyze_When_TheProjectHasAWrapperToo_Then_TheMessageNamesIt(string own, string generated, string call, string expected)
    {
        var project = CreateApp(call, own, "using Sundew.GetText;");
        project.Properties["SundewGetTextGeneratedAliases"] = generated;

        (await AnalyzeAsync(project)).Select(x => x.Id + ":" + x.GetMessage().Split("; ").Last()).Should().Equal("SGT0012:" + expected);
    }

    [Test]
    [Arguments("TrS(\"Open\")", "generate 'TrS' in this project with <SundewGetTextAlias Include=\"TrS\" As=\"L\" Generate=\"true\" />")]
    [Arguments("TrA(\"Open\")", "generate 'TrA' in this project with <SundewGetTextAlias Include=\"TrA\" As=\"L\" Generate=\"true\" />")]
    [Arguments("TrA(\"Open {0}\", 1)", "write a wrapper 'TrA' in this project that takes these arguments")]
    [Arguments("TrM(\"Open\", LocalizationManager.Default)", "write a wrapper 'TrM' in this project that takes these arguments")]
    [Arguments("\"Open\".TrX()", "generate 'TrX' in this project with <SundewGetTextAlias Include=\"TrX\" As=\"L\" Generate=\"true\" />, and call it as 'TrX(text)'")]
    [Arguments("name?.TrX()", "generate 'TrX' in this project with <SundewGetTextAlias Include=\"TrX\" As=\"L\" Generate=\"true\" />, and call it as 'TrX(text)'")]
    [Arguments("TrC(\"Open\", \"Menu\")", "generate 'TrC' in this project with <SundewGetTextAlias Include=\"TrC\" As=\"LC\" Generate=\"true\" />, and call it as 'TrC(context, text)'")]
    [Arguments("TrC(text: \"Open\", context: \"Menu\")", "generate 'TrC' in this project with <SundewGetTextAlias Include=\"TrC\" As=\"LC\" Generate=\"true\" />")]
    [Arguments("TrO(caption: \"Open\")", "generate 'TrO' in this project with <SundewGetTextAlias Include=\"TrO\" As=\"L\" Generate=\"true\" />, and call it as 'TrO(text)'")]
    [Arguments("TrN(\"One file\", \"{0} files\", n)", "generate 'TrN' in this project with <SundewGetTextAlias Include=\"TrN\" As=\"LN\" Generate=\"true\" />")]
    public async Task Analyze_When_TheProjectHasNoWrapper_Then_TheMessageSaysWhatFitsTheCall(string call, string expected)
    {
        (await AnalyzeAsync(CreateApp(call))).Select(x => x.Id + ":" + x.GetMessage().Split("; ").Last()).Should().Equal("SGT0012:" + expected);
    }

    [Test]
    [Arguments("Strings.TrS(\"Open\")", "call 'Texts.TrS' of this project")]
    [Arguments("TrS(\"Open\")", "call 'Texts.TrS' of this project")]
    [Arguments("\"Open\".ExtS()", "call 'Texts.ExtS(text)' of this project")]
    [Arguments("Strings.ExtS(\"Open\")", "call 'Texts.ExtS' of this project")]
    [Arguments("\"Open\".TrX()", "call 'Texts.TrX(text)' of this project")]
    [Arguments("TrA(\"Open {0}\", 1)", "write an overload of 'Texts.TrA' in this project that takes these arguments")]
    [Arguments("TrC(\"Open\", \"Menu\")", "call 'Texts.TrC(context, text)' of this project")]
    public async Task Analyze_When_TheProjectGeneratesTheWrapperButTheCallStillBindsToTheOther_Then_ItIsReported(string call, string expected)
    {
        var project = CreateApp(call);
        project.Properties["SundewGetTextGeneratedAliases"] = "TrS=L=true||ExtS=L=true||TrX=L=true||TrA=L=true||TrC=LC=true";

        (await AnalyzeAsync(project)).Select(x => x.Id + ":" + x.GetMessage().Split("; ").Last()).Should().Equal("SGT0012:" + expected);
    }

    [Test]
    [Arguments("internal static partial class Texts { public static string TrA(string text, params object[] args) => string.Format(L(text), args); }", "Library.Strings.TrA(\"Open {0}\", 1)", "SGT0012:call 'Texts.TrA' of this project")]
    [Arguments("public static class Own { public static LocalizedText TrX(this string text) => L(text); }", "Library.Strings.TrX(\"Open\")", "SGT0012:call 'Own.TrX' of this project")]
    [Arguments("public static class Own { public static LocalizedText TrM(string text) => L(text); }", "Library.Strings.TrM(\"Open\", LocalizationManager.Default)", "SGT0012:write an overload of 'Own.TrM' in this project that takes these arguments")]
    [Arguments("public static class Own { private static LocalizedText Tr(string text) => L(text); }", "Library.Strings.Tr(\"Open\")", "SGT0012:call 'Own.Tr' of this project")]
    [Arguments("public static class Own { public static string TrS(string text) => L(text); }", "Library.Strings.TrS(\"Open\")", "")]
    public async Task Analyze_When_TheProjectWritesItsWrapperItself_Then_TheMessageNamesItWhenItTakesTheCall(string own, string call, string expected)
    {
        var project = CreateApp(call, own, "using Sundew.GetText;");

        string.Join(",", (await AnalyzeAsync(project)).Select(x => x.Id + ":" + x.GetMessage().Split("; ").Last())).Should().Be(expected);
    }

    [Test]
    [Arguments("Tr(Localizable(\"Open\"))")]
    [Arguments("DomainStrings.Tr(\"Open\", \"App\")")]
    [Arguments("DomainStrings.Tr(\"Open\", typeof(Usage))")]
    [Arguments("DomainStrings.Tr<string>(\"Open\")")]
    [Arguments("DomainStrings.Tr(new DomainTexts(LocalizationManager.Default, \"App\"), \"Open\")")]
    [Arguments("DomainStrings.Tr(\"Open\", new object())")]
    [Arguments("OwnedStrings<string>.Tr(\"Open\")")]
    [Arguments("SettableStrings.Tr(\"Open\")")]
    [Arguments("InitializedStrings.Tr(\"Open\")")]
    [Arguments("new Translator(\"App\").Tr(\"Open\")")]
    [Arguments("((ITranslator)null!).Tr(\"Open\")")]
    [Arguments("Dialog.Tr(\"Open\")")]
    [Arguments("Dialog.TrLive(L(\"Open\"))")]
    [Arguments("Library.Texts.Tr(\"Open\")")]
    [Arguments("Library.Texts.L(\"Open\")")]
    [Arguments("L(\"Open\")")]
    public async Task Analyze_When_TheMethodMayUseThisProjectsCatalogOrTakesATranslatedText_Then_NothingIsReported(string call)
    {
        (await AnalyzeAsync(CreateApp(call))).Should().BeEmpty();
    }

    [Test]
    [Arguments("TrS(L(\"Open\"))")]
    [Arguments("TrS(L(\"Open\").Text)")]
    [Arguments("Strings.TrX(LC(\"Menu\", \"Open\"))")]
    [Arguments("Dialog.Quote(L(\"Open\"))")]
    public async Task Analyze_When_TheTextIsTranslatedAlready_Then_OnlyItsBeingNoConstantIsReported(string call)
    {
        (await AnalyzeAsync(CreateApp(call))).Select(x => x.Id).Should().Equal("SGT0001");
    }

    [Test]
    public async Task Analyze_When_AMethodShowsATranslatedText_Then_ItIsNoWrapper()
    {
        var project = CreateApp("L(\"x\")", "public static class Window { public static void Run() { Dialog.Show(L(\"Save\")); Dialog.Show(\"Save\"); ShowLive(L(\"Save\")); } }");
        project.Sources[0] = project.Sources[0].Replace("using static Library.Strings;", "using static Library.Strings; using static Library.Dialog;");

        (await AnalyzeAsync(project)).Should().NotContain(x => x.Id == "SGT0012");
    }

    [Test]
    [Arguments("", "SGT0012")]
    [Arguments("LocalizationManager.RegisterCatalogs(\"library-texts\", new FolderCatalogSource(\"locales\"));", "")]
    [Arguments("LocalizationManager.RegisterCatalogs(source: new FolderCatalogSource(\"locales\"), domain: Names.Library);", "")]
    [Arguments("LocalizationManager.RegisterCatalogs(name, new FolderCatalogSource(\"locales\"));", "")]
    [Arguments("LocalizationManager.RegisterCatalogs(\"Plugin\", new FolderCatalogSource(\"locales\"));", "SGT0012")]
    [Arguments("Texts.RegisterCatalogs();", "SGT0012")]
    public async Task Analyze_When_TheProjectRegistersCatalogsForTheDomainOfTheWrapper_Then_NothingIsReported(string registration, string expected)
    {
        var project = CreateApp("Tr(\"Open\")", "public static class Names { public const string Library = \"library-\" + \"texts\"; } public static class Start { public static void Run(string name) { " + registration + " } }");

        string.Join(",", (await AnalyzeAsync(project)).Select(x => x.Id)).Should().Be(expected);
    }

    [Test]
    [Arguments("true")]
    [Arguments("false")]
    public async Task Analyze_When_BothProjectsUseOneDomain_Then_NothingIsReported(string texts)
    {
        var project = CreateApp("Tr(\"Open\")");
        project.Sources.Add("[assembly: Sundew.GetText.LocalizationDomain(\"library-texts\")]");
        project.Properties["SundewGetTextTexts"] = texts;

        (await AnalyzeAsync(project)).Should().BeEmpty();
    }

    [Test]
    public async Task Analyze_When_TheWrappersFileIsLinkedIntoTheProject_Then_NothingIsReported()
    {
        var project = new TestProject(
            "namespace Shared; using Sundew.GetText; public static class Strings { public static LocalizedText Tr(string text) => L(text); }",
            "namespace Probe; using static Shared.Strings; public static class Usage { public static object Run() => Tr(\"Open\"); }");
        project.Properties["SundewGetTextAliases"] = Aliases;

        (await AnalyzeAsync(project)).Should().BeEmpty();
    }

    [Test]
    public async Task Analyze_When_TheAliasIsNotDeclared_Then_NothingIsReported()
    {
        var project = CreateApp("Tr(\"Open\")");
        project.Properties["SundewGetTextAliases"] = string.Empty;

        (await AnalyzeAsync(project)).Should().BeEmpty();
    }

    [Test]
    public async Task Analyze_When_TheOtherProjectHasNoCatalogsOfItsOwn_Then_NothingIsReported()
    {
        var library = new TestProject("namespace Library { using Sundew.GetText; public static class Strings { public static string Domain = \"\"; public static LocalizedText Tr(string text) => LocalizationManager.Current.Text(\"App\", text); } }") { AssemblyName = "Library" };
        library.Properties["SundewGetTextTexts"] = "false";
        var project = CreateApp("Tr(\"Open\")", library: library);

        (await AnalyzeAsync(project)).Should().BeEmpty();
    }

    [Test]
    public async Task Analyze_When_TheWarningIsSwitchedOffAtTheCall_Then_ItIsSuppressed()
    {
        var project = CreateApp("L(\"x\")", "\n#pragma warning disable SGT0012\npublic static class Window { public static object Run() => Tr(\"Open\"); }\n#pragma warning restore SGT0012\n");

        (await AnalyzeAsync(project)).Should().BeEmpty();
    }

    [Test]
    public async Task Analyze_When_TheProjectGeneratesTheWrapper_Then_TheUnqualifiedCallIsItsOwn()
    {
        var project = CreateApp("new object[] { Tr(\"Open\"), Texts.Tr(\"Save\") }", usings: "using Sundew.GetText;");
        project.Properties["SundewGetTextGeneratedAliases"] = "Tr=L=true";

        (await AnalyzeAsync(project)).Should().BeEmpty();
    }

    [Test]
    [Arguments("global using static Library.Strings;")]
    [Arguments("using static Library.Strings;")]
    public void Compile_When_TheLibrarysClassIsImportedBesideTheGeneratedWrapper_Then_TheCallIsAmbiguous(string import)
    {
        var project = CreateApp("Tr(\"Open\")");
        project.Sources[0] = import + "\n" + project.Sources[0].Replace("using static Library.Strings;", string.Empty);
        project.Properties["SundewGetTextGeneratedAliases"] = "Tr=L=true";

        GeneratorHarness.Run(project).CompileErrors.Select(x => x.Id).Should().Equal("CS0121");
    }

    [Test]
    public async Task Analyze_When_TheLibrarysClassIsImportedInsideTheNamespace_Then_TheCallIsReportedAlthoughTheProjectHasAWrapper()
    {
        var project = CreateApp("Tr(\"Open\")");
        project.Properties["SundewGetTextGeneratedAliases"] = "Tr=L=true";

        (await AnalyzeAsync(project)).Select(x => x.Id).Should().Equal("SGT0012");
    }

    [Test]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Run_When_TwoAppsShareALibrary_Then_EachGeneratedWrapperUsesTheCatalogOfItsApp()
    {
        var id = Guid.NewGuid().ToString("N");
        var libraryProject = new TestProject("namespace Library { using Sundew.GetText; public static class Strings { public static LocalizedText Tr(string text) => L(text); public static LocalizedText Own() => Tr(\"Library text\"); } }") { AssemblyName = "Library" + id };
        libraryProject.Properties["RootNamespace"] = "Library";
        var library = Emit(libraryProject, new[] { "Library text", "Bibliotekets tekst" });
        var context = new AssemblyLoadContext(id, isCollectible: true);
        try
        {
            var libraryAssembly = context.LoadFromStream(new MemoryStream(library));
            context.Resolving += (_, name) => name.Name == libraryAssembly.GetName().Name ? libraryAssembly : null;
            foreach (var (name, translation) in new[] { ("One", "Åbn"), ("Two", "Luk op") })
            {
                var project = GeneratedAliasTest.CreateProject("Tr=L=true||TrN=LN=true", "namespace Probe { using Sundew.GetText; public static class Usage { public static object[] Run(int n) => new object[] { Tr(\"Open\"), Tr($\"Open {n}\"), TrN(\"{0} file\", \"{0} files\", n), Library.Strings.Tr(\"Open\"), Library.Strings.Own() }; } }");
                project.AssemblyName = name + id;
                project.References.Add(MetadataReference.CreateFromImage(library));
                var app = context.LoadFromStream(new MemoryStream(Emit(project, new[] { "Open", translation }, new[] { "Open {n}", translation + " {n}" }, new[] { "{0} file\0{0} files", name + " {0} fil", name + " {0} filer" })));
                using var use = new LocalizationManager(Danish).Use();

                var texts = (object[])app.GetType("Probe.Usage")!.GetMethod("Run")!.Invoke(null, new object[] { 3 })!;

                texts.Select(x => x.ToString()).Should().Equal(translation, translation + " 3", name + " 3 filer", "Open", "Bibliotekets tekst");
            }
        }
        finally
        {
            context.Unload();
        }
    }

    private static TestProject CreateApp(string call, string more = "", string usings = "using Sundew.GetText; using static Library.Strings;", TestProject? library = null)
    {
        if (library is null)
        {
            library = new TestProject(Library, "[assembly: Sundew.GetText.LocalizationDomain(\"library-texts\")] [assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"WrapperApp\")]") { AssemblyName = "Library" };
            library.Properties["RootNamespace"] = "Library";
        }

        var project = new TestProject("namespace Probe { using System.Globalization; using Library; " + usings + " public static class Usage { public static object Run(string name, long n) => " + call + "; } " + more + " }") { AssemblyName = "WrapperApp" };
        project.Properties["SundewGetTextAliases"] = Aliases;
        project.References.Add(MetadataReference.CreateFromImage(Emit(library)));
        return project;
    }

    // The assembly with a Danish catalog of the given texts, each its msgid and its translations. A plural's key is both its msgids.
    private static byte[] Emit(TestProject project, params string[][] texts)
    {
        var result = GeneratorHarness.Run(project);
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        var catalog = MoWriter.Write(
            "Content-Type: text/plain; charset=UTF-8\nPlural-Forms: nplurals=2; plural=(n != 1);\n",
            texts.Select(x => new KeyValuePair<string, string[]>(x[0], x.Skip(1).ToArray())).ToArray());
        var resource = new ResourceDescription("Sundew.GetText.Catalogs/Locales/da/" + project.AssemblyName + ".mo", () => new MemoryStream(catalog), true);
        using var stream = new MemoryStream();
        var emitResult = result.OutputCompilation.Emit(stream, manifestResources: texts.Length == 0 ? null : new[] { resource });
        emitResult.Success.Should().BeTrue(HarnessResult.Describe(emitResult.Diagnostics));
        return stream.ToArray();
    }

    private static async Task<Diagnostic[]> AnalyzeAsync(TestProject project)
    {
        var result = GeneratorHarness.Run(project);
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.GeneratorDiagnostics.Should().BeEmpty();
        return (await result.GetAnalyzerDiagnosticsAsync()).Where(x => !x.IsSuppressed).OrderBy(x => x.Location.SourceSpan.Start).ToArray();
    }
}
