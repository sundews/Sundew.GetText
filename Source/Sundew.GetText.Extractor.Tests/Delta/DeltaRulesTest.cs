// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DeltaRulesTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Delta;

using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Delta;
using Sundew.GetText.Extractor.Po;
using TUnit.Core;

/// <summary>
/// The agreed delta rules (spec 9 and 12.4) on in-memory files: what export holds, the hash, untouched entries, the manifest, a code
/// change since export, machine translation, re-import, the header and the manifest checks.
/// </summary>
public class DeltaRulesTest
{
    [Test]
    public async Task Export_When_APoHasTranslatedFuzzyUntranslatedAndObsoleteEntries_Then_OnlyUntranslatedAndFuzzyAreExported()
    {
        var export = DeltaExporter.Export(DeltaScenario.ReadPo(), "da.po")!;

        export.Delta.Entries.Select(x => x.Key.ToString()).Should().Equal(
            "Could not reach the server.", "Save the current document", "{count} file", "Pause sync", "{file} was removed", "toolbar|Close", "Exported {count} rows");
        export.Should().Match<DeltaExport>(x => x.Untranslated == 3 && x.Fuzzy == 4 && x.NewWords == 8 && x.FuzzyWords == 10);
        export.Manifest.Should().Match<DeltaManifest>(x => x.Po == "da.po" && x.Language == "da" && x.PluralCount == 2 && x.PotCreationDate == "2026-12-19 10:00+0000");
        export.Delta.HeaderFields.Get(DeltaExporter.DeltaOfField).Should().Be("da");
        export.Delta.HeaderFields.Get(DeltaExporter.DeltaBaseField).Should().Be("2026-12-19 10:00+0000");
        await Task.CompletedTask;
    }

    [Test]
    public async Task Export_When_AnEntryIsFuzzy_Then_ItKeepsItsPreviousFieldsAndGetsAHashAndAWordDiffPerChangedField()
    {
        var (delta, manifest) = DeltaScenario.Export(DeltaScenario.ReadPo());

        var reached = delta.Get("Could not reach the server.");
        reached.PreviousId.Should().Be("Could not connect to the server.");
        reached.ExtractedComments.Should().Equal("sgx-base: " + manifest.Find(reached.Key)!.Base, "sgx-diff: msgid Could not [-connect to-]{+reach+} the server.");
        delta.Get("Close", "toolbar").ExtractedComments.Skip(1).Should().Equal("sgx-diff: msgctxt [-button-]{+toolbar+}");
        delta.Get("Save the current document").ExtractedComments.Should().ContainSingle().Which.Should().StartWith("sgx-base: ");
        await Task.CompletedTask;
    }

    [Test]
    public async Task Export_When_ASingularBecameAPlural_Then_TheDiffShowsTheAddedMsgIdPlural()
    {
        var po = PoReader.Read(DeltaScenario.Header + "\n#, fuzzy\n#| msgid \"{count} file deleted\"\nmsgid \"{count} file deleted\"\nmsgid_plural \"{count} files deleted\"\nmsgstr[0] \"{count} fil slettet\"\nmsgstr[1] \"{count} fil slettet\"\n");

        var export = DeltaExporter.Export(po, "da.po")!;

        export.Delta.Entries.Single().ExtractedComments.Skip(1).Should().Equal("sgx-diff: msgid_plural {+{count} files deleted+}");
        await Task.CompletedTask;
    }

    [Test]
    public async Task Export_When_EverythingIsTranslated_Then_ThereIsNoDelta()
    {
        var po = PoReader.Read(DeltaScenario.Header + "\nmsgid \"Open\"\nmsgstr \"Åbn\"\n\n#~ msgid \"Old\"\n#~ msgstr \"\"\n");

        DeltaExporter.Export(po, "da.po").Should().BeNull();
        await Task.CompletedTask;
    }

