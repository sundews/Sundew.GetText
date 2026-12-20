// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MergePostProcessorTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Update;

using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Gettext;
using Sundew.GetText.Extractor.Po;
using TUnit.Core;

/// <summary>
/// The post-processing of msgmerge's output (8.2, 8.3) on recorded merges: the length-ratio guard and the placeholder-only rename, only on
/// the fuzzy guesses of this run.
/// </summary>
public class MergePostProcessorTest
{
    private const string Header = "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=UTF-8\\n\"\n\n";

    [Test]
    [Arguments("Open", "Open file", true)]
    [Arguments("Save", "Save all", false)]
    [Arguments("{done} of {total} files", "{done} of {total} files copied in {elapsed}", false)]
    [Arguments("Pause sync", "Last synced {time}", false)]
    public async Task Process_When_AGuessIsNew_Then_TheGuardRemovesItBelowHalfTheLength(string previous, string current, bool removed)
    {
        var before = PoReader.Read(Header + Entry(previous, "X"));
        var merged = PoReader.Read(Header + Fuzzy(previous, current, "X"));

        var changes = MergePostProcessor.Process(before, merged);

        var entry = merged.Find(new PoKey(null, current))!;
        changes.Guarded.Should().Be(removed ? 1 : 0);
        entry.IsFuzzy.Should().Be(!removed);
        entry.Translations.Single().Should().Be(removed ? string.Empty : "X");
        (entry.PreviousId is null).Should().Be(removed);
        await Task.CompletedTask;
    }

    [Test]
    public async Task GetLengthRatio_When_TheRatioIsMeasured_Then_TextElementsCountAndTheSmallerOfSingularAndPluralWins()
    {
        var combining = new PoEntry(null, "Café open", null) { PreviousId = "Café" };
        var plural = new PoEntry(null, "{n} file", "{n} files in the folder") { PreviousId = "{n} file", PreviousIdPlural = "{n} files" };

        MergePostProcessor.GetLengthRatio(combining).Should().BeApproximately(4.0 / 9.0, 1e-9);
        MergePostProcessor.GetLengthRatio(plural).Should().BeApproximately(9.0 / 23.0, 1e-9);
        await Task.CompletedTask;
    }

    [Test]
    public async Task Process_When_TheGuardRemovesAGuess_Then_TheEntryItCameFromIsKeptAsObsoleteInTheOldOrder()
    {
        var before = PoReader.Read(Header + "# note\n#. extracted\n#: a.cs:1\nmsgid \"Open\"\nmsgstr \"Åbn\"\n\n" + Entry("Keep", "Behold") + "\n#~ msgid \"Zeta\"\n#~ msgstr \"Z\"\n");
        var merged = PoReader.Read(Header + Fuzzy("Open", "Open file", "Åbn") + "\n" + Entry("Keep", "Behold") + "\n#~ msgid \"Zeta\"\n#~ msgstr \"Z\"\n");

        var changes = MergePostProcessor.Process(before, merged);

        changes.Should().Be(new MergeChanges(1, 0, 1));
        PoWriter.Write(merged).Should().Be(Header + "msgid \"Open file\"\nmsgstr \"\"\n\n" + Entry("Keep", "Behold") + "\n# note\n#~ msgid \"Open\"\n#~ msgstr \"Åbn\"\n\n#~ msgid \"Zeta\"\n#~ msgstr \"Z\"\n");
        await Task.CompletedTask;
    }

    [Test]
    public async Task Process_When_TheSourceOfARemovedGuessIsStillActive_Then_NothingIsRestored()
    {
        var before = PoReader.Read(Header + Entry("Open file", "Datei öffnen"));
        var merged = PoReader.Read(Header + Fuzzy("Open file", "Open", "Datei öffnen") + "\n" + Entry("Open file", "Datei öffnen"));

        var changes = MergePostProcessor.Process(before, merged);

        changes.Should().Be(new MergeChanges(1, 0, 0));
        merged.Entries.Should().NotContain(x => x.IsObsolete);
        await Task.CompletedTask;
    }

    [Test]
    public async Task Process_When_AFuzzyEntryExistedBefore_Then_ItIsNotTouched()
    {
        // A fuzzy entry the translator already saw, and an obsolete entry msgmerge revived: neither is a guess of this run.
        var before = PoReader.Read(Header + Fuzzy("Open", "Open file", "X") + "\n#, fuzzy\n#~| msgid \"Go\"\n#~ msgid \"Go to the next page\"\n#~ msgstr \"Y\"\n");
        var merged = PoReader.Read(Header + Fuzzy("Open", "Open file", "X") + "\n" + Fuzzy("Go", "Go to the next page", "Y"));

        var changes = MergePostProcessor.Process(before, merged);

        changes.HasChanges.Should().BeFalse();
        merged.Entries.Should().OnlyContain(x => x.IsFuzzy && x.Translations[0].Length > 0);
        await Task.CompletedTask;
    }

