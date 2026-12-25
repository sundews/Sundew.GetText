// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SundewGetTextMsgfmtTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.BuildTask.Tests;

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.Build.Framework;
using Sundew.GetText.BuildTask.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// SundewGetTextMsgfmt with the real msgfmt -c from Gettext.Tools, and with fake ones (.cmd scripts) for what msgfmt does not do on its own.
/// </summary>
[NotInParallel("ConsoleInputEncoding")]
public class SundewGetTextMsgfmtTest
{
    private const string Open = "msgid \"Open\"\nmsgstr \"Åbn\"\n";

    [Test]
    public void Execute_When_ThePoIsValid_Then_TheMoIsWrittenAndMsgfmtsWarningsAreLowImportanceMessages()
    {
        using var folder = new TestFolder();
        var po = folder.WritePo(@"Locales\da\App.po", Open);
        var (task, engine) = Create(TestFolder.Msgfmt, po, folder.GetPath("App.mo"));

        var result = task.Execute();

        result.Should().BeTrue();
        engine.Errors.Should().BeEmpty();
        engine.Warnings.Should().BeEmpty();
        File.ReadAllBytes(task.MoFile).Take(4).Should().Equal(0xde, 0x12, 0x04, 0x95);
        engine.Messages.Should().OnlyContain(x => x.Importance == MessageImportance.Low);
        engine.Messages.Select(x => x.Message).Should().Contain(po + "(2): msgfmt -c warning: header field 'Project-Id-Version' missing in header");
    }

    [Test]
    public void Execute_When_TheConsoleInputEncodingIsUtf8WithAPreamble_Then_MsgfmtGetsThePoWithoutItAndTheEncodingIsRestored()
    {
        // What .NET Framework reads from a UTF-8 console (chcp 65001), and writes to a redirected stdin first. Setting it in another console
        // would change the console's code page, so the test is skipped there (GetInputEncodingWithoutPreamble's tests still run).
        Skip.Unless(Console.InputEncoding.CodePage == 65001, "The console is not UTF-8 (chcp 65001).");
        using var folder = new TestFolder();
        var po = folder.WritePo("App.po", Open);
        var (task, engine) = Create(TestFolder.Msgfmt, po, folder.GetPath("App.mo"));
        var original = Console.InputEncoding;
        bool result;
        Encoding after;
        try
        {
            Console.InputEncoding = new UTF8Encoding(true);
            result = task.Execute();
            after = Console.InputEncoding;
        }
        finally
        {
            Console.InputEncoding = original;
        }

        result.Should().BeTrue();
        engine.Errors.Should().BeEmpty();
        File.ReadAllBytes(task.MoFile).Take(4).Should().Equal(0xde, 0x12, 0x04, 0x95);
        after.CodePage.Should().Be(65001);
        after.GetPreamble().Should().Equal(0xEF, 0xBB, 0xBF);
    }

    [Test]
    public void GetInputEncodingWithoutPreamble_When_TheEncodingIsUtf8WithAPreamble_Then_ItIsUtf8WithoutOne()
    {
        var result = SundewGetTextMsgfmt.GetInputEncodingWithoutPreamble(new UTF8Encoding(true));

        result.Should().NotBeNull();
        result!.CodePage.Should().Be(65001);
        result.GetPreamble().Should().BeEmpty();
    }

    [Test]
    public void GetInputEncodingWithoutPreamble_When_TheEncodingIsUtf8WithoutAPreamble_Then_ItIsKept()
    {
        var result = SundewGetTextMsgfmt.GetInputEncodingWithoutPreamble(new UTF8Encoding(false));

        result.Should().BeNull();
    }

    [Test]
    public void GetInputEncodingWithoutPreamble_When_TheEncodingIsNotUtf8_Then_ItIsKept()
    {
        var result = SundewGetTextMsgfmt.GetInputEncodingWithoutPreamble(Encoding.Unicode);

        result.Should().BeNull();
    }

    [Test]
    public void Execute_When_ThePoStartsWithAByteOrderMark_Then_SGT2004AtLine1SaysSo()
    {
        using var folder = new TestFolder();
        var po = folder.GetPath("App.po");
        File.WriteAllText(po, TestFolder.PoHeader + Open, new UTF8Encoding(true));
        var (task, engine) = Create(TestFolder.Msgfmt, po, folder.GetPath("App.mo"));

        var result = task.Execute();

        result.Should().BeFalse();
        var error = engine.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be("SGT2004");
        error.File.Should().Be(po);
        error.LineNumber.Should().Be(1);
        error.Message.Should().Be("msgfmt -c: syntax error (the file starts with a UTF-8 byte order mark, which msgfmt rejects; save it as UTF-8 without one)");
        File.Exists(task.MoFile).Should().BeFalse();
    }