    [Test]
    public async Task Hash_When_ReferencesOrCommentsChange_Then_ItStaysAndWhenTheTranslationChanges_Then_ItChanges()
    {
        var entry = DeltaScenario.ReadPo().Get("Could not reach the server.");
        var hash = DeltaHash.Compute(entry);
        var moved = entry.Clone();
        moved.References[0] = "../Other.cs:99";
        moved.ExtractedComments.Add("TRANSLATORS: a message");
        moved.TranslatorComments.Add("checked");
        var translated = entry.Clone();
        translated.Translations[0] = "Kunne ikke nå serveren.";

        DeltaHash.Compute(moved).Should().Be(hash);
        DeltaHash.Compute(translated).Should().NotBe(hash);
        hash.Should().MatchRegex("^[0-9a-f]{16}$");
        await Task.CompletedTask;
    }

    [Test]
    public async Task Hash_When_AnEntryIsNormalizedAsGettextWritesIt_Then_ItStays()
    {
        var empty = new PoEntry(null, "Save", null) { PreviousId = "Sav" };
        empty.Translations.Add(string.Empty);
        var flagged = empty.Clone();
        flagged.SetFuzzy(true);
        var translated = new PoEntry(null, "Save", null) { PreviousId = "Sav" };
        translated.Translations.Add("Gem");
        var clean = new PoEntry(null, "Save", null);
        clean.Translations.Add("Gem");

        DeltaHash.Compute(flagged).Should().Be(DeltaHash.Compute(empty));
        DeltaHash.Compute(translated).Should().Be(DeltaHash.Compute(clean));
        await Task.CompletedTask;
    }

    [Test]
    public async Task UntouchedEntries_When_AColleagueChangedThemSinceExport_Then_TheyAreSkippedWithoutConflict()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("Save the current document", "Gem det aktuelle dokument");
        po.Get("Could not reach the server.").Translations[0] = "Serveren kunne ikke nås.";
        po.Get("Exported {count} rows").Translations[0] = "Eksporterede {count} rækker";

        var (result, import) = DeltaScenario.Import(po, delta, manifest);

