// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DeltaToolsTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Delta;

using System;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Delta;
using Sundew.GetText.Extractor.Po;
using TUnit.Core;

/// <summary>
/// The parts of the delta commands: the word diff, the word count, the plural expression and the placeholder check, whose cases are the
/// ones probed with msgfmt 1.0.
/// </summary>
public class DeltaToolsTest
{
    [Test]
    [Arguments("Could not connect to the server.", "Could not reach the server.", "Could not [-connect to-]{+reach+} the server.")]
    [Arguments("button", "toolbar", "[-button-]{+toolbar+}")]
    [Arguments("", "{count} files deleted", "{+{count} files deleted+}")]
    [Arguments("{user} was removed", "{file} was removed", "[-{user}-]{+{file}+} was removed")]
    [Arguments("Save the document", "Save the current document", "Save the {+current+} document")]
    [Arguments("Delete the file now", "Delete the file", "Delete the file [-now-]")]
    [Arguments("Line one\nLine two", "Line one\nLine 2", "Line one\\nLine [-two-]{+2+}")]
    [Arguments("Pause sync", "Pause sync", "Pause sync")]
    [Arguments("Sync paused.", "Sync paused!", "Sync paused[-.-]{+!+}")]
    public async Task WordDiff_When_TwoTextsAreCompared_Then_TheChangesAreMarkedLikeGitWordDiff(string before, string after, string expected)
    {
        WordDiff.Compute(before, after).Should().Be(expected);
        await Task.CompletedTask;
    }

    [Test]
    [Arguments("Save the current document", 4)]
    [Arguments("Exported {count} rows", 2)]
    [Arguments("Could not reach the server.", 5)]
    [Arguments("Gem {{literal}} nu", 3)]
    [Arguments("", 0)]
    public async Task CountWords_When_ATextIsCounted_Then_PlaceholdersAndPunctuationAreNotWords(string text, int expected)
    {
        WordDiff.CountWords(text).Should().Be(expected);
        await Task.CompletedTask;
    }

    [Test]
    [Arguments("nplurals=2; plural=(n != 1);", 2, "False,True")]
    [Arguments("nplurals=2; plural=(n > 1);", 2, "False,True")]
    [Arguments("nplurals=1; plural=0;", 1, "True")]
    [Arguments("nplurals=2; plural=(n>=1 && n<=4) ? 0 : 1;", 2, "False,True")]
    [Arguments("nplurals=2; plural=(n>=1 && n<=5) ? 0 : 1;", 2, "True,True")]
    [Arguments("nplurals=3; plural=(n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2);", 3, "True,True,True")]
    [Arguments("nplurals=3; plural=(n==1 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2);", 3, "False,True,True")]
    [Arguments("nplurals=2; plural=(n !! 1);", 2, "True,True")]
    [Arguments("nplurals=2; plural=(n!=0 && 10%n==0 ? 0 : 1);", 2, "False,True")]
    [Arguments("nplurals=2; plural=n%0;", 2, "True,True")]
    [Arguments("nplurals=2; plural=n==1 ? -1 : 1;", 2, "True,True")]
    [Arguments("nplurals=2; plural=(n != 1) + 1;", 2, "True,True")]
    [Arguments("nplurals=2; plural=(n == 99999999999999999999);", 2, "True,True")]
    [Arguments("nplurals=2;", 2, "True,True")]
    [Arguments(null, 2, "True,True")]
    public async Task PluralExpression_When_FormsAreUsedForFewOrManyValues_Then_OnlyFormsUsedMoreThanFourTimesAreStrict(string? pluralForms, int count, string expected)
    {
        string.Join(",", PluralExpression.GetStrictForms(pluralForms, count)).Should().Be(expected);
        await Task.CompletedTask;
    }

