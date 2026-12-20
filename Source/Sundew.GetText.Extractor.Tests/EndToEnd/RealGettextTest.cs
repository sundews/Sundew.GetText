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

    internal static MoFile ReadMo(string path)
    {
        using var stream = File.OpenRead(path);
        return new MoFileParser().Parse(stream);
    }

    internal static async Task<byte[]> MergeDirectly(TempFolder folder, string po, string pot)
    {
        var tools = RequiresGettextAttribute.Locate() ?? throw new InvalidOperationException("GNU gettext was not found.");
        var result = await new GettextRunner(tools, new ProcessRunner()).MergeAsync(folder.GetPath(po), folder.GetPath(pot));
        result.ExitCode.Should().Be(0);
        return result.Output!;
    }
}
