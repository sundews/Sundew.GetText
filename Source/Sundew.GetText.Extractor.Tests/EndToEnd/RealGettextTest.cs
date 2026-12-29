// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RealGettextTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.EndToEnd;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Gettext;
using Sundew.GetText.Extractor.Po;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using Sundew.GetText.Loaders;
using TUnit.Core;

/// <summary>
/// <c>sgx update</c>, <c>compile</c> and <c>stats --check</c> with GNU gettext's real msgmerge and msgfmt; skipped when they are not found
/// (unless <c>SGX_TESTS_REQUIRE_GETTEXT=1</c>).
/// </summary>
public class RealGettextTest
{
    private const string Header = "msgid \"\"\nmsgstr \"\"\n\"Project-Id-Version: App\\n\"\n\"PO-Revision-Date: 2026-12-19 10:00+0000\\n\"\n\"Last-Translator: T\\n\"\n\"Language-Team: T\\n\"\n\"Language: da\\n\"\n\"MIME-Version: 1.0\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\"Content-Transfer-Encoding: 8bit\\n\"\n\"Plural-Forms: nplurals=2; plural=(n != 1);\\n\"\n\n";

    [Test]
    [RequiresGettext]
    public async Task Update_When_MsgmergeGuessesAFalseFriend_Then_TheGuardRemovesItAndTheResultIsAFixedPoint()
    {
        using var folder = new TempFolder();
        File.Copy(TestPaths.Get("Golden/w3/t.pot"), folder.GetPath("t.pot"));
        File.Copy(TestPaths.Get("Golden/w3/da.po"), folder.GetPath("da.po"));

        var first = await SgxRun.WithRealToolsAsync(folder.Path, "update", "t.pot");
        var afterFirst = File.ReadAllBytes(folder.GetPath("da.po"));
        var second = await SgxRun.WithRealToolsAsync(folder.Path, "update", "t.pot");

        first.ExitCode.Should().Be(ExitCodes.Success, first.All);
        first.Output.Should().Contain("guard:1");
        var po = PoReader.ReadFile(folder.GetPath("da.po"));
        var open = po.Find(new PoKey(null, "Open file"))!;
        open.IsFuzzy.Should().BeFalse();
        open.Translations.Single().Should().BeEmpty();
        open.PreviousId.Should().BeNull();
        po.Entries.Should().Contain(x => x.IsObsolete && x.Id == "Open" && x.Translations[0] == "X1");
        po.Find(new PoKey(null, "Files"))!.Should().Match<PoEntry>(x => x.IsFuzzy && x.Translations[0] == "X4");
        po.Find(new PoKey(null, "{done} of {total} files copied in {elapsed}"))!.Should().Match<PoEntry>(x => x.IsFuzzy && x.Translations[0] == "X11");
        second.ExitCode.Should().Be(ExitCodes.Success, second.All);
        second.Output.Should().Contain("Unchanged: " + folder.GetPath("da.po"));
        File.ReadAllBytes(folder.GetPath("da.po")).Should().Equal(afterFirst);
        (await MergeDirectly(folder, "da.po", "t.pot")).Should().Equal(afterFirst);
    }

    [Test]
    [RequiresGettext]
    public async Task Update_When_OnlyAPlaceholderIsRenamed_Then_TheTranslationIsCarriedOverFuzzyAndTheResultIsAFixedPoint()
    {
        using var folder = new TempFolder();
        folder.Write("App.pot", "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=UTF-8\\n\"\n\n#, python-brace-format\nmsgid \"{file} was removed from the list\"\nmsgstr \"\"\n");
        folder.Write("da.po", Header + "#, python-brace-format\nmsgid \"{user} was removed from the list\"\nmsgstr \"{user} blev fjernet fra listen\"\n");

        var first = await SgxRun.WithRealToolsAsync(folder.Path, "update", "App.pot");
        var afterFirst = File.ReadAllBytes(folder.GetPath("da.po"));
        var second = await SgxRun.WithRealToolsAsync(folder.Path, "update", "App.pot");

        first.ExitCode.Should().Be(ExitCodes.Success, first.All);
        first.Output.Should().Contain("rename:1");
        var entry = PoReader.ReadFile(folder.GetPath("da.po")).Entries.Single(x => !x.IsObsolete);
        entry.Translations.Single().Should().Be("{file} blev fjernet fra listen");
        entry.IsFuzzy.Should().BeTrue();
        entry.PreviousId.Should().Be("{user} was removed from the list");
        second.Output.Should().Contain("Unchanged: ");
        (await MergeDirectly(folder, "da.po", "App.pot")).Should().Equal(afterFirst);
    }

