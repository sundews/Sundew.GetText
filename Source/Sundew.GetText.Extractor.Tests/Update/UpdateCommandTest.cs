// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UpdateCommandTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Update;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Gettext;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// <c>sgx update</c> with a fake msgmerge (no gettext needed): the fixed options and environment, the temporary folder, writes only on a
/// change, <c>--check</c>, the exit codes and the messages.
/// </summary>
public class UpdateCommandTest
{
    private const string Pot = "msgid \"\"\nmsgstr \"\"\n\"POT-Creation-Date: 2026-12-19 10:00+0000\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\nmsgid \"Open file\"\nmsgstr \"\"\n";
    private const string Po = "msgid \"\"\nmsgstr \"\"\n\"POT-Creation-Date: 2026-12-19 10:00+0000\\n\"\n\"Language: da\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\nmsgid \"Open\"\nmsgstr \"Åbn\"\n";
    private const string Guessed = "msgid \"\"\nmsgstr \"\"\n\"POT-Creation-Date: 2026-12-19 10:00+0000\\n\"\n\"Language: da\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\n#, fuzzy\n#| msgid \"Open\"\nmsgid \"Open file\"\nmsgstr \"Åbn\"\n";
    private const string Guarded = "msgid \"\"\nmsgstr \"\"\n\"POT-Creation-Date: 2026-12-19 10:00+0000\\n\"\n\"Language: da\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\nmsgid \"Open file\"\nmsgstr \"\"\n\n#~ msgid \"Open\"\n#~ msgstr \"Åbn\"\n";

    [Test]
    public async Task Run_When_MsgmergeRuns_Then_ItGetsTheFixedOptionsTheEnvironmentAndCopiesInATemporaryFolder()
    {
        using var folder = CreateCatalogs("Kataloger med æøå/App.pot", "Kataloger med æøå/da.po");
        using var gettext = new FakeGettext(FakeGettext.MergeUnchanged());

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--gettext", gettext.Folder, "Kataloger med æøå/App.pot");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        var run = gettext.Runs.Single();
        run.Tool.Should().Be("msgmerge");
        run.Arguments.Should().Equal("--quiet", "--previous", "--force-po", "-o", "out.po", "in.po", "in.pot");
        run.Environment.Should().Contain("LC_ALL", "C");
        run.Environment.Should().ContainKey("LANGUAGE").WhoseValue.Should().BeNull();
        run.InputFiles.Should().Equal("in.po", "in.pot");
        Path.GetFileName(run.WorkingDirectory).Should().StartWith("sgx-");
        Directory.Exists(run.WorkingDirectory).Should().BeFalse();
    }

