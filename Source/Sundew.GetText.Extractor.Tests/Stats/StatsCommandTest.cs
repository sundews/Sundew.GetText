// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StatsCommandTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Stats;

using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Po;
using Sundew.GetText.Extractor.Stats;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// <c>sgx stats</c>: the counts from sgx's reader, plural form problems, out of step with the .pot, <c>--json</c> and
/// <c>--check</c> with a fake msgfmt.
/// </summary>
public class StatsCommandTest
{
    private const string PotHeader = "msgid \"\"\nmsgstr \"\"\n\"POT-Creation-Date: 2026-12-19 10:00+0000\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\n";
    private const string PoHeader = "msgid \"\"\nmsgstr \"\"\n\"POT-Creation-Date: 2026-12-19 10:00+0000\\n\"\n\"Language: da\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\"Plural-Forms: nplurals=2; plural=(n != 1);\\n\"\n\n";
    private const string PotEntries = "#: ../A.cs:1\nmsgid \"Open\"\nmsgstr \"\"\n\n#: ../A.cs:2\n#, python-brace-format\nmsgid \"Hello {name}\"\nmsgstr \"\"\n\n#: ../A.cs:3\n#, python-brace-format\nmsgid \"{n} file\"\nmsgid_plural \"{n} files\"\nmsgstr[0] \"\"\nmsgstr[1] \"\"\n\n#: ../A.cs:4\nmsgid \"Save\"\nmsgstr \"\"\n";
    private const string PoEntries = "#: ../A.cs:1\nmsgid \"Open\"\nmsgstr \"Åbn\"\n\n#: ../A.cs:2\n#, fuzzy, python-brace-format\n#| msgid \"Hi {name}\"\nmsgid \"Hello {name}\"\nmsgstr \"Hej {name}\"\n\n#: ../A.cs:3\n#, python-brace-format\nmsgid \"{n} file\"\nmsgid_plural \"{n} files\"\nmsgstr[0] \"{n} fil\"\nmsgstr[1] \"{n} filer\"\n\n#: ../A.cs:4\nmsgid \"Save\"\nmsgstr \"\"\n\n#~ msgid \"Old\"\n#~ msgstr \"Gammel\"\n";

    [Test]
    public async Task Compute_When_APoIsCounted_Then_TranslatedFuzzyUntranslatedAndObsoleteAreCounted()
    {
        var statistics = CatalogStatistics.Compute(PoReader.Read(PoHeader + PoEntries));

        statistics.Should().BeEquivalentTo(new { Language = "da", PluralCount = 2, Total = 4, Translated = 2, Fuzzy = 1, Untranslated = 1, Obsolete = 1, Percent = 50 });
        statistics.Problems.Should().BeEmpty();
        await Task.CompletedTask;
    }

    [Test]
    [Arguments("msgstr[0] \"{n} fil\"\nmsgstr[1] \"{n} filer\"\nmsgstr[2] \"{n} filerne\"\n", "3 plural forms, nplurals is 2")]
    [Arguments("msgstr[0] \"{n} fil\"\n", "1 plural forms, nplurals is 2")]
    [Arguments("msgstr[0] \"{n} fil\"\nmsgstr[1] \"\"\n", "1 of 2 plural forms are empty")]
    public async Task Compute_When_APluralHasTheWrongForms_Then_AProblemIsReported(string forms, string problem)
    {
        var statistics = CatalogStatistics.Compute(PoReader.Read(PoHeader + "msgid \"{n} file\"\nmsgid_plural \"{n} files\"\n" + forms));

        statistics.Problems.Single().Should().EndWith(problem);
        statistics.Translated.Should().Be(0);
        await Task.CompletedTask;
    }

    [Test]
    public async Task Run_When_ThePoIsInStep_Then_TheCountsArePrintedAndTheExitCodeIs0()
    {
        using var folder = Create(PotHeader + PotEntries, PoHeader + PoEntries);

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "stats", "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Output.Should().Contain(folder.GetPath("Catalogs/da.po") + ": da: 2/4 translated (50%), 1 fuzzy, 1 untranslated, 1 obsolete, in step");
    }