    [Test]
    [RequiresGettext]
    public async Task Update_When_GuessesAreOffAndObsoleteEntriesAreRemoved_Then_TheNewTextIsUntranslatedAndTheOldOneGone()
    {
        const string Old = "msgid \"Enable logging\"\nmsgstr \"Slå logning til\"\n";
        const string Obsolete = "\n#~ msgid \"Close\"\n#~ msgstr \"Luk\"\n";
        using var folder = new TempFolder();
        folder.Write("App.pot", "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=UTF-8\\n\"\n\nmsgid \"Disable logging\"\nmsgstr \"\"\n");
        foreach (var name in new[] { "guessed.po", "unguessed.po", "removed.po" })
        {
            folder.Write(name, Header + Old + Obsolete);
        }

        var guessed = await SgxRun.WithRealToolsAsync(folder.Path, "update", "--pot", "App.pot", "--po", "guessed.po");
        var unguessed = await SgxRun.WithRealToolsAsync(folder.Path, "update", "--no-fuzzy-matching", "--pot", "App.pot", "--po", "unguessed.po");
        var removed = await SgxRun.WithRealToolsAsync(folder.Path, "update", "--no-fuzzy-matching", "--remove-obsolete", "--pot", "App.pot", "--po", "removed.po");
        var again = await SgxRun.WithRealToolsAsync(folder.Path, "update", "--pot", "App.pot", "--po", "removed.po");

        guessed.ExitCode.Should().Be(ExitCodes.Success, guessed.All);
        PoReader.ReadFile(folder.GetPath("guessed.po")).Find(new PoKey(null, "Disable logging"))!.Should().Match<PoEntry>(x => x.IsFuzzy && x.Translations[0] == "Slå logning til");
        unguessed.ExitCode.Should().Be(ExitCodes.Success, unguessed.All);
        var kept = PoReader.ReadFile(folder.GetPath("unguessed.po"));
        kept.Find(new PoKey(null, "Disable logging"))!.Should().Match<PoEntry>(x => !x.IsFuzzy && x.PreviousId == null && x.Translations[0].Length == 0);
        kept.Entries.Where(x => x.IsObsolete).Select(x => x.Id).Should().BeEquivalentTo("Enable logging", "Close");
        removed.ExitCode.Should().Be(ExitCodes.Success, removed.All);
        removed.Output.Should().Contain("removed-obsolete:2");
        PoReader.ReadFile(folder.GetPath("removed.po")).Entries.Select(x => x.Id).Should().Equal("Disable logging");
        again.Output.Should().Contain("Unchanged: " + folder.GetPath("removed.po"));
    }

    [Test]
    [RequiresGettext]
    public async Task Update_When_NoTextIsLeft_Then_TheFileKeepsItsHeaderAndTheNextUpdateChangesNothing()
    {
        using var folder = new TempFolder();
        folder.Write("App.pot", "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=UTF-8\\n\"\n");
        folder.Write("da.po", Header + "msgid \"Close\"\nmsgstr \"Luk\"\n");

        var removed = await SgxRun.WithRealToolsAsync(folder.Path, "update", "--remove-obsolete", "App.pot");
        var checkedAgain = await SgxRun.WithRealToolsAsync(folder.Path, "update", "--check", "App.pot");

        removed.ExitCode.Should().Be(ExitCodes.Success, removed.All);
        removed.Output.Should().Contain("removed-obsolete:1");
        PoReader.ReadFile(folder.GetPath("da.po")).Entries.Should().BeEmpty();
        checkedAgain.ExitCode.Should().Be(ExitCodes.Success, checkedAgain.All);
        checkedAgain.Output.Should().Contain("Unchanged: " + folder.GetPath("da.po"));
    }

