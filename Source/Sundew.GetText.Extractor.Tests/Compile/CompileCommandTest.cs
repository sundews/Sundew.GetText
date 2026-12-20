// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CompileCommandTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Compile;

using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Gettext;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// <c>sgx compile</c> with a fake msgfmt (section 11): the .mo is copied only on success and only when its bytes differ, a failed check
/// leaves the old .mo, and <c>--output</c>.
/// </summary>
public class CompileCommandTest
{
    private const string Po = "msgid \"\"\nmsgstr \"\"\n\"Language: da\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\nmsgid \"Open\"\nmsgstr \"Åbn\"\n";
    private static readonly byte[] Mo = { 0xde, 0x12, 0x04, 0x95, 1, 2, 3 };

    [Test]
    public async Task Run_When_MsgfmtSucceeds_Then_TheMoIsWrittenNextToThePo()
    {
        using var folder = CreatePo();
        using var gettext = new FakeGettext(FakeGettext.Compile(0, Mo, "in.po:2: warning: header field 'Last-Translator' missing in header\n1 translated message.\n"));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "compile", "--gettext", gettext.Folder, "Catalogs/da.po");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        var run = gettext.Runs.Single();
        run.Tool.Should().Be("msgfmt");
        run.Arguments.Should().Equal("-c", "--statistics", "-o", "out.mo", "in.po");
        run.Arguments.Should().NotContain("--use-fuzzy");
        File.ReadAllBytes(folder.GetPath("Catalogs/da.mo")).Should().Equal(Mo);
        result.Output.Should().Contain("Compiled: " + folder.GetPath("Catalogs/da.mo") + " (1 translated message.)");
        result.Error.Should().Contain(folder.GetPath("Catalogs/da.po") + "(2): warning msgfmt: header field 'Last-Translator' missing in header");
    }

    [Test]
    public async Task Run_When_TheMoIsUnchanged_Then_ItIsNotWritten()
    {
        using var folder = CreatePo();
        var path = folder.GetPath("Catalogs/da.mo");
        File.WriteAllBytes(path, Mo);
        var written = File.GetLastWriteTimeUtc(path).AddHours(-1);
        File.SetLastWriteTimeUtc(path, written);
        using var gettext = new FakeGettext(FakeGettext.Compile(0, Mo, "1 translated message.\n"));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "compile", "--gettext", gettext.Folder, "Catalogs/da.po");

        result.ExitCode.Should().Be(ExitCodes.Success);
        result.Output.Should().Contain("Unchanged: " + path);
        File.GetLastWriteTimeUtc(path).Should().Be(written);
    }

    [Test]
    public async Task Run_When_TheCheckFails_Then_TheOldMoIsKeptAndTheExitCodeIs1()
    {
        using var folder = CreatePo();
        File.WriteAllBytes(folder.GetPath("Catalogs/da.mo"), new byte[] { 9, 9 });

        // msgfmt writes a .mo even when the check fails (F7).
        using var gettext = new FakeGettext(FakeGettext.Compile(1, Mo, "in.po:7: a format specification for argument 'a' doesn't exist in 'msgstr'\nmsgfmt: found 1 fatal error\n1 translated message.\n"));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "compile", "--gettext", gettext.Folder, "Catalogs/da.po");

        result.ExitCode.Should().Be(ExitCodes.Findings);
        File.ReadAllBytes(folder.GetPath("Catalogs/da.mo")).Should().Equal(9, 9);
        result.Error.Should().Contain(folder.GetPath("Catalogs/da.po") + "(7): error msgfmt: a format specification for argument 'a' doesn't exist in 'msgstr'");
        result.Output.Should().Contain("Failed: " + folder.GetPath("Catalogs/da.po"));
    }

    [Test]
    public async Task Run_When_MsgfmtCrashes_Then_TheExitCodeIs4()
    {
        using var folder = CreatePo();
        using var gettext = new FakeGettext(_ => new ProcessResult(-1073741819, string.Empty, string.Empty, false));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "compile", "--gettext", gettext.Folder, "Catalogs/da.po");

        result.ExitCode.Should().Be(ExitCodes.GettextFailed);
        File.Exists(folder.GetPath("Catalogs/da.mo")).Should().BeFalse();
    }

    [Test]
    public async Task Run_When_OutputIsGiven_Then_TheMoIsWrittenThere()
    {
        using var folder = CreatePo();
        using var gettext = new FakeGettext(FakeGettext.Compile(0, Mo, "1 translated message.\n"));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "compile", "--gettext", gettext.Folder, "-o", "out/mo", "Catalogs/da.po");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        File.ReadAllBytes(folder.GetPath("out/mo/da.mo")).Should().Equal(Mo);
        File.Exists(folder.GetPath("Catalogs/da.mo")).Should().BeFalse();
    }

    [Test]
    public async Task Run_When_TwoPoFilesWouldWriteOneMo_Then_TheExitCodeIs2()
    {
        using var folder = CreatePo();
        folder.Write("Other/da.po", Po);
        using var gettext = new FakeGettext(FakeGettext.Compile(0, Mo, string.Empty));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "compile", "--gettext", gettext.Folder, "-o", "out", "Catalogs/da.po", "Other/da.po");

        result.ExitCode.Should().Be(ExitCodes.Usage);
        result.Error.Should().Contain("would both be compiled to");
        gettext.Runs.Should().BeEmpty();
    }

    private static TempFolder CreatePo()
    {
        var folder = new TempFolder();
        folder.Write("Catalogs/da.po", Po);
        return folder;
    }
}