    [Test]
    public async Task Run_When_MsgmergeChangesNothing_Then_TheFileIsNotWritten()
    {
        using var folder = CreateCatalogs("Catalogs/App.pot", "Catalogs/da.po");
        var path = folder.GetPath("Catalogs/da.po");
        var written = File.GetLastWriteTimeUtc(path).AddHours(-1);
        File.SetLastWriteTimeUtc(path, written);
        using var gettext = new FakeGettext(FakeGettext.MergeUnchanged());

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--gettext", gettext.Folder, "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.Success);
        result.Output.Should().Contain("Unchanged: " + path);
        File.GetLastWriteTimeUtc(path).Should().Be(written);
    }

    [Test]
    public async Task Run_When_MsgmergeGuessesAFalseFriend_Then_TheGuardedResultIsWrittenAndSummarized()
    {
        using var folder = CreateCatalogs("Catalogs/App.pot", "Catalogs/da.po");
        using var gettext = new FakeGettext(FakeGettext.Merge(Guessed));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--gettext", gettext.Folder, "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Output.Should().Contain("Updated: " + folder.GetPath("Catalogs/da.po") + " +1 ~0 -1 guard:1 rename:0");
        File.ReadAllText(folder.GetPath("Catalogs/da.po")).Should().Be(Guarded);
    }

    [Test]
    public async Task Run_When_MsgmergeOutputIsKept_Then_ItsBytesAreWrittenAsTheyAre()
    {
        // msgmerge's own layout is kept when nothing is post-processed, even where sgx's writer would lay it out differently.
        const string Merged = "msgid \"\"\nmsgstr \"\"\n\"Language: da\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\nmsgid \"Open file\"\nmsgstr \"\"\n\"Åbn fil\"\n";
        using var folder = CreateCatalogs("Catalogs/App.pot", "Catalogs/da.po");
        using var gettext = new FakeGettext(FakeGettext.Merge(Merged));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--gettext", gettext.Folder, "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        File.ReadAllText(folder.GetPath("Catalogs/da.po")).Should().Be(Merged);
    }

    [Test]
    public async Task Run_When_CheckFindsAChange_Then_NothingIsWrittenAndTheExitCodeIs1()
    {
        using var folder = CreateCatalogs("Catalogs/App.pot", "Catalogs/da.po");
        using var gettext = new FakeGettext(FakeGettext.Merge(Guessed));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--check", "--gettext", gettext.Folder, "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.Findings);
        result.Output.Should().Contain("Would update: ");
        File.ReadAllText(folder.GetPath("Catalogs/da.po")).Should().Be(Po);
    }

    [Test]
    public async Task Run_When_MsgmergeFails_Then_TheFileIsUntouchedTheMessagesNameTheRealFilesAndTheExitCodeIs4()
    {
        using var folder = CreateCatalogs("Catalogs/App.pot", "Catalogs/da.po");
        using var gettext = new FakeGettext(run => new ProcessResult(1, string.Empty, "in.pot:3: duplicate message definition\n" + run.FileName + ": found 1 fatal error\n", false));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--gettext", gettext.Folder, "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.GettextFailed);
        result.Error.Should().Contain(folder.GetPath("Catalogs/App.pot") + "(3): error msgmerge: duplicate message definition");
        result.Error.Should().Contain("msgmerge: found 1 fatal error");
        File.ReadAllText(folder.GetPath("Catalogs/da.po")).Should().Be(Po);
    }

    [Test]
    public async Task Run_When_MsgmergeTimesOut_Then_TheExitCodeIs4()
    {
        using var folder = CreateCatalogs("Catalogs/App.pot", "Catalogs/da.po");
        using var gettext = new FakeGettext(_ => new ProcessResult(-1, string.Empty, string.Empty, true));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--gettext", gettext.Folder, "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.GettextFailed);
        result.Error.Should().Contain("msgmerge did not finish within 120 s");
    }

    [Test]
    public async Task Run_When_GettextIsNotFound_Then_TheExitCodeIs3WithTheHelpText()
    {
        using var folder = CreateCatalogs("Catalogs/App.pot", "Catalogs/da.po");
        using var gettext = new FakeGettext(FakeGettext.MergeUnchanged());

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.GettextNotFound);
        result.Error.Should().Contain("sgx update needs GNU gettext (msgmerge and msgfmt), which was not found.");
        gettext.Runs.Should().BeEmpty();
    }

    [Test]
    public async Task Run_When_APoHasNoTemplate_Then_TheExitCodeIs2()
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><ProjectReference Include=\"..\\Sundew.GetText\\Sundew.GetText.csproj\" /></ItemGroup></Project>");
        folder.Write("App/Catalogs/da.po", Po);
        using var gettext = new FakeGettext(FakeGettext.MergeUnchanged());

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--gettext", gettext.Folder, "App/App.csproj");

        result.ExitCode.Should().Be(ExitCodes.Usage);
        result.Error.Should().Contain("no template for " + folder.GetPath("App/Catalogs/da.po")).And.Contain("run sgx extract");
        gettext.Runs.Should().BeEmpty();
    }

    [Test]
    public async Task Run_When_APoIsBroken_Then_NoToolRunsAndTheExitCodeIs2()
    {
        using var folder = CreateCatalogs("Catalogs/App.pot", "Catalogs/da.po");
        folder.Write("Catalogs/de.po", "msgid \"Open\nmsgstr \"\"\n");
        using var gettext = new FakeGettext(FakeGettext.MergeUnchanged());

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--gettext", gettext.Folder, "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.Usage);
        result.Error.Should().Contain(folder.GetPath("Catalogs/de.po") + "(1): the string has no closing quote");
        gettext.Runs.Should().BeEmpty();
    }

    [Test]
    public async Task Run_When_AProjectIsGiven_Then_EveryPoOfItsDomainIsUpdated()
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><ProjectReference Include=\"..\\Sundew.GetText\\Sundew.GetText.csproj\" /></ItemGroup></Project>");
        folder.Write("App/Domain.cs", "[assembly: Sundew.GetText.LocalizationDomain(\"Shop\")]");
        folder.Write("App/Locales/Shop.pot", Pot);
        folder.Write("App/Locales/da.po", Po);
        folder.Write("App/Locales/de/LC_MESSAGES/Shop.po", Po);
        folder.Write("App/Locales/da.delta.po", Po);
        using var gettext = new FakeGettext(FakeGettext.MergeUnchanged());

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--gettext", gettext.Folder, "App/App.csproj");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        gettext.Runs.Should().HaveCount(2);
        result.Output.Should().Contain("Unchanged: " + folder.GetPath("App/Locales/da.po")).And.Contain("Unchanged: " + folder.GetPath("App/Locales/de/LC_MESSAGES/Shop.po"));
    }

    [Test]
    public async Task Run_When_PotAndPoAreGiven_Then_OnlyThoseAreMerged()
    {
        using var folder = CreateCatalogs("Catalogs/App.pot", "Catalogs/da.po");
        folder.Write("Catalogs/de.po", Po);
        using var gettext = new FakeGettext(FakeGettext.MergeUnchanged());

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--gettext", gettext.Folder, "--pot", "Catalogs/App.pot", "--po", "Catalogs/de.po");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        gettext.Runs.Single().ReadInput("in.po").Should().Be(Po);
        result.Output.Should().Contain(folder.GetPath("Catalogs/de.po")).And.NotContain(folder.GetPath("Catalogs/da.po"));
    }

    [Test]
    public async Task Run_When_ThePoHasCrLfLineEnds_Then_AnUnchangedMergeLeavesItAndAChangedOneKeepsThem()
    {
        // A checkout with core.autocrlf=true has CR LF; msgmerge writes LF.
        using var folder = CreateCatalogs("Catalogs/App.pot", "Catalogs/da.po");
        var path = folder.GetPath("Catalogs/da.po");
        File.WriteAllText(path, Po.Replace("\n", "\r\n", StringComparison.Ordinal));
        var before = File.ReadAllBytes(path);
        using var gettext = new FakeGettext(FakeGettext.Merge(Po));

        var check = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--check", "--gettext", gettext.Folder, "Catalogs/App.pot");
        var unchanged = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--gettext", gettext.Folder, "Catalogs/App.pot");
        gettext.Handler = FakeGettext.Merge(Guessed);
        var changed = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--gettext", gettext.Folder, "Catalogs/App.pot");

        check.ExitCode.Should().Be(ExitCodes.Success, check.All);
        unchanged.Output.Should().Contain("Unchanged: " + path);
        changed.ExitCode.Should().Be(ExitCodes.Success, changed.All);
        File.ReadAllText(path).Should().Contain("\r\n").And.NotContain("\r\r");
        File.ReadAllText(path).Replace("\r\n", "\n", StringComparison.Ordinal).Should().NotBe(System.Text.Encoding.UTF8.GetString(before).Replace("\r\n", "\n", StringComparison.Ordinal));
    }

    [Test]
    public async Task Run_When_TimeoutIsGiven_Then_ItIsUsedAndAWrongOneIsAUsageError()
    {
        using var folder = CreateCatalogs("Catalogs/App.pot", "Catalogs/da.po");
        using var gettext = new FakeGettext(_ => new ProcessResult(-1, string.Empty, string.Empty, true));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--gettext", gettext.Folder, "--timeout", "600", "Catalogs/App.pot");
        var wrong = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--gettext", gettext.Folder, "--timeout", "0", "Catalogs/App.pot");

        result.Error.Should().Contain("msgmerge did not finish within 600 s");
        wrong.ExitCode.Should().Be(ExitCodes.Usage, wrong.All);
        wrong.Error.Should().Contain("--timeout '0' is not a positive number of seconds");
    }

    [Test]
    public async Task Run_When_AListOptionIsRepeated_Then_EveryValueCounts()
    {
        using var folder = CreateCatalogs("Catalogs/App.pot", "Catalogs/da.po");
        folder.Write("Catalogs/de.po", Po.Replace("Language: da", "Language: de", StringComparison.Ordinal));
        using var gettext = new FakeGettext(FakeGettext.MergeUnchanged());

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--gettext", gettext.Folder, "--pot", "Catalogs/App.pot", "--po", "Catalogs/da.po", "--check", "--po", "Catalogs/de.po");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        gettext.Runs.Should().HaveCount(2);
    }

    [Test]
    public async Task Run_When_NoFuzzyMatchingIsGiven_Then_MsgmergeIsToldNotToGuess()
    {
        using var folder = CreateCatalogs("Catalogs/App.pot", "Catalogs/da.po");
        using var gettext = new FakeGettext(FakeGettext.MergeUnchanged());

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--no-fuzzy-matching", "--gettext", gettext.Folder, "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        gettext.Runs.Single().Arguments.Should().Equal("--quiet", "--previous", "--force-po", "--no-fuzzy-matching", "-o", "out.po", "in.po", "in.pot");
    }

    [Test]
    public async Task Run_When_RemoveObsoleteIsGiven_Then_TheEntriesTheGuardPutBackAreRemovedToo()
    {
        using var folder = CreateCatalogs("Catalogs/App.pot", "Catalogs/da.po");
        using var gettext = new FakeGettext(FakeGettext.Merge(Guessed));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--remove-obsolete", "--gettext", gettext.Folder, "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Output.Should().Contain("Updated: " + folder.GetPath("Catalogs/da.po") + " +1 ~0 -1 guard:1 rename:0 removed-obsolete:1");
        File.ReadAllText(folder.GetPath("Catalogs/da.po")).Should().Be(Guarded[..Guarded.IndexOf("\n#~", StringComparison.Ordinal)]);
    }

    [Test]
    public async Task Run_When_RemoveObsoleteIsCheckedWithAnObsoleteEntry_Then_TheExitCodeIs1AndNothingIsWritten()
    {
        using var folder = CreateCatalogs("Catalogs/App.pot", "Catalogs/da.po");
        folder.Write("Catalogs/da.po", Guarded);
        using var gettext = new FakeGettext(FakeGettext.MergeUnchanged());

        var kept = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--check", "--gettext", gettext.Folder, "Catalogs/App.pot");
        var removed = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--check", "--remove-obsolete", "--gettext", gettext.Folder, "Catalogs/App.pot");

        kept.ExitCode.Should().Be(ExitCodes.Success, kept.All);
        removed.ExitCode.Should().Be(ExitCodes.Findings, removed.All);
        removed.Output.Should().Contain("Would update: " + folder.GetPath("Catalogs/da.po") + " +0 ~0 -0 guard:0 rename:0 removed-obsolete:1");
        File.ReadAllText(folder.GetPath("Catalogs/da.po")).Should().Be(Guarded);
    }

    [Test]
    public async Task Run_When_RemoveObsoleteFindsNone_Then_TheFileIsUnchanged()
    {
        using var folder = CreateCatalogs("Catalogs/App.pot", "Catalogs/da.po");
        using var gettext = new FakeGettext(FakeGettext.MergeUnchanged());

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "update", "--remove-obsolete", "--gettext", gettext.Folder, "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Output.Should().Contain("Unchanged: " + folder.GetPath("Catalogs/da.po"));
    }

    private static TempFolder CreateCatalogs(string pot, string po)
    {
        var folder = new TempFolder();
        folder.Write(pot, Pot);
        folder.Write(po, Po);
        return folder;
    }
}