        import.Entries.Should().NotContain(x => x.IsProblem);
        import.Entries.Where(x => x.Outcome != ImportOutcome.Skipped).Select(x => x.Key.Id).Should().Equal("Save the current document");
        result.Get("Could not reach the server.").Translations[0].Should().Be("Serveren kunne ikke nås.");
        await Task.CompletedTask;
    }

    [Test]
    public async Task Conflict_When_TheTargetChangedSinceExportAndTheTranslatorEditedIt_Then_TheTargetIsKept()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("Could not reach the server.", "Kunne ikke nå serveren.");
        po.Get("Could not reach the server.").Translations[0] = "Serveren kunne ikke nås.";

        var (result, import) = DeltaScenario.Import(po, delta, manifest);

        import.Of("Could not reach the server.").Should().Match<ImportedEntry>(x => x.Outcome == ImportOutcome.Conflict && x.IsProblem);
        import.Of("Could not reach the server.").Note.Should().Be("da.po changed since export: now \"Serveren kunne ikke nås.\" (fuzzy), delta \"Kunne ikke nå serveren.\"");
        result.Get("Could not reach the server.").Translations[0].Should().Be("Serveren kunne ikke nås.");
        await Task.CompletedTask;
    }

    [Test]
    public async Task ManifestDrivesImport_When_TheCommentsAreStripped_Then_UntouchedEntriesAreStillRecognized()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("Save the current document", "Gem det aktuelle dokument").StripExtractedComments();
        po.Get("Could not reach the server.").Translations[0] = "Serveren kunne ikke nås.";

        var (_, import) = DeltaScenario.Import(po, delta, manifest);

        import.Entries.Where(x => x.Outcome != ImportOutcome.Skipped).Select(x => (x.Key.Id, x.Outcome)).Should().Equal(("Save the current document", ImportOutcome.Imported));
        await Task.CompletedTask;
    }

    [Test]
    public async Task ManifestDrivesImport_When_TheManifestBelongsToAnotherExport_Then_TheDeltaIsRefused()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);

        var (_, otherDate) = DeltaScenario.Import(po, delta, manifest with { PotCreationDate = "2026-12-20 10:00+0000" });
        var (_, otherPo) = DeltaScenario.Import(po, delta, manifest with { Po = "../de/da.po" });
        var (_, otherFile) = DeltaScenario.Import(po, delta, manifest with { Po = "App.po" });

        otherDate.Refusal.Should().StartWith("the manifest belongs to another export");
        otherPo.IsRefused.Should().BeFalse();
        otherFile.Refusal.Should().Be("the manifest names App.po, not da.po");
        await Task.CompletedTask;
    }

    [Test]
    public async Task ManifestDrivesImport_When_AnEntrysSgxBaseDiffersFromTheManifest_Then_ItIsRejected()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        var entry = delta.Translate("Save the current document", "Gem").Get("Save the current document");
        entry.ExtractedComments[0] = "sgx-base: 0123456789abcdef";

        var (_, import) = DeltaScenario.Import(po, delta, manifest);

        import.Of("Save the current document").Should().Match<ImportedEntry>(x => x.Outcome == ImportOutcome.Rejected && x.Note == "its sgx-base comment is not the exported entry's (was the comment copied from another entry, or the msgid edited?)");
        await Task.CompletedTask;
    }

    [Test]
    public async Task CodeChangedSinceExport_When_AnEntryWasRemovedOrReworded_Then_ItIsRejectedAndOthersAreImported()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("Save the current document", "Gem det aktuelle dokument").Translate("Could not reach the server.", "Kunne ikke nå serveren.").Translate("Exported {count} rows", "Eksporterede {count} rækker");
        po.Get("Save the current document").IsObsolete = true;
        po.Get("Could not reach the server.").Id = "Could not reach the server in time.";

        var (result, import) = DeltaScenario.Import(po, delta, manifest);

        import.Of("Save the current document").Should().Match<ImportedEntry>(x => x.Outcome == ImportOutcome.Rejected && x.Note == "it is no longer in da.po (the source changed since export); translation not kept there");
        import.Of("Could not reach the server.").Outcome.Should().Be(ImportOutcome.Rejected);
        import.Of("Exported {count} rows").Outcome.Should().Be(ImportOutcome.Imported);
        result.Get("Could not reach the server in time.").Translations[0].Should().Be("Kunne ikke oprette forbindelse til serveren.");
        await Task.CompletedTask;
    }

    [Test]
    public async Task CodeChangedSinceExport_When_TheMsgIdPluralChanged_Then_ItIsRejected()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("{count} file", "{count} fil", "{count} filer");
        po.Get("{count} file").IdPlural = "{count} files found";

        var (_, import) = DeltaScenario.Import(po, delta, manifest);

        import.Of("{count} file").Should().Match<ImportedEntry>(x => x.Outcome == ImportOutcome.Rejected && x.Note == "its msgid_plural differs from da.po's");
        await Task.CompletedTask;
    }

    [Test]
    public async Task MachineTranslatedStaysFuzzy_When_TheOptionIsGiven_Then_EveryImportedEntryIsFuzzy()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("Save the current document", "Gem det aktuelle dokument").Translate("Could not reach the server.", "Kunne ikke nå serveren.");

        var (result, import) = DeltaScenario.Import(po, delta, manifest, true);

        import.Entries.Where(x => x.Outcome != ImportOutcome.Skipped).Should().OnlyContain(x => x.Outcome == ImportOutcome.ImportedFuzzy && x.Note == "machine-translated" && !x.IsProblem);
        result.Get("Save the current document").Should().Match<PoEntry>(x => x.IsFuzzy && x.PreviousId == null);
        result.Get("Could not reach the server.").Should().Match<PoEntry>(x => x.IsFuzzy && x.PreviousId == "Could not connect to the server." && x.Translations[0] == "Kunne ikke nå serveren.");
        await Task.CompletedTask;
    }

    [Test]
    public async Task MachineTranslatedStaysFuzzy_When_TheDeltaHeaderSaysSo_Then_EveryImportedEntryIsFuzzy()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("Save the current document", "Gem det aktuelle dokument").HeaderFields.Set(DeltaExporter.MachineTranslatedField, "yes");

        var (result, import) = DeltaScenario.Import(po, delta, manifest);

        import.Of("Save the current document").Outcome.Should().Be(ImportOutcome.ImportedFuzzy);
        result.Get("Save the current document").IsFuzzy.Should().BeTrue();
        await Task.CompletedTask;
    }

    [Test]
    public async Task StillFuzzy_When_TheTranslatorEditsButLeavesTheEntryFuzzy_Then_ItIsImportedFuzzy()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate(null, "Could not reach the server.", true, "Kunne ikke nå serveren.");

        var (result, import) = DeltaScenario.Import(po, delta, manifest);

        import.Of("Could not reach the server.").Should().Match<ImportedEntry>(x => x.Outcome == ImportOutcome.ImportedFuzzy && x.Note == "still fuzzy in the delta" && !x.IsProblem);
        result.Get("Could not reach the server.").Should().Match<PoEntry>(x => x.IsFuzzy && x.PreviousId == "Could not connect to the server." && x.Translations[0] == "Kunne ikke nå serveren.");
        await Task.CompletedTask;
    }

    [Test]
    public async Task ReimportIsANoOp_When_TheSameDeltaIsImportedTwice_Then_TheSecondChangesNothingAndHasNoProblem()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("Save the current document", "Gem det aktuelle dokument").Translate("{count} file", string.Empty, "{count} filer").Translate("toolbar", "Close", false, string.Empty);
        delta.Translate(null, "Could not reach the server.", true, "Kunne ikke nå serveren.");
        var (once, first) = DeltaScenario.Import(po, delta, manifest);

        var (twice, second) = DeltaScenario.Import(once, delta, manifest);

        first.HasProblems.Should().BeTrue();
        second.HasProblems.Should().BeFalse();
        second.Entries.Where(x => x.Outcome != ImportOutcome.Skipped).Should().OnlyContain(x => x.Outcome == ImportOutcome.Same);
        second.Entries.Count(x => x.Outcome == ImportOutcome.Same).Should().Be(4);
        PoWriter.Write(twice).Should().Be(PoWriter.Write(once));
        await Task.CompletedTask;
    }

    [Test]
    [Arguments("2026-12-20 09:00+0100", true)]
    [Arguments("2026-12-19 10:00+0000", false)]
    [Arguments("2026-12-19 10:30+0100", false)]
    [Arguments("YEAR-MO-DA HO:MI+ZONE", false)]
    public async Task Header_When_SomethingIsImported_Then_TheTranslatorFieldsAreTakenOnlyFromANewerDelta(string revisionDate, bool taken)
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("Save the current document", "Gem det aktuelle dokument");
        delta.HeaderFields.Set("PO-Revision-Date", revisionDate);
        delta.HeaderFields.Set("Last-Translator", "Translator <translator@example.com>");

        var (result, import) = DeltaScenario.Import(po, delta, manifest);

        import.HeaderChanged.Should().Be(taken);
        result.HeaderFields.Get("Last-Translator").Should().Be(taken ? "Translator <translator@example.com>" : "Base <base@example.com>");
        result.HeaderFields.Get(DeltaExporter.DeltaOfField).Should().BeNull();
        await Task.CompletedTask;
    }

    [Test]
    public async Task TranslatorComments_When_TheDeltaHasThem_Then_TheyReplaceTheTargetsAndExtractedCommentsStay()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("Save the current document", "Gem det aktuelle dokument").Get("Save the current document").TranslatorComments.Add("Checked with the style guide");

        var (result, _) = DeltaScenario.Import(po, delta, manifest);

        result.Get("Save the current document").Should().Match<PoEntry>(x => x.TranslatorComments.Single() == "Checked with the style guide" && x.ExtractedComments.Count == 0 && x.References.Single() == "../Main.cs:3");
        await Task.CompletedTask;
    }
}