    [Test]
    public void Execute_When_ThePoIsInAFolderOutsideTheAnsiCodePage_Then_ItIsCompiled()
    {
        using var folder = new TestFolder();
        var po = folder.WritePo(@"Översættelser 翻訳\da\App.po", Open);
        var mo = folder.GetPath(@"Översættelser 翻訳\da\App.mo");
        var (task, engine) = Create(TestFolder.Msgfmt, po, mo);

        var result = task.Execute();

        result.Should().BeTrue();
        engine.Errors.Should().BeEmpty();
        File.Exists(mo).Should().BeTrue();
    }

    [Test]
    public void Execute_When_MsgfmtRejectsAnEntry_Then_SGT2004IsReportedAtItsLineAndNoMoIsWritten()
    {
        using var folder = new TestFolder();
        var po = folder.WritePo("App.po", Open + "\n#, c-format\nmsgid \"%d file\"\nmsgstr \"%s fil\"\n");
        var (task, engine) = Create(TestFolder.Msgfmt, po, folder.GetPath("App.mo"));

        var result = task.Execute();

        result.Should().BeFalse();
        var error = engine.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be("SGT2004");
        error.File.Should().Be(po);
        error.LineNumber.Should().Be(12);
        error.Message.Should().Be("msgfmt -c: format specifications in 'msgid' and 'msgstr' for argument 1 are not the same");
        File.Exists(task.MoFile).Should().BeFalse();
    }

    [Test]
    public void Execute_When_ATranslationHasItsOwnFormats_Then_TheMoHasThem()
    {
        using var folder = new TestFolder();
        var po = folder.WritePo("App.po", Priced("{price,12:#,##0.0%} for {navn}").Replace("{price} each", "{price} for {navn}") + "\n" + Open);
        var (task, engine) = Create(TestFolder.Msgfmt, po, folder.GetPath("App.mo"));

        var result = task.Execute();

        result.Should().BeTrue();
        engine.Errors.Should().BeEmpty();
        engine.Warnings.Should().BeEmpty();
        Encoding.UTF8.GetString(File.ReadAllBytes(task.MoFile)).Should().Contain("{price,12:#,##0.0%} for {navn}").And.Contain("Åbn");
    }

    [Test]
    public void Execute_When_ATranslationWithFormatsHasAWrongName_Then_SGT2004IsReportedAtItsLineAndNoMoIsWritten()
    {
        using var folder = new TestFolder();
        var po = folder.WritePo("App.po", Priced("\"\n\"{price:N\"\n\"0} kr") + "\n" + Priced("{pris:N0}").Replace("each", "piece"));
        var (task, engine) = Create(TestFolder.Msgfmt, po, folder.GetPath("App.mo"));

        var result = task.Execute();

        result.Should().BeFalse();
        var error = engine.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be("SGT2004");
        error.LineNumber.Should().Be(15);
        error.Message.Should().Contain("'price'");
        File.Exists(task.MoFile).Should().BeFalse();
    }

    [Test]
    [Arguments("{price:.2f}", "the format '.2f' of {price} looks like Python's")]
    [Arguments("{price,x}", "the width 'x' of {price} is not a number")]
    public void Execute_When_AFormatCannotBeRight_Then_SGT2010IsAWarningAtItsLineAndTheMoIsWritten(string placeholder, string message)
    {
        using var folder = new TestFolder();
        var po = folder.WritePo("App.po", Open + "\n" + Priced(placeholder));
        var (task, engine) = Create(TestFolder.Msgfmt, po, folder.GetPath("App.mo"));

        var result = task.Execute();

        result.Should().BeTrue();
        engine.Errors.Should().BeEmpty();
        var warning = engine.Warnings.Should().ContainSingle().Subject;
        warning.Code.Should().Be("SGT2010");
        warning.File.Should().Be(po);
        warning.LineNumber.Should().Be(12);
        warning.Message.Should().StartWith(message);
        File.Exists(task.MoFile).Should().BeTrue();
    }