    [Test]
    [RequiresGettext]
    public async Task Update_When_TheGuardRemovesAGuessFromAnObsoleteEntry_Then_ThatEntryIsKept()
    {
        using var folder = new TempFolder();
        folder.Write("App.pot", "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=UTF-8\\n\"\n\nmsgid \"Close a tab\"\nmsgstr \"\"\n");
        folder.Write("da.po", Header + "#~ msgid \"Close\"\n#~ msgstr \"Luk\"\n");

        var first = await SgxRun.WithRealToolsAsync(folder.Path, "update", "App.pot");
        var second = await SgxRun.WithRealToolsAsync(folder.Path, "update", "App.pot");

        first.ExitCode.Should().Be(ExitCodes.Success, first.All);
        first.Output.Should().Contain("guard:1");
        var po = PoReader.ReadFile(folder.GetPath("da.po"));
        po.Find(new PoKey(null, "Close a tab"))!.Translations.Single().Should().BeEmpty();
        po.Entries.Should().Contain(x => x.IsObsolete && x.Id == "Close" && x.Translations[0] == "Luk");
        second.Output.Should().Contain("Unchanged: " + folder.GetPath("da.po"));
    }

    [Test]
    [RequiresGettext]
    public async Task Compile_When_ThePoPassesTheCheck_Then_TheMoHoldsTheTranslatedEntriesAndNotTheFuzzyOnes()
    {
        using var folder = new TempFolder();
        folder.Write("da.po", Header + "msgid \"Open\"\nmsgstr \"Åbn\"\n\n#, fuzzy\nmsgid \"Close\"\nmsgstr \"Luk\"\n\nmsgid \"Save\"\nmsgstr \"\"\n\n#, python-brace-format\nmsgid \"{n} file\"\nmsgid_plural \"{n} files\"\nmsgstr[0] \"{n} fil\"\nmsgstr[1] \"{n} filer\"\n");

        var result = await SgxRun.WithRealToolsAsync(folder.Path, "compile", "da.po");
        var again = await SgxRun.WithRealToolsAsync(folder.Path, "compile", "da.po");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Output.Should().Contain("Compiled: " + folder.GetPath("da.mo") + " (2 translated messages, 1 fuzzy translation, 1 untranslated message.)");
        var mo = ReadMo(folder.GetPath("da.mo"));
        mo.Translations.Should().ContainKey("Open").WhoseValue.Should().Equal("Åbn");
        mo.Translations.Should().ContainKey("{n} file").WhoseValue.Should().Equal("{n} fil", "{n} filer");
        mo.Translations.Should().NotContainKey("Close").And.NotContainKey("Save");
        again.Output.Should().Contain("Unchanged: " + folder.GetPath("da.mo"));
    }

    [Test]
    [RequiresGettext]
    public async Task Compile_When_ACheckFails_Then_TheOldMoIsKeptAndStatsCheckFailsToo()
    {
        using var folder = new TempFolder();
        folder.Write("da.po", Header + "#, python-brace-format\nmsgid \"Hello {name}\"\nmsgstr \"Hej {navn}\"\n");
        File.WriteAllBytes(folder.GetPath("da.mo"), new byte[] { 1, 2, 3 });

        var compile = await SgxRun.WithRealToolsAsync(folder.Path, "compile", "da.po");
        var stats = await SgxRun.WithRealToolsAsync(folder.Path, "stats", "--check", "da.po");

        compile.ExitCode.Should().Be(ExitCodes.Findings, compile.All);
        compile.Error.Should().Contain(folder.GetPath("da.po") + "(").And.Contain("error msgfmt:").And.Contain("'name'");
        File.ReadAllBytes(folder.GetPath("da.mo")).Should().Equal(1, 2, 3);
        stats.ExitCode.Should().Be(ExitCodes.Findings, stats.All);
        stats.Output.Should().Contain("msgfmt -c FAILED");
    }

    [Test]
    [RequiresGettext]
    public async Task Compile_When_ATranslationHasItsOwnFormats_Then_TheMoHoldsThemAndStatsCheckPasses()
    {
        using var folder = new TempFolder();
        folder.Write("da.po", Header + "#, python-brace-format\nmsgid \"{n} file, {size} MB\"\nmsgid_plural \"{n} files, {size} MB\"\nmsgstr[0] \"{n} fil, {size,8:N1} MB\"\nmsgstr[1] \"{n:N0} filer, {size:#,##0.0} MB\"\n");

        var compile = await SgxRun.WithRealToolsAsync(folder.Path, "compile", "da.po");
        var stats = await SgxRun.WithRealToolsAsync(folder.Path, "stats", "--check", "da.po");

        compile.ExitCode.Should().Be(ExitCodes.Success, compile.All);
        compile.Error.Should().BeEmpty();
        ReadMo(folder.GetPath("da.mo")).Translations["{n} file, {size} MB"].Should().Equal("{n} fil, {size,8:N1} MB", "{n:N0} filer, {size:#,##0.0} MB");
        stats.ExitCode.Should().Be(ExitCodes.Success, stats.All);
    }

