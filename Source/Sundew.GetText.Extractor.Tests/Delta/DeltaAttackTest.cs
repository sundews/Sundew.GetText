// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DeltaAttackTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Delta;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Delta;
using Sundew.GetText.Extractor.Gettext;
using Sundew.GetText.Extractor.Po;
using TUnit.Core;

/// <summary>
/// The eight attacks that broke the delta prototype (delta-result.txt, "verify") [plan: "Those cases become tests"]: two deltas from one
/// base, the plural form count, a wrong language, partly filled plurals, false friends, stripped comments, placeholder renames, and edits
/// under an edited msgid.
/// </summary>
public class DeltaAttackTest
{
    [Test]
    public async Task TwoDeltasFromOneBase_When_TheEditsAreDisjoint_Then_EitherOrderGivesNoConflictAndTheSameFile()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        var d1 = DeltaScenario.Reread(delta).Translate("Save the current document", "Gem det aktuelle dokument").Translate("Could not reach the server.", "Kunne ikke nå serveren.");
        var d2 = DeltaScenario.Reread(delta).Translate("Exported {count} rows", "Eksporterede {count} rækker").Translate("{count} file", "{count} fil", "{count} filer");

        var (a, resultsA) = ImportInOrder(po, (d1, manifest), (d2, manifest));
        var (b, resultsB) = ImportInOrder(po, (d2, manifest), (d1, manifest));