    [Test]
    public void Execute_When_TheBuildTreatsSGT2010AsAnError_Then_NoMoIsWrittenSoTheNextBuildReportsItAgain()
    {
        using var folder = new TestFolder();
        var po = folder.WritePo("App.po", Priced("{price:.2f}"));
        var (task, engine) = Create(TestFolder.Msgfmt, po, folder.Write("App.mo", "old"));
        engine.WarningsAsErrors.Add("SGT2010");

        var result = task.Execute();

        result.Should().BeFalse();
        engine.Warnings.Should().BeEmpty();
        var error = engine.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be("SGT2010");
        error.LineNumber.Should().Be(9);
        File.Exists(task.MoFile).Should().BeFalse();
    }

    [Test]
    [Arguments("{price}", "[-c -o - -]")]
    [Arguments("{price:N0}", "[-c -o - -][-o - -]")]
    public void Execute_When_APoIsCompiled_Then_MsgfmtRunsTwiceOnlyForAPoWithFormats(string placeholder, string expected)
    {
        using var folder = new TestFolder();
        var po = folder.WritePo("App.po", Priced(placeholder));
        var log = folder.GetPath("runs.txt");
        var msgfmt = folder.Write("msgfmt.cmd", "@more > nul\r\n@<nul set /p=[%*]>> \"" + log + "\"\r\n@exit /b 0\r\n");
        var (task, engine) = Create(msgfmt, po, folder.GetPath("App.mo"));

        var result = task.Execute();

        result.Should().BeTrue(string.Join("; ", engine.Errors.Select(x => x.Message)));
        File.ReadAllText(log).Should().Be(expected);
    }

    [Test]
    public void Execute_When_MsgfmtWritesAnErrorOverTwoLines_Then_ItIsOneSGT2004AtTheEntry()
    {
        using var folder = new TestFolder();
        var po = folder.Write("App.po", TestFolder.PoHeader.Replace("nplurals=2; plural=(n != 1)", "nplurals=3; plural=(n == 1 ? 0 : n == 2 ? 1 : 2)") + "msgid \"{0} file\"\nmsgid_plural \"{0} files\"\nmsgstr[0] \"{0} fil\"\nmsgstr[1] \"{0} filer\"\n");
        var (task, engine) = Create(TestFolder.Msgfmt, po, folder.GetPath("App.mo"));

        var result = task.Execute();

        result.Should().BeFalse();
        var error = engine.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be("SGT2004");
        error.File.Should().Be(po);
        error.LineNumber.Should().Be(9);
        error.Message.Should().Be("msgfmt -c: nplurals = 3... ...but some messages have only 2 plural forms (see also line 2)");
    }

    [Test]
    public void Execute_When_MsgfmtFailsWithoutALine_Then_SGT2004HasItsExitCodeAndMessages()
    {
        using var folder = new TestFolder();
        var po = folder.Write("Empty.po", string.Empty);
        var (task, engine) = Create(TestFolder.Msgfmt, po, folder.GetPath("Empty.mo"));

        var result = task.Execute();

        result.Should().BeFalse();
        var error = engine.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be("SGT2004");
        error.File.Should().Be(po);
        error.LineNumber.Should().Be(0);
        error.Message.Should().Be("msgfmt -c failed with exit code 1: warning: PO file header missing or invalid; warning: charset conversion will not work");
    }

    [Test]
    public void Execute_When_ACheckFails_Then_AnOlderMoIsDeleted()
    {
        using var folder = new TestFolder();
        var po = folder.WritePo("App.po", "msgid \"Open\"\nmsgstr \"Åbn\n");
        var mo = folder.Write("App.mo", "stale");
        var (task, engine) = Create(TestFolder.Msgfmt, po, mo);

        var result = task.Execute();

        result.Should().BeFalse();
        engine.Errors.Should().ContainSingle().Which.Message.Should().Be("msgfmt -c: end-of-line within string");
        File.Exists(mo).Should().BeFalse();
    }

    [Test]
    public void Execute_When_TheCheckPasses_Then_AnOlderMoIsReplaced()
    {
        using var folder = new TestFolder();
        var po = folder.WritePo("App.po", Open);
        var mo = folder.Write("App.mo", "stale");
        var (task, engine) = Create(TestFolder.Msgfmt, po, mo);

        var result = task.Execute();

        result.Should().BeTrue();
        engine.Errors.Should().BeEmpty();
        File.ReadAllBytes(mo).Take(4).Should().Equal(0xde, 0x12, 0x04, 0x95);
    }

