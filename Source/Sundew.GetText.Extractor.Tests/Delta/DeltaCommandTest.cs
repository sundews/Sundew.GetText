// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DeltaCommandTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Delta;

using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Delta;
using Sundew.GetText.Extractor.Po;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// <c>sgx export</c> and <c>sgx import</c> on files: the files written, the messages, the exit codes, the rejects file, a
/// re-import, a refused delta, <c>--dry-run</c>, <c>--machine-translated</c> and the manifest found next to the delta.
/// </summary>
public class DeltaCommandTest
{
    [Test]
    public async Task Export_When_APoHasWorkToDo_Then_TheDeltaAndTheManifestAreWrittenNextToIt()
    {
        using var folder = CreateCatalogs();

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Output.Should().Contain("Exported: " + folder.GetPath("Catalogs/da.delta.po") + " (7 entries: 3 untranslated, 4 fuzzy; words: 8 new, 10 fuzzy)");
        result.Output.Should().Contain(folder.GetPath("Catalogs/de.po") + ": nothing to translate");
        File.Exists(folder.GetPath("Catalogs/de.delta.po")).Should().BeFalse();
        var delta = PoReader.ReadFile(folder.GetPath("Catalogs/da.delta.po"));
        delta.Entries.Should().HaveCount(7);
        var manifest = DeltaManifest.Read("da.delta.json", File.ReadAllBytes(folder.GetPath("Catalogs/da.delta.json")));
        manifest.Po.Should().Be("da.po");
        File.ReadAllText(folder.GetPath("Catalogs/da.delta.po")).Should().NotContain("\r");
    }

    [Test]
    public async Task Export_When_OutputAndLanguageAreGiven_Then_OnlyThatLanguageIsWrittenThereWithARelativePo()
    {
        using var folder = CreateCatalogs();
        folder.Write("Catalogs/de.po", DeltaScenario.Header.Replace("Language: da", "Language: de", System.StringComparison.Ordinal) + "\nmsgid \"Open\"\nmsgstr \"\"\n");

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/da.po", "Catalogs/de.po", "--language", "da", "-o", "Out");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        File.Exists(folder.GetPath("Out/da.delta.po")).Should().BeTrue();
        File.Exists(folder.GetPath("Out/de.delta.po")).Should().BeFalse();
        DeltaManifest.Read("da.delta.json", File.ReadAllBytes(folder.GetPath("Out/da.delta.json"))).Po.Should().Be("../Catalogs/da.po");
    }

    [Test]
    public async Task Export_When_TwoPoFilesWouldWriteOneDelta_Then_TheExitCodeIs2AndNothingIsWritten()
    {
        using var folder = CreateCatalogs();
        folder.Write("Other/da.po", DeltaScenario.Text());

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "-o", "Out", "--po", "Catalogs/da.po", "Other/da.po");