    [Test]
    [Arguments("python-brace-format", "{n} file", "{n} files", "én fil|{n} filer", "")]
    [Arguments("python-brace-format", "{n} file", "{n} files", "{n} fil|filer", "msgstr[1] lacks {n}")]
    [Arguments("python-brace-format", "One file", "{n} files", "{n} fil|{n} filer", "")]
    [Arguments("python-brace-format", "{n} file", "{n} files", "{n} fil {x}|{n} filer", "msgstr[0] has {x}, which the msgid does not have")]
    [Arguments("python-brace-format", "One file in {folder}", "{n} files", "En fil i {folder}|{n} filer", "msgstr[0] has {folder}, which the msgid does not have")]
    [Arguments("python-brace-format", "Hello {name}", null, "Hej", "msgstr lacks {name}")]
    [Arguments("python-brace-format", "Hello {name}", null, "Hej {name} {name}", "")]
    [Arguments("python-brace-format", "Hello {name}", null, "Hej {name", "msgstr is not a valid Python brace format for msgfmt -c (an unmatched brace or an invalid name)")]
    [Arguments("python-brace-format", "Total: {count}", null, "I alt: {count:N0}", "")]
    [Arguments("python-brace-format", "Total: {count}", null, "I alt: {count,12:#,##0.0%}", "")]
    [Arguments("python-brace-format", "Total: {count}", null, "I alt: {antal:N0}", "msgstr has {antal}, which the msgid does not have; msgstr lacks {count}")]
    [Arguments("python-brace-format", "Total: {count}", null, "I alt: {count!r:N0}", "msgstr is not a valid Python brace format for msgfmt -c (an unmatched brace or an invalid name)")]
    [Arguments("python-brace-format", "Total: {count}", null, "I alt: {count:.2f}", "msgstr: the format '.2f' of {count} looks like Python's, which .NET shows as text; write a .NET format, such as N2, or {count} for the format of the source text")]
    [Arguments("python-brace-format", "Total: {count}", null, "I alt: {count,x}", "msgstr: the width 'x' of {count} is not a number, so the width and the format of the source text are used")]
    [Arguments("python-brace-format", "{n} file", "{n} files", "{n:N1} fil|{n:N2} filer", "")]
    [Arguments("python-brace-format", "Total: {count}", null, "I alt: {count:>5}", "msgstr: the format '>5' of {count} looks like Python's, which .NET shows as text; write a .NET format, such as N2, or {count} for the format of the source text")]
    [Arguments("python-brace-format", "{n} file\n", "{n} files\n", "{n} fil\n|{n} filer", "msgstr[1] does not end with \\n as the msgid does")]
    [Arguments(null, "Line\n", null, "Linje", "msgstr does not end with \\n as the msgid does")]
    [Arguments(null, "\nLine", null, "Linje", "msgstr does not begin with \\n as the msgid does")]
    [Arguments(null, "Line", null, "\nLinje\n", "msgstr begins with \\n, the msgid does not; msgstr ends with \\n, the msgid does not")]
    [Arguments("python-brace-format", "Hello {user.Name}", null, "Hej {user.Email}", "msgstr has {user.Email}, which the msgid does not have; msgstr lacks {user.Name}")]
    [Arguments("csharp-format", "{0} and {1}", null, "{0}", "msgstr uses 1 arguments, the msgid 2")]
    [Arguments("csharp-format", "{0} and {1}", null, "{1} og {0} og {1}", "")]
    [Arguments("csharp-format", "{0:N2} of {1}", "{0:N2} of {1}s", "{1}|{0} af {1}", "")]
    [Arguments("csharp-format", "Balance: {0:N2}", null, "Saldo: {1:N2}", "msgstr uses 2 arguments, the msgid 1")]
    [Arguments("csharp-format", "Balance: {0:N2}", null, "Saldo: {0:C}", "")]
    [Arguments("csharp-format", "Balance: {0:N2}", null, "Saldo: {0:,}", "msgstr: the format ',' of {0} looks like Python's, which .NET shows as text; write a .NET format, such as N2, or {0} for the format of the source text")]
    [Arguments("csharp-format", "Balance: {0:N2}", null, "Saldo: {0,-5:N2}", "")]
    [Arguments("csharp-format", "Balance: {0:N2}", null, "Saldo: {0, 5}", "msgstr has spaces around the width of {0}, which msgfmt -c does not allow")]
    [Arguments("csharp-format", "Balance: {0:N2}", null, "Saldo: {0,5 :N2}", "msgstr has spaces around the width of {0}, which msgfmt -c does not allow")]
    [Arguments("csharp-format", "Balance: {0:N2}", null, "Saldo: {0,5:0.0 'kr.'}", "")]
    [Arguments("csharp-format", "Balance: {0, 5}", null, "Saldo: {0, 5}", "")]
    [Arguments("python-brace-format", "Balance: {price}", null, "Saldo: {price, 5 :N2}", "")]
    [Arguments(null, "Pause sync", null, "Senest synkroniseret {time}", "msgstr has {time}, but the msgid has no such placeholder")]
    [Arguments(null, "Use {braces}", null, "Brug {braces}", "")]
    [Arguments(null, "Open", null, "Åbn {", "")]
    public async Task PlaceholderCheck_When_ATranslationIsChecked_Then_ItAgreesWithMsgfmt(string? flag, string id, string? idPlural, string translations, string expected)
    {
        var entry = new PoEntry(null, id, idPlural);
        if (flag != null)
        {
            entry.Flags.Add(flag);
        }

        var strict = PluralExpression.GetStrictForms("nplurals=2; plural=(n != 1);", 2);

        string.Join("; ", PlaceholderCheck.Check(entry, translations.Split('|'), strict)).Should().Be(expected);
        await Task.CompletedTask;
    }