    [Test]
    [Arguments("#: ../A.cs:4\nmsgid \"Save\"\nmsgstr \"\"\n", "#: ../A.cs:4\nmsgid \"Save\"\nmsgstr \"\"\n\nmsgid \"New\"\nmsgstr \"\"\n", "1 missing ('New')")]
    [Arguments("#: ../A.cs:4\nmsgid \"Save\"\nmsgstr \"\"\n", "#: ../A.cs:4\n#, no-wrap\nmsgid \"Save\"\nmsgstr \"\"\n", "1 flags differ ('Save')")]
    [Arguments("#: ../A.cs:4\nmsgid \"Save\"\nmsgstr \"\"\n", "#: ../B.cs:4\nmsgid \"Save\"\nmsgstr \"\"\n", "1 #: references differ ('Save')")]
    [Arguments("#: ../A.cs:4\nmsgid \"Save\"\nmsgstr \"\"\n", "#. TRANSLATORS: a button\n#: ../A.cs:4\nmsgid \"Save\"\nmsgstr \"\"\n", "1 #. comments differ ('Save')")]
    [Arguments("2026-12-19 10:00", "2026-12-20 10:00", "POT-Creation-Date is 2026-12-19 10:00+0000, the template's is 2026-12-20 10:00+0000")]
    public async Task Run_When_ThePoIsOutOfStep_Then_TheReasonIsPrintedAndTheExitCodeIs1(string poText, string potText, string reason)
    {
        using var folder = Create((PotHeader + PotEntries).Replace(poText, potText, System.StringComparison.Ordinal), PoHeader + PoEntries);

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "stats", "--pot", "Catalogs/App.pot", "--po", "Catalogs/da.po");