    [Test]
    public void Execute_When_ThePoDoesNotExist_Then_SGT2009IsReportedAndMsgfmtIsNotStarted()
    {
        using var folder = new TestFolder();
        var po = folder.GetPath(@"Locales\da\Missing.po");
        var mo = folder.Write("Missing.mo", "stale");

        // A msgfmt that cannot be started would add SGT2003, so a single SGT2009 shows that it was not started.
        var (task, engine) = Create(folder.GetPath("no-msgfmt.exe"), po, mo);

        var result = task.Execute();

        result.Should().BeFalse();
        var error = engine.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be("SGT2009");
        error.File.Should().Be(po);
        error.LineNumber.Should().Be(0);
        error.Message.Should().Be("The catalog '" + po + "' does not exist; check the SundewGetTextPo item that lists it.");
        File.Exists(mo).Should().BeFalse();
    }

    [Test]
    public void Execute_When_ThePoIsAFolder_Then_SGT2009SaysSo()
    {
        using var folder = new TestFolder();
        var po = folder.GetPath("Folder.po");
        Directory.CreateDirectory(po);
        var (task, engine) = Create(folder.GetPath("no-msgfmt.exe"), po, folder.GetPath("Folder.mo"));

        var result = task.Execute();

        result.Should().BeFalse();
        var error = engine.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be("SGT2009");
        error.File.Should().Be(po);
        error.Message.Should().Be("The catalog '" + po + "' is a folder, not a .po file; check the SundewGetTextPo item that lists it.");
    }

    [Test]
    public void Execute_When_ThePoCannotBeRead_Then_SGT2009SaysWhyAndAnOlderMoIsDeleted()
    {
        using var folder = new TestFolder();
        var po = folder.WritePo("Locked.po", Open);
        var mo = folder.Write("Locked.mo", "stale");
        var (task, engine) = Create(folder.GetPath("no-msgfmt.exe"), po, mo);
        bool result;
        using (File.Open(po, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            result = task.Execute();
        }

        result.Should().BeFalse();
        var error = engine.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be("SGT2009");
        error.File.Should().Be(po);
        error.Message.Should().StartWith("The catalog '" + po + "' cannot be read: ").And.Contain("Locked.po");
        File.Exists(mo).Should().BeFalse();
    }

    [Test]
    public void Execute_When_MsgfmtCannotBeStarted_Then_SGT2003IsReportedAtThePo()
    {
        using var folder = new TestFolder();
        var po = folder.WritePo("App.po", Open);
        var msgfmt = folder.GetPath("no-msgfmt.exe");
        var (task, engine) = Create(msgfmt, po, folder.GetPath("App.mo"));

        var result = task.Execute();

        result.Should().BeFalse();
        var error = engine.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be("SGT2003");
        error.File.Should().Be(po);
        error.Message.Should().StartWith("msgfmt (GNU gettext) could not be started from '" + msgfmt + "' (").And.EndWith(").");
        File.Exists(task.MoFile).Should().BeFalse();
    }

    [Test]
    public void Execute_When_MsgfmtDoesNotFinishInTime_Then_ItIsStoppedAndSGT2004IsReported()
    {
        using var folder = new TestFolder();
        var po = folder.WritePo("App.po", Open);
        var mo = folder.Write("App.mo", "stale");

        // Loops in cmd.exe itself, so stopping the process leaves no child behind.
        var msgfmt = folder.Write("hang.cmd", "@echo off\r\n:loop\r\ngoto loop\r\n");
        var (task, engine) = Create(msgfmt, po, mo);
        task.Timeout = 1000;
        var watch = Stopwatch.StartNew();

        var result = task.Execute();

        watch.Stop();
        result.Should().BeFalse();
        var error = engine.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be("SGT2004");
        error.File.Should().Be(po);
        error.Message.Should().Be("msgfmt -c did not finish within 1 seconds (" + msgfmt + ").");
        watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(30));
        File.Exists(mo).Should().BeFalse();
    }