        resultsA.Concat(resultsB).SelectMany(x => x.Entries).Should().NotContain(x => x.IsProblem);
        resultsA.Concat(resultsB).SelectMany(x => x.Entries).Count(x => x.Outcome == ImportOutcome.Imported).Should().Be(8);
        PoWriter.Write(a).Should().Be(PoWriter.Write(b));
        a.Get("Could not reach the server.").Should().Match<PoEntry>(x => !x.IsFuzzy && x.PreviousId == null && x.Translations[0] == "Kunne ikke nå serveren.");
        a.Get("{count} file").Translations.Should().Equal("{count} fil", "{count} filer");
        await Task.CompletedTask;
    }

    [Test]
    public async Task TwoDeltasFromOneBase_When_BothEditOneEntry_Then_ExactlyOneConflictInEitherOrder()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        var d3 = DeltaScenario.Reread(delta).Translate("Save the current document", "Gem det aktuelle dokument").Translate("Exported {count} rows", "Eksporterede {count} rækker");
        var d4 = DeltaScenario.Reread(delta).Translate("Save the current document", "Gem dette dokument");

        var (a, resultsA) = ImportInOrder(po, (d3, manifest), (d4, manifest));
        var (b, resultsB) = ImportInOrder(po, (d4, manifest), (d3, manifest));

        resultsA.SelectMany(x => x.Entries).Where(x => x.Outcome == ImportOutcome.Conflict).Should().ContainSingle().Which.Key.Id.Should().Be("Save the current document");
        resultsB.SelectMany(x => x.Entries).Where(x => x.Outcome == ImportOutcome.Conflict).Should().ContainSingle().Which.Key.Id.Should().Be("Save the current document");
        resultsA[1].Of("Save the current document").Note.Should().Contain("now \"Gem det aktuelle dokument\"").And.Contain("delta \"Gem dette dokument\"");
        a.Get("Save the current document").Translations.Single().Should().Be("Gem det aktuelle dokument");
        b.Get("Save the current document").Translations.Single().Should().Be("Gem dette dokument");
        a.Get("Exported {count} rows").Translations.Single().Should().Be("Eksporterede {count} rækker");
        await Task.CompletedTask;
    }

    [Test]
    public async Task TwoDeltasFromOneBase_When_BothMakeTheSameEdit_Then_TheSecondIsSame()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        var d1 = DeltaScenario.Reread(delta).Translate("Save the current document", "Gem det aktuelle dokument");
        var d2 = DeltaScenario.Reread(delta).Translate("Save the current document", "Gem det aktuelle dokument");

        var (_, results) = ImportInOrder(po, (d1, manifest), (d2, manifest));

        results[0].Of("Save the current document").Outcome.Should().Be(ImportOutcome.Imported);
        results[1].Of("Save the current document").Outcome.Should().Be(ImportOutcome.Same);
        results.SelectMany(x => x.Entries).Should().NotContain(x => x.IsProblem);
        await Task.CompletedTask;
    }

    [Test]
    public async Task PluralFormCount_When_OneFormIsGiven_Then_ItIsPaddedAndImportedFuzzyWithAProblem()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("{count} file", "{count} fil");

        var (result, import) = DeltaScenario.Import(po, delta, manifest);

        import.Of("{count} file").Should().Match<ImportedEntry>(x => x.Outcome == ImportOutcome.ImportedFuzzy && x.IsProblem);
        import.Of("{count} file").Problems.Should().Contain("1 of 2 plural forms");
        result.Get("{count} file").Should().Match<PoEntry>(x => x.IsFuzzy && x.Translations.Count == 2 && x.Translations[0] == "{count} fil" && x.Translations[1] == string.Empty);
        await Task.CompletedTask;
    }

    [Test]
    public async Task PluralFormCount_When_MoreFormsThanNPluralsAreGiven_Then_TheEntryIsRejected()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("{count} file", "{count} fil", "{count} filer", "{count} filerne");

        var (result, import) = DeltaScenario.Import(po, delta, manifest);

        import.Of("{count} file").Should().Match<ImportedEntry>(x => x.Outcome == ImportOutcome.Rejected && x.Note == "3 forms, da.po has 2");
        import.Of("{count} file").Rejected!.Translations.Should().HaveCount(3);
        result.Get("{count} file").Translations.Should().Equal(string.Empty, string.Empty);
        await Task.CompletedTask;
    }

    [Test]
    public async Task PluralFormCount_When_PluralFormsChangedSinceExport_Then_PluralsAreImportedFuzzyWithAProblem()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("{count} file", "{count} fil", "{count} filer").Translate("Save the current document", "Gem det aktuelle dokument");
        po.HeaderFields.Set("Plural-Forms", "nplurals=3; plural=(n==1 ? 0 : n==2 ? 1 : 2);");

        var (result, import) = DeltaScenario.Import(po, delta, manifest);

        import.Of("{count} file").Outcome.Should().Be(ImportOutcome.ImportedFuzzy);
        import.Of("{count} file").Problems.Should().Contain(x => x.StartsWith("Plural-Forms changed since export", System.StringComparison.Ordinal)).And.Contain("2 of 3 plural forms");
        result.Get("{count} file").Should().Match<PoEntry>(x => x.IsFuzzy && x.Translations.Count == 3);
        import.Of("Save the current document").Outcome.Should().Be(ImportOutcome.Imported);
        await Task.CompletedTask;
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task WrongLanguage_When_ADeltaForGermanIsImportedIntoDanish_Then_ItIsRefusedAndNothingChanges(bool withManifest)
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("Save the current document", "Speichere das aktuelle Dokument");
        delta.HeaderFields.Set("Language", "de");
        delta.HeaderFields.Set(DeltaExporter.DeltaOfField, "de");
        var before = PoWriter.Write(po);

        var (result, import) = DeltaScenario.Import(po, delta, withManifest ? manifest with { Language = "de" } : null);

        import.IsRefused.Should().BeTrue();
        import.Refusal.Should().Be("the delta is for language 'de', da.po is 'da'");
        PoWriter.Write(result).Should().Be(before);
        await Task.CompletedTask;
    }

    [Test]
    public async Task WrongLanguage_When_OnlyTheManifestNamesAnotherLanguage_Then_ItIsRefused()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);

        var (_, import) = DeltaScenario.Import(po, delta, manifest with { Language = "de" });

        import.Refusal.Should().Be("the manifest is for language 'de', da.po is 'da'");
        await Task.CompletedTask;
    }

    [Test]
    public async Task PartlyFilledPlurals_When_OnlyMsgstr0IsFilled_Then_ItIsImportedFuzzyWithAProblem()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("{count} file", "{count} fil", string.Empty);

        var (result, import) = DeltaScenario.Import(po, delta, manifest);

        import.Of("{count} file").Should().Match<ImportedEntry>(x => x.Outcome == ImportOutcome.ImportedFuzzy && x.Problems.Contains("msgstr[1] is empty"));
        result.Get("{count} file").Should().Match<PoEntry>(x => x.IsFuzzy && x.Translations[0] == "{count} fil");
        await Task.CompletedTask;
    }

    [Test]
    public async Task PartlyFilledPlurals_When_Msgstr0IsEmpty_Then_ItIsImportedAsPartialAndNotDropped()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("{count} file", string.Empty, "{count} filer");

        var (result, import) = DeltaScenario.Import(po, delta, manifest);

        import.Of("{count} file").Should().Match<ImportedEntry>(x => x.Outcome == ImportOutcome.Partial && x.IsProblem && x.Problems.Contains("msgstr[0] is empty"));
        result.Get("{count} file").Translations.Should().Equal(string.Empty, "{count} filer");
        PoWriter.Write(result).Should().Contain("msgstr[0] \"\"\nmsgstr[1] \"{count} filer\"");
        await Task.CompletedTask;
    }

    [Test]
    public async Task PartlyFilledPlurals_When_TheTranslatorEmptiesAFuzzySuggestion_Then_TheGuessIsRemoved()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("Pause sync", string.Empty);

        var (result, import) = DeltaScenario.Import(po, delta, manifest);

        import.Of("Pause sync").Outcome.Should().Be(ImportOutcome.Cleared);
        import.Of("Pause sync").IsProblem.Should().BeFalse();
        result.Get("Pause sync").Should().Match<PoEntry>(x => !x.IsFuzzy && x.PreviousId == null && x.Translations.Single() == string.Empty);
        await Task.CompletedTask;
    }

    [Test]
    public async Task FalseFriends_When_TheTranslatorConfirmsAGuessWithAPlaceholderTheMsgIdLacks_Then_ItStaysFuzzyWithAProblem()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("Pause sync", "Senest synkroniseret {time}");

        var (result, import) = DeltaScenario.Import(po, delta, manifest);
        var (_, again) = DeltaScenario.Import(result, delta, manifest);

        import.Of("Pause sync").Should().Match<ImportedEntry>(x => x.Outcome == ImportOutcome.ImportedFuzzy && x.IsProblem && !x.IsChange);
        import.Of("Pause sync").Problems.Should().Equal("msgstr has {time}, but the msgid has no such placeholder");
        result.Get("Pause sync").Should().Match<PoEntry>(x => x.IsFuzzy && x.PreviousId == "Last synced {time}");
        PoWriter.Write(result).Should().Be(PoWriter.Write(po));
        again.Of("Pause sync").IsProblem.Should().BeTrue();
        await Task.CompletedTask;
    }

    [Test]
    public async Task FalseFriends_When_TheTranslatorReplacesTheGuess_Then_ItIsImported()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("Pause sync", "Sæt synkronisering på pause");

        var (result, import) = DeltaScenario.Import(po, delta, manifest);

        import.Of("Pause sync").Outcome.Should().Be(ImportOutcome.Imported);
        result.Get("Pause sync").Should().Match<PoEntry>(x => !x.IsFuzzy && x.PreviousId == null);
        await Task.CompletedTask;
    }

    [Test]
    public async Task StrippedComments_When_TheManifestIsThere_Then_TheResultEqualsTheUnstrippedRun()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        Translate(delta);
        var stripped = DeltaScenario.Reread(delta).StripExtractedComments();

        var (full, fullResult) = DeltaScenario.Import(po, delta, manifest);
        var (bare, bareResult) = DeltaScenario.Import(po, stripped, manifest);

        PoWriter.Write(bare).Should().Be(PoWriter.Write(full));
        bareResult.Entries.Select(x => (x.Key, x.Outcome)).Should().Equal(fullResult.Entries.Select(x => (x.Key, x.Outcome)));
        fullResult.Of("Close", "toolbar").Outcome.Should().Be(ImportOutcome.Skipped);
        await Task.CompletedTask;
    }

    [Test]
    public async Task StrippedComments_When_TheManifestIsMissingToo_Then_OnlyEmptyTargetsAreFilled()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, _) = DeltaScenario.Export(po);
        Translate(delta);
        delta.StripExtractedComments();

        var (result, import) = DeltaScenario.Import(po, delta, null);

        import.Of("Save the current document").Outcome.Should().Be(ImportOutcome.Imported);
        import.Of("{count} file").Outcome.Should().Be(ImportOutcome.Imported);
        import.Of("Could not reach the server.").Outcome.Should().Be(ImportOutcome.Conflict);
        import.Of("Close", "toolbar").Outcome.Should().Be(ImportOutcome.Same);
        result.Get("Could not reach the server.").Should().Match<PoEntry>(x => x.IsFuzzy && x.Translations[0] == "Kunne ikke oprette forbindelse til serveren.");
        await Task.CompletedTask;
    }

    [Test]
    [Arguments(true, true, nameof(ImportOutcome.Rejected))]
    [Arguments(false, true, nameof(ImportOutcome.Conflict))]
    [Arguments(true, false, nameof(ImportOutcome.Rejected))]
    [Arguments(false, false, nameof(ImportOutcome.Conflict))]
    public async Task StrippedComments_When_AMsgIdIsEditedToAnotherEntrysKey_Then_TheTranslationIsNeverImported(bool withManifest, bool withComments, string expected)
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("Save the current document", "Gem").Entries.Single(x => x.Id == "Save the current document").Id = "Open";
        if (!withComments)
        {
            delta.StripExtractedComments();
        }

        var (result, import) = DeltaScenario.Import(po, delta, withManifest ? manifest : null);

        import.Of("Open").Outcome.ToString().Should().Be(expected);
        result.Get("Open").Translations.Single().Should().Be("Åbn");
        result.Get("Save the current document").Translations.Single().Should().BeEmpty();
        await Task.CompletedTask;
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task StrippedComments_When_AMsgIdIsEditedToTheKeyOfAnotherDeltaEntry_Then_BothAreRejected(bool withManifest)
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("Save the current document", "Gem").Entries.Single(x => x.Id == "Save the current document").Id = "Exported {count} rows";
        delta.StripExtractedComments();

        var (result, import) = DeltaScenario.Import(po, delta, withManifest ? manifest : null);

        import.Entries.Where(x => x.Key.Id == "Exported {count} rows").Should().HaveCount(2).And.OnlyContain(x => x.Outcome == ImportOutcome.Rejected);
        result.Get("Exported {count} rows").Translations.Single().Should().BeEmpty();
        await Task.CompletedTask;
    }

    [Test]
    public async Task PlaceholderRenames_When_UpdateCarriesARenameOver_Then_ItStaysFuzzyAndTheDeltaShowsTheDiff()
    {
        var before = PoReader.Read(DeltaScenario.Header + "\n#, python-brace-format\nmsgid \"{user} was removed\"\nmsgstr \"Brugeren {user} blev fjernet\"\n");
        var merged = PoReader.Read(DeltaScenario.Header + "\n#, fuzzy, python-brace-format\n#| msgid \"{user} was removed\"\nmsgid \"{file} was removed\"\nmsgstr \"Brugeren {user} blev fjernet\"\n");

        var changes = MergePostProcessor.Process(before, merged);
        var (delta, _) = DeltaScenario.Export(merged);

        changes.Renamed.Should().Be(1);
        merged.Get("{file} was removed").Should().Match<PoEntry>(x => x.IsFuzzy && x.Translations[0] == "Brugeren {file} blev fjernet" && x.PreviousId == "{user} was removed");
        delta.Get("{file} was removed").ExtractedComments.Should().Contain("sgx-diff: msgid [-{user}-]{+{file}+} was removed");
        await Task.CompletedTask;
    }

    [Test]
    public async Task PlaceholderRenames_When_TheTranslatorKeepsTheOldName_Then_TheCheckKeepsItFuzzy()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("{file} was removed", "Brugeren {user} blev fjernet");

        var (result, import) = DeltaScenario.Import(po, delta, manifest);

        import.Of("{file} was removed").Should().Match<ImportedEntry>(x => x.Outcome == ImportOutcome.ImportedFuzzy && x.IsProblem);
        import.Of("{file} was removed").Problems.Should().Equal("msgstr has {user}, which the msgid does not have", "msgstr lacks {file}");
        result.Get("{file} was removed").Should().Match<PoEntry>(x => x.IsFuzzy && x.Translations[0] == "Brugeren {user} blev fjernet");
        await Task.CompletedTask;
    }

    [Test]
    public async Task PlaceholderRenames_When_TheTranslatorConfirmsTheRewrittenNames_Then_ItIsImported()
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        delta.Translate("{file} was removed", "Filen {file} blev fjernet");

        var (result, import) = DeltaScenario.Import(po, delta, manifest);

        import.Of("{file} was removed").Outcome.Should().Be(ImportOutcome.Imported);
        result.Get("{file} was removed").IsFuzzy.Should().BeFalse();
        await Task.CompletedTask;
    }

    [Test]
    [Arguments(true, true)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    public async Task EditsUnderEditedMsgid_When_MsgIdAndMsgStrAreEditedAndTheEntryIsStillFuzzy_Then_ItIsRejectedWithItsText(bool withManifest, bool withComments)
    {
        var po = DeltaScenario.ReadPo();
        var (delta, manifest) = DeltaScenario.Export(po);
        var entry = delta.Translate(null, "Could not reach the server.", true, "Kunne ikke nå serveren!").Entries.Single(x => x.Id == "Could not reach the server.");
        entry.Id = "Could not reach the server!";
        if (!withComments)
        {
            delta.StripExtractedComments();
        }

        var (result, import) = DeltaScenario.Import(po, delta, withManifest ? manifest : null);

        var rejected = import.Of("Could not reach the server!");
        rejected.Outcome.Should().Be(ImportOutcome.Rejected);
        rejected.Rejected!.Translations.Single().Should().Be("Kunne ikke nå serveren!");
        rejected.Rejected.TranslatorComments[0].Should().StartWith("sgx: rejected: ");
        result.Get("Could not reach the server.").Translations.Single().Should().Be("Kunne ikke oprette forbindelse til serveren.");
        await Task.CompletedTask;
    }

    private static void Translate(PoFile delta)
    {
        delta.Translate("Save the current document", "Gem det aktuelle dokument")
            .Translate("{count} file", "{count} fil", "{count} filer")
            .Translate("Could not reach the server.", "Kunne ikke nå serveren.");
    }

    private static (PoFile Po, List<DeltaImportResult> Results) ImportInOrder(PoFile po, params (PoFile Delta, DeltaManifest Manifest)[] deltas)
    {
        var target = PoReader.Read(PoWriter.Write(po));
        var results = new List<DeltaImportResult>();
        foreach (var (delta, manifest) in deltas)
        {
            results.Add(DeltaImporter.Import(target, "da.po", DeltaScenario.Reread(delta), manifest, false));
        }

        return (target, results);
    }
}