        result.ExitCode.Should().Be(ExitCodes.Findings, result.All);
        result.Error.Should().Contain(folder.GetPath("Catalogs/da.po") + ": error sgx: out of step with App.pot: " + reason);
        result.Output.Should().Contain("OUT OF STEP");
    }

    [Test]
    public async Task Run_When_TheOrderDiffers_Then_ThePoIsOutOfStep()
    {
        var swapped = "#: ../A.cs:4\nmsgid \"Save\"\nmsgstr \"\"\n\n" + PotEntries.Substring(0, PotEntries.IndexOf("#: ../A.cs:4", System.StringComparison.Ordinal)).TrimEnd('\n') + "\n";
        using var folder = Create(PotHeader + swapped, PoHeader + PoEntries);

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "stats", "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.Findings);
        result.Error.Should().Contain("the entries are not in the template's order");
    }

    [Test]
    public async Task Run_When_OnlyAPoIsGiven_Then_ItIsNotComparedWithATemplate()
    {
        using var folder = Create(PotHeader + "msgid \"Other\"\nmsgstr \"\"\n", PoHeader + PoEntries);

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "stats", "Catalogs/da.po");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Output.Should().NotContain("in step").And.NotContain("OUT OF STEP");
    }

    [Test]
    public async Task Run_When_JsonIsAsked_Then_OneArrayIsPrinted()
    {
        using var folder = Create(PotHeader + PotEntries, PoHeader + PoEntries);

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "stats", "--json", "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        using var document = JsonDocument.Parse(result.Output);
        var item = document.RootElement.EnumerateArray().Single();
        item.GetProperty("po").GetString().Should().Be(folder.GetPath("Catalogs/da.po"));
        item.GetProperty("language").GetString().Should().Be("da");
        item.GetProperty("translated").GetInt32().Should().Be(2);
        item.GetProperty("fuzzy").GetInt32().Should().Be(1);
        item.GetProperty("untranslated").GetInt32().Should().Be(1);
        item.GetProperty("obsolete").GetInt32().Should().Be(1);
        item.GetProperty("outOfStep").GetBoolean().Should().BeFalse();
        item.GetProperty("checkPassed").ValueKind.Should().Be(JsonValueKind.Null);
        result.Output.Should().NotContain("\r");
    }

    [Test]
    public async Task Run_When_CheckFindsAnError_Then_TheExitCodeIs1()
    {
        using var folder = Create(PotHeader + PotEntries, PoHeader + PoEntries);
        using var gettext = new FakeGettext(FakeGettext.Compile(1, new byte[] { 1 }, "in.po:20: a format specification for argument 'name' doesn't exist in 'msgstr'\nmsgfmt: found 1 fatal error\n"));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "stats", "--check", "--gettext", gettext.Folder, "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.Findings);
        result.Output.Should().Contain("msgfmt -c FAILED");
        result.Error.Should().Contain(folder.GetPath("Catalogs/da.po") + "(20): error msgfmt:");
        gettext.Runs.Single().Arguments.Should().Equal("-c", "--statistics", "-o", "out.mo", "in.po");
        System.IO.File.Exists(folder.GetPath("Catalogs/da.mo")).Should().BeFalse();
    }

    [Test]
    [Arguments("{name,12:N0}", true)]
    [Arguments("{name:.2f}", false)]
    [Arguments("{name,x}", false)]
    public async Task Run_When_CheckFindsAWrongFormat_Then_TheExitCodeIs1(string placeholder, bool isRight)
    {
        using var folder = Create(PotHeader + PotEntries, PoHeader + PoEntries.Replace("#, fuzzy, python-brace-format\n#| msgid \"Hi {name}\"", "#, python-brace-format", System.StringComparison.Ordinal).Replace("Hej {name}", "Hej " + placeholder, System.StringComparison.Ordinal));
        using var gettext = new FakeGettext(FakeGettext.Compile(0, new byte[] { 1 }, "3 translated messages.\n"));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "stats", "--check", "--gettext", gettext.Folder, "Catalogs/App.pot");
        var json = await SgxRun.WithFakeAsync(folder.Path, gettext, "stats", "--check", "--json", "--gettext", gettext.Folder, "Catalogs/App.pot");

        result.ExitCode.Should().Be(isRight ? ExitCodes.Success : ExitCodes.Findings, result.All);
        result.Output.Contains("in step, msgfmt -c passed, formats FAILED", System.StringComparison.Ordinal).Should().Be(!isRight);
        result.Error.Contains(folder.GetPath("Catalogs/da.po") + "(15): error sgx: the ", System.StringComparison.Ordinal).Should().Be(!isRight);
        json.ExitCode.Should().Be(result.ExitCode);
        using var document = JsonDocument.Parse(json.Output);
        document.RootElement.EnumerateArray().Single().GetProperty("checkPassed").GetBoolean().Should().Be(isRight);
    }

    [Test]
    public async Task Run_When_CheckPasses_Then_TheExitCodeIs0()
    {
        using var folder = Create(PotHeader + PotEntries, PoHeader + PoEntries);
        using var gettext = new FakeGettext(FakeGettext.Compile(0, new byte[] { 1 }, "in.po:2: warning: header field 'Last-Translator' missing in header\n2 translated messages.\n"));

        var result = await SgxRun.WithFakeAsync(folder.Path, gettext, "stats", "--check", "--gettext", gettext.Folder, "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Output.Should().Contain("msgfmt -c passed");
        result.Error.Should().NotContain("header field");
    }

    [Test]
    public async Task Run_When_CheckHasNoTools_Then_TheExitCodeIs3()
    {
        using var folder = Create(PotHeader + PotEntries, PoHeader + PoEntries);

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "stats", "--check", "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.GettextNotFound);
        result.Error.Should().Contain("sgx stats needs GNU gettext");
    }

    [Test]
    public async Task Run_When_AProjectHasPoFilesButNoTemplate_Then_ItIsOutOfStep()
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><PackageReference Include=\"Sundew.GetText\" /></ItemGroup></Project>");
        folder.Write("App/Catalogs/da.po", PoHeader + PoEntries);

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "stats", "App");

        result.ExitCode.Should().Be(ExitCodes.Findings);
        result.Error.Should().Contain("no template: " + folder.GetPath("App/Catalogs/App.pot") + " does not exist");
    }

    private static TempFolder Create(string pot, string po)
    {
        var folder = new TempFolder();
        folder.Write("Catalogs/App.pot", pot);
        folder.Write("Catalogs/da.po", po);
        return folder;
    }
}