    [Test]
    public void Execute_When_MsgfmtStopsReadingALargePo_Then_TheTimeoutStillStopsIt()
    {
        using var folder = new TestFolder();

        // Far more than a pipe holds, so writing stdin blocks while the fake neither reads nor exits.
        var po = folder.WritePo("App.po", string.Concat(Enumerable.Range(0, 100000).Select(x => "msgid \"Text " + x + "\"\nmsgstr \"Tekst " + x + "\"\n\n")));
        var msgfmt = folder.Write("hang.cmd", "@echo off\r\n:loop\r\ngoto loop\r\n");
        var (task, engine) = Create(msgfmt, po, folder.GetPath("App.mo"));
        task.Timeout = 1000;

        var run = Task.Run(task.Execute);

        run.Wait(TimeSpan.FromSeconds(60)).Should().BeTrue();
        run.Result.Should().BeFalse();
        engine.Errors.Should().ContainSingle().Which.Message.Should().Be("msgfmt -c did not finish within 1 seconds (" + msgfmt + ").");
    }

    [Test]
    public void Cancel_When_MsgfmtRuns_Then_ItIsStoppedAndExecuteFailsWithoutAnError()
    {
        using var folder = new TestFolder();
        var po = folder.WritePo("App.po", Open);
        var mo = folder.Write("App.mo", "stale");
        var started = folder.GetPath("started.txt");

        // Marks that it runs, then loops in cmd.exe itself, so stopping the process leaves no child behind. The timeout stays 300 seconds.
        var msgfmt = folder.Write("hang.cmd", "@echo off\r\necho started>\"%~dp0started.txt\"\r\n:loop\r\ngoto loop\r\n");
        var (task, engine) = Create(msgfmt, po, mo);
        var run = Task.Run(task.Execute);
        var watch = Stopwatch.StartNew();
        while (!File.Exists(started) && watch.Elapsed < TimeSpan.FromSeconds(30))
        {
            Thread.Sleep(20);
        }

        File.Exists(started).Should().BeTrue();
        watch.Restart();

        task.Cancel();

        run.Wait(TimeSpan.FromSeconds(60)).Should().BeTrue();
        watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(30));
        run.Result.Should().BeFalse();
        engine.Errors.Should().BeEmpty();
        File.Exists(mo).Should().BeFalse();
    }

    [Test]
    public void Cancel_When_CalledBeforeExecute_Then_MsgfmtIsNotStarted()
    {
        using var folder = new TestFolder();
        var po = folder.WritePo("App.po", Open);

        // A msgfmt that cannot be started would add SGT2003, so no error shows that it was not started.
        var (task, engine) = Create(folder.GetPath("no-msgfmt.exe"), po, folder.GetPath("App.mo"));
        task.Cancel();

        var result = task.Execute();

        result.Should().BeFalse();
        engine.Errors.Should().BeEmpty();
        File.Exists(task.MoFile).Should().BeFalse();
    }

    [Test]
    public void Execute_When_MsgfmtSucceedsWithOtherOutput_Then_ItIsALowImportanceMessage()
    {
        using var folder = new TestFolder();
        var po = folder.WritePo("App.po", Open);
        var msgfmt = folder.Write("chatty.cmd", "@echo off\r\necho C:\\tools\\msgfmt.exe: ^<stdin^>: a remark 1>&2\r\necho mo\r\nexit /b 0\r\n");
        var (task, engine) = Create(msgfmt, po, folder.GetPath("App.mo"));

        var result = task.Execute();

        result.Should().BeTrue();
        engine.Errors.Should().BeEmpty();
        var message = engine.Messages.Should().ContainSingle().Subject;
        message.Importance.Should().Be(MessageImportance.Low);
        message.Message.Should().Be(po + ": msgfmt -c a remark");
        File.ReadAllText(task.MoFile).Should().Be("mo\r\n");
    }

    [Test]
    public void Execute_When_MsgfmtFailsSilently_Then_SGT2004HasTheExitCode()
    {
        using var folder = new TestFolder();
        var po = folder.WritePo("App.po", Open);
        var msgfmt = folder.Write("fail.cmd", "@exit /b 3\r\n");
        var (task, engine) = Create(msgfmt, po, folder.GetPath("App.mo"));

        var result = task.Execute();

        result.Should().BeFalse();
        engine.Errors.Should().ContainSingle().Which.Message.Should().Be("msgfmt -c failed with exit code 3.");
    }

    private static string Priced(string translation)
    {
        return "#, python-brace-format\nmsgid \"{price} each\"\nmsgstr \"" + translation + "\"\n";
    }

    private static (SundewGetTextMsgfmt Task, TestBuildEngine Engine) Create(string msgfmt, string po, string mo)
    {
        var engine = new TestBuildEngine();
        var task = new SundewGetTextMsgfmt { BuildEngine = engine, Msgfmt = msgfmt, PoFile = po, MoFile = mo };
        return (task, engine);
    }
}