        result.ExitCode.Should().Be(ExitCodes.Usage, result.All);
        result.Error.Should().Contain("two .po files would be exported to");
        Directory.Exists(folder.GetPath("Out")).Should().BeFalse();
    }

    [Test]
    public async Task Import_When_ATranslatedDeltaIsImported_Then_ThePoIsWrittenAndAReimportChangesNothing()
    {
        using var folder = CreateCatalogs();
        await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/da.po");
        TranslateFile(folder.GetPath("Catalogs/da.delta.po"), x => x.Translate("Save the current document", "Gem det aktuelle dokument").Translate("Exported {count} rows", "Eksporterede {count} rækker"));

        var first = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "Catalogs/da.delta.po");
        var imported = File.ReadAllBytes(folder.GetPath("Catalogs/da.po"));
        var mtime = File.GetLastWriteTimeUtc(folder.GetPath("Catalogs/da.po"));
        var second = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "Catalogs/da.delta.po");

        first.ExitCode.Should().Be(ExitCodes.Success, first.All);
        first.Output.Should().Contain("  imported 'Save the current document'").And.Contain("  imported 'Exported {count} rows'");
        first.Output.Should().Contain("  2 imported, 0 imported fuzzy, 0 partial, 0 cleared, 0 same, 0 conflicts, 0 rejected, 5 skipped");
        first.Output.Should().Contain("Updated: " + folder.GetPath("Catalogs/da.po"));
        PoReader.ReadFile(folder.GetPath("Catalogs/da.po")).Get("Save the current document").Translations.Single().Should().Be("Gem det aktuelle dokument");
        second.ExitCode.Should().Be(ExitCodes.Success, second.All);
        second.Output.Should().Contain("  same 'Save the current document'").And.Contain("Unchanged: " + folder.GetPath("Catalogs/da.po"));
        File.ReadAllBytes(folder.GetPath("Catalogs/da.po")).Should().Equal(imported);
        File.GetLastWriteTimeUtc(folder.GetPath("Catalogs/da.po")).Should().Be(mtime);
    }

    [Test]
    [Arguments("{count,8:N0}", false)]
    [Arguments("{count:.2f}", true)]
    [Arguments("{count,x}", true)]
    public async Task Import_When_ATranslationHasItsOwnFormat_Then_ItIsFuzzyOnlyWhenTheFormatCannotBeRight(string placeholder, bool isFuzzy)
    {
        using var folder = CreateCatalogs();
        await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/da.po");
        TranslateFile(folder.GetPath("Catalogs/da.delta.po"), x => x.Translate("Exported {count} rows", "Eksporterede " + placeholder + " rækker"));

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "Catalogs/da.delta.po");

        result.Output.Should().Contain(isFuzzy ? "  imported fuzzy 'Exported {count} rows' (" : "  imported 'Exported {count} rows'");
        var entry = PoReader.ReadFile(folder.GetPath("Catalogs/da.po")).Get("Exported {count} rows");
        entry.IsFuzzy.Should().Be(isFuzzy);
        entry.Translations.Single().Should().Be("Eksporterede " + placeholder + " rækker");
    }

    [Test]
    public async Task Import_When_NothingChanges_Then_APoInAnotherLayoutIsNotRewritten()
    {
        using var folder = CreateCatalogs();
        await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/da.po");
        var handWritten = DeltaScenario.Header + DeltaScenario.Entries.Replace("#: ../Main.cs:1\n", "#: ../Main.cs:1  \n", System.StringComparison.Ordinal);
        folder.Write("Catalogs/da.po", handWritten);
        var before = File.ReadAllBytes(folder.GetPath("Catalogs/da.po"));

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "Catalogs/da.delta.po");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Output.Should().Contain("Unchanged: ");
        File.ReadAllBytes(folder.GetPath("Catalogs/da.po")).Should().Equal(before);
    }

    [Test]
    public async Task RejectsGoToRejPo_When_AnEntryCannotBeMatched_Then_ItIsWrittenThereAndDeletedByACleanImport()
    {
        using var folder = CreateCatalogs();
        await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/da.po");
        var deltaPath = folder.GetPath("Catalogs/da.delta.po");
        var original = File.ReadAllBytes(deltaPath);
        TranslateFile(deltaPath, x => x.Translate("Save the current document", "Gem det aktuelle dokument").Translate("Exported {count} rows", "Eksporterede {count} rækker").Get("Save the current document").Id = "Save the document");

        var rejected = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "Catalogs/da.delta.po");
        var rejects = PoReader.ReadFile(folder.GetPath("Catalogs/da.delta.rej.po"));
        File.WriteAllBytes(deltaPath, original);
        TranslateFile(deltaPath, x => x.Translate("Save the current document", "Gem det aktuelle dokument"));
        var clean = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "Catalogs/da.delta.po");

        rejected.ExitCode.Should().Be(ExitCodes.Findings, rejected.All);
        rejected.Output.Should().Contain("  REJECTED 'Save the document' (its sgx-base is that of 'Save the current document' (was the msgid or msgctxt edited?))");
        rejected.Output.Should().Contain("Wrote the rejected entries to " + folder.GetPath("Catalogs/da.delta.rej.po"));
        rejects.Entries.Single().Should().Match<PoEntry>(x => x.Id == "Save the document" && x.Translations[0] == "Gem det aktuelle dokument" && x.TranslatorComments[0] == "sgx: rejected: its sgx-base is that of 'Save the current document' (was the msgid or msgctxt edited?)");
        rejects.HeaderFields.Get(DeltaExporter.DeltaOfField).Should().Be("da");
        clean.ExitCode.Should().Be(ExitCodes.Success, clean.All);
        clean.Output.Should().Contain("Deleted the old rejects: " + folder.GetPath("Catalogs/da.delta.rej.po"));
        File.Exists(folder.GetPath("Catalogs/da.delta.rej.po")).Should().BeFalse();
        PoReader.ReadFile(folder.GetPath("Catalogs/da.po")).Get("Save the current document").Translations.Single().Should().Be("Gem det aktuelle dokument");
    }

    [Test]
    public async Task WrongLanguage_When_ADeltaIsImportedIntoAnotherLanguage_Then_TheExitCodeIs2AndThePoIsUntouched()
    {
        using var folder = CreateCatalogs();
        await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/da.po");
        TranslateFile(folder.GetPath("Catalogs/da.delta.po"), x => x.Translate("Save the current document", "Gem det aktuelle dokument"));
        var before = File.ReadAllBytes(folder.GetPath("Catalogs/de.po"));

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "--po", "Catalogs/de.po", "Catalogs/da.delta.po");

        result.ExitCode.Should().Be(ExitCodes.Usage, result.All);
        result.Error.Should().Contain(folder.GetPath("Catalogs/da.delta.po") + ": error sgx: refused: the delta is for language 'da', de.po is 'de'; nothing imported.");
        File.ReadAllBytes(folder.GetPath("Catalogs/de.po")).Should().Equal(before);
    }

    [Test]
    public async Task Import_When_TwoDeltasAreGiven_Then_TheyAreAppliedInOrderAndThePoIsWrittenOnce()
    {
        using var folder = CreateCatalogs();
        await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/da.po");
        Directory.CreateDirectory(folder.GetPath("Second"));
        File.Copy(folder.GetPath("Catalogs/da.delta.po"), folder.GetPath("Second/da.delta.po"));
        File.Copy(folder.GetPath("Catalogs/da.delta.json"), folder.GetPath("Second/da.delta.json"));
        TranslateFile(folder.GetPath("Catalogs/da.delta.po"), x => x.Translate("Save the current document", "Gem det aktuelle dokument"));
        TranslateFile(folder.GetPath("Second/da.delta.po"), x => x.Translate("Exported {count} rows", "Eksporterede {count} rækker"));

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "--po", "Catalogs/da.po", "Catalogs/da.delta.po", "Second/da.delta.po");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Output.Split("Updated: ").Should().HaveCount(2);
        var po = PoReader.ReadFile(folder.GetPath("Catalogs/da.po"));
        po.Get("Save the current document").Translations.Single().Should().Be("Gem det aktuelle dokument");
        po.Get("Exported {count} rows").Translations.Single().Should().Be("Eksporterede {count} rækker");
    }

    [Test]
    public async Task Import_When_DryRunIsGiven_Then_NothingIsWritten()
    {
        using var folder = CreateCatalogs();
        await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/da.po");
        TranslateFile(folder.GetPath("Catalogs/da.delta.po"), x => x.Translate("Save the current document", "Gem det aktuelle dokument").Get("Exported {count} rows").Id = "Exported rows");
        var before = File.ReadAllBytes(folder.GetPath("Catalogs/da.po"));

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "--dry-run", "Catalogs/da.delta.po");

        result.ExitCode.Should().Be(ExitCodes.Findings, result.All);
        result.Output.Should().Contain("Would update: ").And.Contain("Would write the rejected entries to ");
        File.ReadAllBytes(folder.GetPath("Catalogs/da.po")).Should().Equal(before);
        File.Exists(folder.GetPath("Catalogs/da.delta.rej.po")).Should().BeFalse();
    }

    [Test]
    public async Task MachineTranslatedStaysFuzzy_When_TheOptionIsGiven_Then_TheImportedEntriesAreFuzzyAndTheExitCodeIs0()
    {
        using var folder = CreateCatalogs();
        await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/da.po");
        TranslateFile(folder.GetPath("Catalogs/da.delta.po"), x => x.Translate("Save the current document", "Gem det aktuelle dokument"));

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "--machine-translated", "Catalogs/da.delta.po");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Output.Should().Contain("  imported fuzzy 'Save the current document' (machine-translated)");
        PoReader.ReadFile(folder.GetPath("Catalogs/da.po")).Get("Save the current document").IsFuzzy.Should().BeTrue();
    }

    [Test]
    public async Task StrippedComments_When_ThereIsNoManifest_Then_TheTargetIsTheNamesakeNextToTheDelta()
    {
        using var folder = CreateCatalogs();
        await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/da.po");
        File.Delete(folder.GetPath("Catalogs/da.delta.json"));
        TranslateFile(folder.GetPath("Catalogs/da.delta.po"), x => x.Translate("Save the current document", "Gem det aktuelle dokument").Translate("Could not reach the server.", "Kunne ikke nå serveren.").StripExtractedComments());

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "Catalogs/da.delta.po");

        result.ExitCode.Should().Be(ExitCodes.Findings, result.All);
        result.Output.Should().Contain("(no manifest)").And.Contain("  imported 'Save the current document'").And.Contain("  CONFLICT 'Could not reach the server.': da.po changed since export: now ");
    }

    [Test]
    public async Task Import_When_TheDeltaDoesNotExist_Then_TheExitCodeIs2()
    {
        using var folder = CreateCatalogs();

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "Catalogs/xx.delta.po");
        var none = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import");

        result.ExitCode.Should().Be(ExitCodes.Usage, result.All);
        result.Error.Should().Contain("xx.delta.po");
        none.ExitCode.Should().Be(ExitCodes.Usage, none.All);
    }

    [Test]
    public async Task Export_When_ATemplateIsGivenAsAPo_Then_TheExitCodeIs2AndNothingIsWritten()
    {
        using var folder = CreateCatalogs();

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/da.po", "--po", "Catalogs/App.pot");

        result.ExitCode.Should().Be(ExitCodes.Usage, result.All);
        result.Error.Should().Contain("App.pot is a template, not a translation");
        File.Exists(folder.GetPath("Catalogs/da.delta.po")).Should().BeFalse();
        File.Exists(folder.GetPath("Catalogs/App.pot.delta.po")).Should().BeFalse();
    }

    [Test]
    public async Task Export_When_NothingIsLeftToTranslate_Then_AnEarlierDeltaIsDeleted()
    {
        using var folder = CreateCatalogs();
        folder.Write("Catalogs/de.delta.po", "msgid \"\"\nmsgstr \"\"\n");
        folder.Write("Catalogs/de.delta.json", "{}");

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/de.po");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Output.Should().Contain("nothing to translate").And.Contain("Deleted the earlier delta: " + folder.GetPath("Catalogs/de.delta.po"));
        File.Exists(folder.GetPath("Catalogs/de.delta.po")).Should().BeFalse();
        File.Exists(folder.GetPath("Catalogs/de.delta.json")).Should().BeFalse();
    }

    [Test]
    public async Task Import_When_ALaterExportReplacedTheManifest_Then_TheDeltaIsRefused()
    {
        using var folder = CreateCatalogs();
        await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/da.po");
        TranslateFile(folder.GetPath("Catalogs/da.delta.po"), x => x.Translate("Save the current document", "Gem det aktuelle dokument"));
        var sent = File.ReadAllBytes(folder.GetPath("Catalogs/da.delta.po"));
        TranslateFile(folder.GetPath("Catalogs/da.po"), x => x.Translate("Exported {count} rows", "Eksporterede {count} rækker"));
        var second = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/da.po");
        File.WriteAllBytes(folder.GetPath("Catalogs/da.delta.po"), sent);
        var before = File.ReadAllBytes(folder.GetPath("Catalogs/da.po"));

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "Catalogs/da.delta.po");

        second.Output.Should().Contain("replaced an earlier delta");
        result.ExitCode.Should().Be(ExitCodes.Usage, result.All);
        result.All.Should().Contain("the manifest belongs to another export");
        File.ReadAllBytes(folder.GetPath("Catalogs/da.po")).Should().Equal(before);
    }

    [Test]
    public async Task Import_When_TheDeltaHasAnEmptyLanguage_Then_TheManifestsLanguageIsUsed()
    {
        using var folder = CreateCatalogs();
        await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/da.po");
        TranslateFile(folder.GetPath("Catalogs/da.delta.po"), x =>
        {
            x.Translate("Save the current document", "Gem det aktuelle dokument");
            x.HeaderFields.Set("Language", string.Empty);
            x.HeaderFields.Set(DeltaExporter.DeltaOfField, string.Empty);
        });

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "Catalogs/da.delta.po");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Output.Should().Contain("  imported 'Save the current document'");
    }

    [Test]
    public async Task Import_When_TheManifestNamesAFullPath_Then_TheExitCodeIs2AndNothingIsWritten()
    {
        using var folder = CreateCatalogs();
        await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/da.po");
        var manifestPath = folder.GetPath("Catalogs/da.delta.json");
        File.WriteAllText(manifestPath, File.ReadAllText(manifestPath).Replace("\"po\": \"da.po\"", "\"po\": " + System.Text.Json.JsonSerializer.Serialize(folder.GetPath("Catalogs/de.po")), System.StringComparison.Ordinal));
        var before = File.ReadAllBytes(folder.GetPath("Catalogs/de.po"));

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "Catalogs/da.delta.po");

        result.ExitCode.Should().Be(ExitCodes.Usage, result.All);
        result.Error.Should().Contain("with a full path");
        File.ReadAllBytes(folder.GetPath("Catalogs/de.po")).Should().Equal(before);
    }

    [Test]
    public async Task Import_When_ThePoHasCrLfLineEnds_Then_TheyAreKeptAndAReimportChangesNothing()
    {
        using var folder = CreateCatalogs();
        var path = folder.GetPath("Catalogs/da.po");
        File.WriteAllText(path, File.ReadAllText(path).Replace("\n", "\r\n", System.StringComparison.Ordinal));
        await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "export", "--po", "Catalogs/da.po");
        TranslateFile(folder.GetPath("Catalogs/da.delta.po"), x => x.Translate("Save the current document", "Gem det aktuelle dokument"));

        var first = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "Catalogs/da.delta.po");
        var imported = File.ReadAllBytes(path);
        var second = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "import", "Catalogs/da.delta.po");

        first.ExitCode.Should().Be(ExitCodes.Success, first.All);
        var text = File.ReadAllText(path);
        text.Should().Contain("Gem det aktuelle dokument").And.Contain("\r\n");
        text.Replace("\r\n", string.Empty, System.StringComparison.Ordinal).Should().NotContain("\n");
        second.Output.Should().Contain("Unchanged: " + path);
        File.ReadAllBytes(path).Should().Equal(imported);
    }

    private static TempFolder CreateCatalogs()
    {
        var folder = new TempFolder();
        folder.Write("Catalogs/App.pot", "msgid \"\"\nmsgstr \"\"\n\"POT-Creation-Date: 2026-12-19 10:00+0000\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\nmsgid \"Open\"\nmsgstr \"\"\n");
        folder.Write("Catalogs/da.po", DeltaScenario.Text());
        folder.Write("Catalogs/de.po", DeltaScenario.Header.Replace("Language: da", "Language: de", System.StringComparison.Ordinal) + "\nmsgid \"Open\"\nmsgstr \"Öffnen\"\n");
        return folder;
    }

    private static void TranslateFile(string path, System.Action<PoFile> translate)
    {
        var file = PoReader.Read(File.ReadAllText(path, Encoding.UTF8), true);
        translate(file);
        File.WriteAllBytes(path, PoWriter.GetBytes(file));
    }
}