    [Test]
    [RequiresGettext]
    public async Task Update_When_TheNoteOfAFormatChanges_Then_OnlyThatLineChangesAndNothingIsFuzzy()
    {
        using var folder = new TempFolder();
        folder.Write("App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><ProjectReference Include=\"..\\Sundew.GetText\\Sundew.GetText.csproj\" /></ItemGroup></Project>");
        WriteUsage(folder, "N2");
        var extract = await SgxRun.WithRealToolsAsync(folder.Path, "extract", "--creation-date", "2026-12-19 00:00+0000", ".");
        var pot = PoReader.ReadFile(folder.GetPath("Catalogs/App.pot"));
        folder.Write("Catalogs/da.po", Header + "#, python-brace-format\nmsgid \"{price} each\"\nmsgstr \"{price:N0} stk\"\n");
        await SgxRun.WithRealToolsAsync(folder.Path, "update", ".");
        var before = File.ReadAllLines(folder.GetPath("Catalogs/da.po"));

        WriteUsage(folder, "C");
        await SgxRun.WithRealToolsAsync(folder.Path, "extract", "--creation-date", "2026-12-19 00:00+0000", ".");
        var again = await SgxRun.WithRealToolsAsync(folder.Path, "extract", "--creation-date", "2026-12-20 00:00+0000", ".");
        var update = await SgxRun.WithRealToolsAsync(folder.Path, "update", ".");
        var export = await SgxRun.WithRealToolsAsync(folder.Path, "export", ".");

        extract.ExitCode.Should().Be(ExitCodes.Success, extract.All);
        pot.Entries.Single().ExtractedComments.Should().Equal("Format: {price:N2}");
        again.Output.Should().Contain("Unchanged: ");
        update.ExitCode.Should().Be(ExitCodes.Success, update.All);
        before.Should().ContainSingle(x => x == "#. Format: {price:N2}");
        File.ReadAllLines(folder.GetPath("Catalogs/da.po")).Should().Equal(before.Select(x => x == "#. Format: {price:N2}" ? "#. Format: {price:C}" : x));
        export.Output.Should().Contain("nothing to translate");
    }

    [Test]
    [RequiresGettext]
    public async Task Update_When_ThePathHasSpacesAndNonAsciiCharacters_Then_TheToolsStillRun()
    {
        using var folder = new TempFolder();
        folder.Write("Kataloger med æøå/App.pot", "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=UTF-8\\n\"\n\nmsgid \"Open\"\nmsgstr \"\"\n\nmsgid \"Close\"\nmsgstr \"\"\n");
        folder.Write("Kataloger med æøå/da.po", Header + "msgid \"Open\"\nmsgstr \"Åbn\"\n");

        var update = await SgxRun.WithRealToolsAsync(folder.Path, "update", "Kataloger med æøå/App.pot");
        var compile = await SgxRun.WithRealToolsAsync(folder.Path, "compile", "Kataloger med æøå/da.po");

        update.ExitCode.Should().Be(ExitCodes.Success, update.All);
        PoReader.ReadFile(folder.GetPath("Kataloger med æøå/da.po")).Find(new PoKey(null, "Close")).Should().NotBeNull();
        compile.ExitCode.Should().Be(ExitCodes.Success, compile.All);
        File.Exists(folder.GetPath("Kataloger med æøå/da.mo")).Should().BeTrue();
    }

    private static void WriteUsage(TempFolder folder, string format)
    {
        folder.Write("Code.cs", "using Sundew.GetText;\n\npublic static class Code\n{\n    public static object Run(decimal price) => Texts.L($\"{price,10:" + format + "} each\");\n}\n");
    }

    internal static Catalog ReadMo(string path)
    {
        return new Catalog(new MoLoader(path));
    }

    internal static async Task<byte[]> MergeDirectly(TempFolder folder, string po, string pot)
    {
        var tools = RequiresGettextAttribute.Locate() ?? throw new InvalidOperationException("GNU gettext was not found.");
        var result = await new GettextRunner(tools, new ProcessRunner()).MergeAsync(folder.GetPath(po), folder.GetPath(pot), true);
        result.ExitCode.Should().Be(0);
        return result.Output!;
    }
}