    [Test]
    [Arguments("{user} was removed", "{file} was removed", "{user} blev fjernet", "{file} blev fjernet")]
    [Arguments("{0} of {1} files", "{done} of {total} files", "{0} af {1} filer", "{done} af {total} filer")]
    [Arguments("{Done} of {Total} files", "{done} of {total} files", "{Total}: {Done} filer", "{total}: {done} filer")]
    [Arguments("Total {amount,10:N2}", "Total {sum,10:N2}", "I alt {amount,10:N2}", "I alt {sum,10:N2}")]
    public async Task Process_When_OnlyPlaceholderNamesChanged_Then_TheMsgstrIsRenamedAndStaysFuzzy(string previous, string current, string translation, string expected)
    {
        var before = PoReader.Read(Header + Entry(previous, translation, "python-brace-format"));
        var merged = PoReader.Read(Header + Fuzzy(previous, current, translation, "python-brace-format"));

        var changes = MergePostProcessor.Process(before, merged);

        changes.Should().Be(new MergeChanges(0, 1, 0));
        var entry = merged.Find(new PoKey(null, current))!;
        entry.Translations.Single().Should().Be(expected);
        entry.IsFuzzy.Should().BeTrue();
        entry.PreviousId.Should().Be(previous);
        await Task.CompletedTask;
    }

    [Test]
    [Arguments("{from} to {to}", "{to} from {from}", "fra {from} til {to}")]
    [Arguments("{a} and {b}", "{a} and {c} and {d}", "{a} og {b}")]
    [Arguments("{user} was removed now", "{file} was deleted now", "{user} blev fjernet")]
    [Arguments("{0} of {0}", "{done} of {total}", "{0} af {0}")]
    [Arguments("{user} was removed", "{file} was removed", "{user blev fjernet")]
    public async Task Process_When_MoreThanNamesChanged_Then_TheMsgstrIsLeftAsMsgmergeMadeIt(string previous, string current, string translation)
    {
        var before = PoReader.Read(Header + Entry(previous, translation, "python-brace-format"));
        var merged = PoReader.Read(Header + Fuzzy(previous, current, translation, "python-brace-format"));

        var changes = MergePostProcessor.Process(before, merged);

        changes.Renamed.Should().Be(0);
        merged.Find(new PoKey(null, current))!.Translations.Single().Should().Be(translation);
        await Task.CompletedTask;
    }

    [Test]
    public async Task Process_When_APluralIsRenamed_Then_EveryFormIsRenamed()
    {
        var before = PoReader.Read(Header + "#, python-brace-format\nmsgid \"{Count} file\"\nmsgid_plural \"{Count} files\"\nmsgstr[0] \"{Count} fil\"\nmsgstr[1] \"{Count} filer\"\n");
        var merged = PoReader.Read(Header + "#, fuzzy, python-brace-format\n#| msgid \"{Count} file\"\n#| msgid_plural \"{Count} files\"\nmsgid \"{NullableCount} file\"\nmsgid_plural \"{NullableCount} files\"\nmsgstr[0] \"{Count} fil\"\nmsgstr[1] \"{Count} filer\"\n");

        MergePostProcessor.Process(before, merged).Renamed.Should().Be(1);

        merged.Entries.Single().Translations.Should().Equal("{NullableCount} fil", "{NullableCount} filer");
        await Task.CompletedTask;
    }

    [Test]
    public async Task Process_When_TheEntryHasNoPythonBraceFormatFlag_Then_NothingIsRenamed()
    {
        var before = PoReader.Read(Header + Entry("{user} was removed", "{user} blev fjernet"));
        var merged = PoReader.Read(Header + Fuzzy("{user} was removed", "{file} was removed", "{user} blev fjernet"));

        MergePostProcessor.Process(before, merged).HasChanges.Should().BeFalse();
        await Task.CompletedTask;
    }

    private static string Entry(string id, string translation, string? flag = null)
    {
        return (flag is null ? string.Empty : "#, " + flag + "\n") + "msgid \"" + id + "\"\nmsgstr \"" + translation + "\"\n";
    }

    private static string Fuzzy(string previous, string id, string translation, string? flag = null)
    {
        return "#, fuzzy" + (flag is null ? string.Empty : ", " + flag) + "\n#| msgid \"" + previous + "\"\nmsgid \"" + id + "\"\nmsgstr \"" + translation + "\"\n";
    }
}
