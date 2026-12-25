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
/// <c>sgx compile</c> with a fake msgfmt: the .mo is copied only on success and only when its bytes differ, a failed check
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
    public async Task Run_When_ATranslationHasItsOwnFormats_Then_ACopyWithoutThemIsCheckedAndThePoIsCompiled()
    {
        using var folder = CreatePo();
        var text = Po + "\n#, python-brace-format\nmsgid \"{price} each\"\nmsgstr \"{price:N0} stk\"\n";
        folder.Write("Catalogs/da.po", text);
        using var gettext = new FakeGettext(run => FakeGettext.Compile(0, run.Arguments[0] == "-c" ? new byte[] { 1 } : Mo, "in.po:2: warning: from " + run.Arguments[0] + "\n2 translated messages.\n")(run));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "compile", "--gettext", gettext.Folder, "Catalogs/da.po");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        gettext.Runs.Select(x => string.Join(" ", x.Arguments)).Should().Equal("-c --statistics -o out.mo in.po", "--statistics -o out.mo in.po");
        gettext.Runs[0].ReadInput("in.po").Should().Be(text.Replace("{price:N0}", "{price}", System.StringComparison.Ordinal));
        gettext.Runs[1].ReadInput("in.po").Should().Be(text);
        File.ReadAllBytes(folder.GetPath("Catalogs/da.mo")).Should().Equal(Mo);
        result.Output.Split("2 translated messages.").Should().HaveCount(2);
        result.Error.Should().Contain("warning msgfmt: from -c").And.Contain("warning msgfmt: from --statistics");
    }

    [Test]
    public async Task Run_When_TheCopyFailsTheCheck_Then_ThePoIsNotCompiled()
    {
        using var folder = CreatePo();
        folder.Write("Catalogs/da.po", Po + "\n#, python-brace-format\nmsgid \"{price} each\"\nmsgstr \"{pris:N0} stk\"\n");
        using var gettext = new FakeGettext(FakeGettext.Compile(1, Mo, "in.po:12: a format specification for argument 'price' doesn't exist in 'msgstr'\n2 translated messages.\n"));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "compile", "--gettext", gettext.Folder, "Catalogs/da.po");

        result.ExitCode.Should().Be(ExitCodes.Findings);
        gettext.Runs.Should().ContainSingle();
        File.Exists(folder.GetPath("Catalogs/da.mo")).Should().BeFalse();
        result.Output.Should().Contain("Failed: " + folder.GetPath("Catalogs/da.po") + " (2 translated messages.)");
    }

    [Test]
    public async Task Run_When_AFormatLooksLikePythons_Then_ItIsAWarningAtItsLine()
    {
        using var folder = CreatePo();
        folder.Write("Catalogs/da.po", Po + "\n#, python-brace-format\nmsgid \"{price} each\"\nmsgstr \"{price:.2f} stk\"\n");
        using var gettext = new FakeGettext(FakeGettext.Compile(0, Mo, "2 translated messages.\n"));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "compile", "--gettext", gettext.Folder, "Catalogs/da.po");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Error.Should().Contain(folder.GetPath("Catalogs/da.po") + "(11): warning sgx: the format '.2f' of {price} looks like Python's");
        File.Exists(folder.GetPath("Catalogs/da.mo")).Should().BeTrue();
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

        // msgfmt writes a .mo even when the check fails.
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
    [Arguments("Catalogs/App.pot", "Catalogs/da.po", "out/da/App.mo")]
    [Arguments("Catalogs/App.pot", "Catalogs/da_DK.po", "out/da_DK/App.mo")]
    [Arguments("Catalogs/App.pot", "Catalogs/da/App.po", "out/da/App.mo")]
    [Arguments("Catalogs/App.pot", "Catalogs/da/LC_MESSAGES/App.po", "out/da/LC_MESSAGES/App.mo")]
    [Arguments(null, "Catalogs/da/App.po", "out/da/App.mo")]
    [Arguments(null, "Catalogs/da-DK/App.po", "out/da-DK/App.mo")]
    [Arguments(null, "Catalogs/da/LC_MESSAGES/App.po", "out/da/LC_MESSAGES/App.mo")]
    [Arguments("Catalogs/da/App.pot", "Catalogs/da/App.po", "out/da/App.mo")]
    [Arguments("Catalogs/da/Lib.pot", "Catalogs/da/App.po", "out/da/App.mo")]
    [Arguments("Catalogs/App.pot", "Catalogs/nb.po", "out/nb/App.mo")]
    public async Task Run_When_OutputIsGiven_Then_TheMoIsWrittenWhereTheRunTimeLooksForIt(string? pot, string po, string expectedMo)
    {
        using var folder = new TempFolder();
        folder.Write(po, Po);
        if (pot != null)
        {
            folder.Write(pot, Po);
        }

        using var gettext = new FakeGettext(FakeGettext.Compile(0, Mo, "1 translated message.\n"));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "compile", "--gettext", gettext.Folder, "-o", "out", po);

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.All.Should().NotContain("Note:");
        Directory.GetFiles(folder.GetPath("out"), "*", SearchOption.AllDirectories).Should().Equal(Path.GetFullPath(folder.GetPath(expectedMo)));
    }

    [Test]
    public async Task Run_When_OutputIsGivenForSeveralLanguagesAndDomains_Then_EachKeepsItsCultureFolder()
    {
        using var folder = new TempFolder();
        foreach (var file in new[] { "One/App.pot", "One/da.po", "One/de.po", "Two/Lib.pot", "Two/da/Lib.po", "Two/de/Lib.po" })
        {
            folder.Write(file, Po);
        }

        using var gettext = new FakeGettext(FakeGettext.Compile(0, Mo, string.Empty));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "compile", "--gettext", gettext.Folder, "-o", "out", "One/App.pot", "Two/Lib.pot");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        Directory.GetFiles(folder.GetPath("out"), "*", SearchOption.AllDirectories).Should().BeEquivalentTo(
            new[] { "out/da/App.mo", "out/de/App.mo", "out/da/Lib.mo", "out/de/Lib.mo" }.Select(x => Path.GetFullPath(folder.GetPath(x))));
    }

    [Test]
    public async Task Run_When_OutputIsGivenAndProjectsShareACultureFolder_Then_EachDomainKeepsItsName()
    {
        using var folder = new TempFolder();
        foreach (var domain in new[] { "App", "Lib" })
        {
            folder.Write(domain + "/" + domain + ".csproj", $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <ItemGroup>
                    <PackageReference Include="Sundew.GetText" Version="1.0.0" />
                    <SundewGetTextPo Include="../Shared/da/{domain}.po" Link="Locales/da/{domain}.po" />
                  </ItemGroup>
                </Project>
                """);
            folder.Write("Shared/da/" + domain + ".po", Po);
        }

        using var gettext = new FakeGettext(FakeGettext.Compile(0, Mo, string.Empty));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "compile", "--no-msbuild", "--gettext", gettext.Folder, "-o", "out", "App/App.csproj", "Lib/Lib.csproj");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        Directory.GetFiles(folder.GetPath("out"), "*", SearchOption.AllDirectories).Should().BeEquivalentTo(
            new[] { "out/da/App.mo", "out/da/Lib.mo" }.Select(x => Path.GetFullPath(folder.GetPath(x))), result.All);
    }

    [Test]
    public async Task Run_When_OutputIsGivenAndAPoIsNamedNeitherAsItsLanguageNorItsDomain_Then_TheMoKeepsItsNameAndANoteSaysSo()
    {
        using var folder = new TempFolder();
        folder.Write("Shared/da/Lib.pot", Po);
        folder.Write("Shared/da/App.po", Po.Replace("\"Language: da\\n\"\n", string.Empty, System.StringComparison.Ordinal));
        using var gettext = new FakeGettext(FakeGettext.Compile(0, Mo, string.Empty));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "compile", "--gettext", gettext.Folder, "-o", "out", "Shared/da/App.po");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        File.Exists(folder.GetPath("out/App.mo")).Should().BeTrue(result.All);
        result.Output.Should().Contain("Note:").And.Contain("Language header");
    }

    [Test]
    public async Task Run_When_OutputIsGivenAndTheDomainIsNotKnown_Then_TheMoKeepsItsNameAndANoteSaysSo()
    {
        using var folder = CreatePo();
        using var gettext = new FakeGettext(FakeGettext.Compile(0, Mo, "1 translated message.\n"));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "compile", "--gettext", gettext.Folder, "-o", "out/mo", "Catalogs/da.po");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        File.ReadAllBytes(folder.GetPath("out/mo/da.mo")).Should().Equal(Mo);
        File.Exists(folder.GetPath("Catalogs/da.mo")).Should().BeFalse();
        result.Output.Should().Contain("Note: neither a .pot nor the folders of " + folder.GetPath("Catalogs/da.po"));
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