    [Test]
    [Arguments("2026-12-19 10:00+0000", "2026-12-19T10:00:00+00:00")]
    [Arguments("2026-12-20 09:30-0130", "2026-12-20T09:30:00-01:30")]
    [Arguments("YEAR-MO-DA HO:MI+ZONE", null)]
    [Arguments("2026-12-19 10:00", null)]
    public async Task ParsePoDate_When_AHeaderDateIsRead_Then_ItIsParsedWithItsZone(string text, string? expected)
    {
        DeltaImporter.ParsePoDate(text).Should().Be(expected is null ? null : DateTimeOffset.Parse(expected, System.Globalization.CultureInfo.InvariantCulture));
        await Task.CompletedTask;
    }

    [Test]
    public async Task DeltaPaths_When_ADeltaIsNamed_Then_ItsManifestRejectsAndTargetFollow()
    {
        var delta = DeltaPaths.GetDeltaPath("out", "Catalogs/da.po");

        delta.Should().Be(System.IO.Path.Combine("out", "da.delta.po"));
        DeltaPaths.GetManifestPath(delta).Should().Be(System.IO.Path.Combine("out", "da.delta.json"));
        DeltaPaths.GetRejectsPath(delta).Should().Be(System.IO.Path.Combine("out", "da.delta.rej.po"));
        DeltaPaths.GetDefaultTargetPath(delta).Should().Be(System.IO.Path.Combine("out", "da.po"));
        DeltaPaths.GetDefaultTargetPath("da.done.po").Should().BeNull();
        await Task.CompletedTask;
    }

    [Test]
    public async Task Manifest_When_WrittenAndRead_Then_ItRoundTripsAsIndentedJsonWithLf()
    {
        var export = DeltaExporter.Export(DeltaScenario.ReadPo(), "../Catalogs/da.po")!;

        var bytes = export.Manifest.ToBytes();
        var read = DeltaManifest.Read("da.delta.json", bytes);
        var text = System.Text.Encoding.UTF8.GetString(bytes);

        text.Should().StartWith("{\n  \"format\": 1,\n  \"id\": \"" + export.Manifest.Id + "\",\n  \"po\": \"../Catalogs/da.po\",\n  \"language\": \"da\",\n  \"pluralForms\": \"nplurals=2; plural=(n != 1);\",\n  \"nplurals\": 2,\n").And.EndWith("}\n").And.NotContain("\r");
        text.Should().Contain("\"id\": \"Save the current document\"").And.Contain("\"translations\": [\n        \"Brugeren {file} blev fjernet\"\n      ],\n      \"fuzzy\": true");
        read.Entries.Select(x => (x.Key, x.Base, x.Fuzzy, string.Join("|", x.Translations))).Should().Equal(export.Manifest.Entries.Select(x => (x.Key, x.Base, x.Fuzzy, string.Join("|", x.Translations))));
        read.Po.Should().Be("../Catalogs/da.po");
        read.Id.Should().Be(export.Manifest.Id).And.HaveLength(16);
        export.Delta.HeaderFields.Get(DeltaExporter.DeltaIdField).Should().Be(export.Manifest.Id);
        await Task.CompletedTask;
    }

    [Test]
    public async Task Manifest_When_SavedAgainWithAByteOrderMark_Then_ItIsRead()
    {
        var export = DeltaExporter.Export(DeltaScenario.ReadPo(), "../Catalogs/da.po")!;
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(export.Manifest.ToBytes()).ToArray();

        var read = DeltaManifest.Read("da.delta.json", bytes);

        read.Entries.Should().HaveCount(export.Manifest.Entries.Count);
        await Task.CompletedTask;
    }

    [Test]
    [Arguments("{\"format\": 2, \"po\": \"da.po\", \"entries\": []}", "manifest format 2 is not supported")]
    [Arguments("not json", "not a delta manifest")]
    [Arguments("{\"format\": 1, \"entries\": []}", "the manifest names no po")]
    public async Task Manifest_When_ItCannotBeRead_Then_AnInputErrorNamesIt(string json, string message)
    {
        var action = () => DeltaManifest.Read("da.delta.json", System.Text.Encoding.UTF8.GetBytes(json));

        action.Should().Throw<SgxInputException>().Which.Message.Should().StartWith("da.delta.json: ").And.Contain(message);
        await Task.CompletedTask;
    }
}
