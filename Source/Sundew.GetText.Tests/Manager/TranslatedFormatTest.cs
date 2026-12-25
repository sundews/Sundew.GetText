// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TranslatedFormatTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The alignment and the format that a translation writes in a placeholder win over the code's, each by itself, for every kind of placeholder
/// and everywhere a text is formatted; one that cannot be used gives way to the code's.
/// </summary>
public class TranslatedFormatTest
{
    private const string Header = "Content-Type: text/plain; charset=UTF-8\nPlural-Forms: nplurals=2; plural=(n != 1);\n";

    [Test]
    [Arguments(":N2", "", "12.352,60")]
    [Arguments(":N2", ":N2", "12.352,60")]
    [Arguments(":N2", ":N0", "12.353")]
    [Arguments(":N2", ":#,##0.0 'kr.'", "12.352,6 kr.")]
    [Arguments(":N2", ":", "12352,6")]
    [Arguments(":N2", ",12", "   12.352,60")]
    [Arguments(":N2", ",-12", "12.352,60   ")]
    [Arguments(":N2", ",12:N0", "      12.353")]
    [Arguments(",12:N2", "", "   12.352,60")]
    [Arguments(",12:N2", ":N0", "      12.353")]
    [Arguments(",12:N2", ":", "     12352,6")]
    [Arguments(",12:N2", ",0", "12.352,60")]
    [Arguments(",12:N2", ",0:N0", "12.353")]
    [Arguments(",12:N2", ",0:", "12352,6")]
    [Arguments(",12", ":N0", "      12.353")]
    [Arguments(",12", ",0", "12352,6")]
    [Arguments("", ":N0", "12.353")]
    [Arguments("", ",12:N0", "      12.353")]
    [Arguments("", ":", "12352,6")]
    public void Text_When_TheTranslationWritesAnAlignmentOrFormat_Then_ItWinsAndTheCodesFillsIn(string codeSuffix, string suffix, string expected)
    {
        ShowEverywhere(codeSuffix, suffix, 12352.6).Should().AllBe("[" + expected + "] stk.");
    }

    [Test]
    [Arguments(",12:N2", ":Q", "   12.352,60")]
    [Arguments(",12:N2", ":D", "   12.352,60")]
    [Arguments(",12:N2", ",x", "   12.352,60")]
    [Arguments(",12:N2", ",", "   12.352,60")]
    [Arguments(",12:N2", ",0:Q", "   12.352,60")]
    [Arguments("", ":Q", "12352,6")]
    [Arguments("", ",x", "12352,6")]
    public void Text_When_TheTranslationsAlignmentOrFormatCannotBeUsed_Then_TheTranslationShowsWithTheCodes(string codeSuffix, string suffix, string expected)
    {
        ShowEverywhere(codeSuffix, suffix, 12352.6).Should().AllBe("[" + expected + "] stk.");
    }

    [Test]
    [Arguments("{Prize:N0} stk.")]
    [Arguments("{Price:N0 stk.")]
    [Arguments("{Price:N0} stk.}")]
    public void GetFormattedString_When_TheTranslationHasAnUnknownNameOrABrokenBrace_Then_TheSourceTextShows(string translation)
    {
        var manager = CreateManager(T("{Price} each", translation), T("{0:N2} each", translation.Replace("Price", "0", StringComparison.Ordinal)));

        manager.GetFormattedString(Texts.Domain, null, "{Price:N2} each", new object?[] { 12352.6 }).Should().Be("12.352,60 each");
        manager.GetFormattedString(Texts.Domain, null, "{0:N2} each", new object?[] { 12352.6 }).Should().Be("12.352,60 each");
    }

    [Test]
    public void L_When_SeveralPlaceholdersAreFormatted_Then_EachIsFormattedByItself()
    {
        var manager = CreateManager(T("{price} for {count} on {day}", "{day:d. MMMM yyyy}: {count} ({count:N0}) til {price:N0}, {price}, {price:}"));
        var price = 12352.6;
        var count = 1200;
        var day = new DateTime(2026, 12, 20);

        Texts.For(manager).L($"{price:N2} for {count} on {day:d}").Text.Should().Be("20. december 2026: 1200 (1.200) til 12.353, 12.352,60, 12352,6");
    }

    [Test]
    public void LC_When_TheTranslationWritesAFormat_Then_ItWinsInItsContextOnly()
    {
        var manager = CreateManager(C("Total", "{price} each", "{price:N0} stk."), T("{price} each", "{price} pr. stk."));
        var price = 2.6;

        Texts.For(manager).LC("Total", $"{price:N2} each").Text.Should().Be("3 stk.");
        Texts.For(manager).L($"{price:N2} each").Text.Should().Be("2,60 pr. stk.");
        manager.GetParticularString(Texts.Domain, "Total", $"{price:N2} each").Should().Be("3 stk.");
        manager.ParticularFormat(Texts.Domain, "Total", $"{price:N2} each").Text.Should().Be("3 stk.");
    }

    [Test]
    public void L_When_TwoTextsWithDifferentFormatsShareAMsgid_Then_TheyShareTheTranslatedFormat()
    {
        var manager = CreateManager(T("{price} each", "{price:N0} stk."));
        var price = 1234.6;

        Texts.For(manager).L($"{price:N2} each").Text.Should().Be("1.235 stk.");
        Texts.For(manager).L($"{price:C} each").Text.Should().Be("1.235 stk.");
    }

    [Test]
    public void LN_When_TheFormsWriteFormats_Then_EachFormHasItsOwnAlsoWhenTheCountChanges()
    {
        var manager = CreateManager(
            P("{count} file", "{count} files", "{count:N1} fil", "{count:N2} filer"),
            P("{0} file", "{0} files", "{0:N1} fil", "{0:N2} filer"),
            PC("Disk", "{count} file", "{count} files", "{count} fil på disken", "{count:} filer på disken"));
        var count = 1L;

        var plurals = new[]
        {
            Texts.For(manager).LN($"{count:N0} file", $"{count:N0} files", count),
            Texts.For(manager).LN("{0} file", "{0} files", count),
            Texts.For(manager).LNC("Disk", $"{count:N0} file", $"{count:N0} files", count),
        };

        plurals.Select(x => x.Text).Should().Equal("1,0 fil", "1,0 fil", "1 fil på disken");
        foreach (var plural in plurals)
        {
            plural.Count = 1200;
        }

        plurals.Select(x => x.Text).Should().Equal("1.200,00 filer", "1.200,00 filer", "1200 filer på disken");
    }

    [Test]
    [Arguments(1L, "1,0 fil", "Én fil på 12.353 MB")]
    [Arguments(1200L, "1.200 filer", "1200 filer på 12.352,60 MB")]
    public void GetPluralString_When_TheFormsWriteFormats_Then_TheyWin(long count, string expectedCounted, string expectedNamed)
    {
        var manager = CreateManager(
            P("{0:N0} file", "{0:N0} files", "{0:N1} fil", "{0} filer"),
            P("{Count} file in {Size} MB", "{Count} files in {Size} MB", "Én fil på {Size:N0} MB", "{Count:} filer på {Size} MB"));

        manager.GetPluralString(Texts.Domain, "{0:N0} file", "{0:N0} files", count).Should().Be(expectedCounted);
        manager.GetFormattedPluralString(Texts.Domain, null, "{0:N0} file", "{0:N0} files", count, Array.Empty<object?>()).Should().Be(expectedCounted);
        manager.GetFormattedPluralString(Texts.Domain, null, "{0:N0} file", "{0:N0} files", count, new object?[] { count }).Should().Be(expectedCounted);
        manager.Plural(Texts.Domain, "{0:N0} file", "{0:N0} files", count).Text.Should().Be(expectedCounted);
        manager.GetFormattedPluralString(Texts.Domain, null, "{Count:N0} file in {Size:N2} MB", "{Count:N0} files in {Size:N2} MB", count, new object?[] { count, 12352.6 }).Should().Be(expectedNamed);
    }

    [Test]
    public void LN_When_AFormsFormatCannotBeUsed_Then_TheCodesIsUsed()
    {
        var manager = CreateManager(P("{count} file", "{count} files", "{count:Q} fil", "{count:Q} filer"), P("{0:N0} file", "{0:N0} files", "{0:Q} fil", "{0:Q} filer"));
        var count = 1L;
        var named = Texts.For(manager).LN($"{count:N0} file", $"{count:N0} files", count);
        var numbered = Texts.For(manager).LN("{0:N0} file", "{0:N0} files", count);

        named.Text.Should().Be("1 fil");
        numbered.Text.Should().Be("1 fil");
        named.Count = 1200;
        numbered.Count = 1200;

        named.Text.Should().Be("1.200 filer");
        numbered.Text.Should().Be("1.200 filer");
    }

    [Test]
    public void Text_When_AnArgumentIsSetToAnotherType_Then_AFormatThatFailedIsTriedAgainAndTracedOnce()
    {
        var manager = CreateManager(T("Row {number} (tried again)", "Række {number:D3} (tried again)"), T("Item {0:N1} (tried again)", "Element {0:D3} (tried again)"));
        object number = 7.5;
        using var trace = new TraceRecorder("(tried again)");
        var formats = new[] { manager.Format(Texts.Domain, $"Row {number:N1} (tried again)"), manager.Format(Texts.Domain, "Item {0:N1} (tried again)") };

        foreach (var (value, expected) in new[] { (7.5, "7,5"), ((object)7, "007"), (8.5, "8,5"), (8, "008") })
        {
            foreach (var format in formats)
            {
                format[0] = value;
            }

            formats[0].Text.Should().Be("Række " + expected + " (tried again)");
            formats[1].Text.Should().Be("Element " + expected + " (tried again)");
        }

        trace.Messages.Should().HaveCount(2);
        trace.Messages[0].Should().Contain("\"Række {number:D3} (tried again)\"").And.Contain("the code's").And.Contain(nameof(FormatException));
    }

    [Test]
    public void Text_When_AValueThrowsAnotherExceptionForTheTranslatedFormat_Then_TheCodesIsUsed()
    {
        var manager = CreateManager(T("{weight} net", "{weight:lb} netto"), T("{0:kg} net", "{0:lb} netto"), T("{Weight} net", "{Weight:lb} netto"));
        var weight = new Weight(5, "kg");
        var composite = manager.Format(Texts.Domain, "{0:kg} net");
        composite[0] = weight;

        Texts.For(manager).L($"{weight:kg} net").Text.Should().Be("5 kg netto");
        manager.GetFormattedString(Texts.Domain, null, "{0:kg} net", new object?[] { weight }).Should().Be("5 kg netto");
        manager.GetFormattedString(Texts.Domain, null, "{Weight:kg} net", new object?[] { weight }).Should().Be("5 kg netto");
        composite.Text.Should().Be("5 kg netto");
    }

    [Test]
    public void GetPluralString_When_TheCodesFormatFailsToo_Then_TheSourceTextShowsAndItIsTracedOnce()
    {
        // The Danish form for one shows the weight, the source text does not.
        var manager = CreateManager(P("One box (both fail)", "{weight} in all (both fail)", "{weight:lb} (both fail)", "{weight} i alt (both fail)"));
        var weight = new Weight(5, "none");
        using var trace = new TraceRecorder("(both fail)");

        for (var i = 0; i < 3; i++)
        {
            manager.GetPluralString(Texts.Domain, "One box (both fail)", $"{weight:kg} in all (both fail)", 1).Should().Be("One box (both fail)");
        }

        trace.Messages.Should().ContainSingle();
    }

    [Test]
    public void Text_When_TwoTextsShareABadTranslation_Then_ItIsTracedOnce()
    {
        var manager = CreateManager(T("{price} each (shared)", "{price:Q} stk. (shared)"));
        var price = 2.6;
        using var trace = new TraceRecorder("(shared)");

        Texts.For(manager).L($"{price:N2} each (shared)").Text.Should().Be("2,60 stk. (shared)");
        Texts.For(manager).L($"{price:N1} each (shared)").Text.Should().Be("2,6 stk. (shared)");

        trace.Messages.Should().ContainSingle();
    }

    [Test]
    public void GetFormattedString_When_ANameHasTwoFormatsInTheSourceText_Then_TheSourceTextUsesTheFirst()
    {
        var manager = CreateManager(T("{Price} or {Price}!", "{Price} eller {Price:N0}!"));

        manager.GetFormattedString(Texts.Domain, null, "{Price:N2} or {Price:N0}", new object?[] { 2.6 }).Should().Be("2,60 or 2,60");
        manager.GetFormattedString(Texts.Domain, null, "{Price:N2} or {Price:N1}!", new object?[] { 2.6 }).Should().Be("2,60 eller 3!");
    }

    [Test]
    public void GetFormattedString_When_ANumberHasTwoFormatsInTheSourceText_Then_ACopyShowsTheSame()
    {
        var manager = CreateManager(T("{0:d} at {0:HH.mm}", "{0:d} kl. {0:HH.mm}"), T("{0:P1} ({0})", "{0:P1} ({0})"));
        var time = new DateTime(2026, 12, 20, 14, 5, 0);

        manager.GetFormattedString(Texts.Domain, null, "{0:d} at {0:HH.mm}", new object?[] { time }).Should().Be(time.ToString("d", Cultures.Danish) + " kl. 14.05");
        manager.GetFormattedString(Texts.Domain, null, "{0:P1} ({0})", new object?[] { 0.25 }).Should().Be(string.Format(Cultures.Danish, "{0:P1} ({0})", 0.25));
    }

    [Test]
    [Arguments("{0,10:N2}|{0:N2}", "{0}|{0,0}", "1.234,57|1.234,57")]
    [Arguments("{0,10:N2}|{0:N2}", "{0,10}|{0}", "  1.234,57|1.234,57")]
    [Arguments("{0,10:N2}|{0:N2}", "{0,10:N2}|{0:N2}", "  1.234,57|1.234,57")]
    [Arguments("{0,10:N2}|{0,12:N2}", "{0}", "1.234,57")]
    [Arguments("{0,10:N2}|{0,10:N0}", "{0:N1}|{0}", "   1.234,6| 1234,5678")]
    public void GetFormattedString_When_ANumberHasTwoWidthsOrTwoFormats_Then_TheOtherPartStillApplies(string text, string translation, string expected)
    {
        var manager = CreateManager(T(text, translation));

        manager.GetFormattedString(Texts.Domain, null, text, new object?[] { 1234.5678 }).Should().Be(expected);
    }

    [Test]
    [Arguments("{0:d} at {0:HH.mm}", "{0:d} kl. {0:Q}", "20-12-2026 at 14.05")]
    [Arguments("{0,-12:dd-MM-yyyy}|{0:dd-MM-yyyy}", "{0,x}|{0}", "20-12-2026  |20-12-2026")]
    [Arguments("{0,-12:dd-MM-yyyy}|{0:dd-MM-yyyy}", "Den {0:Q}", "Den 20-12-2026")]
    public void GetFormattedString_When_TheTranslationsFormatCannotBeUsed_Then_ANumberWithoutASingleOneShowsTheSourceText(string text, string translation, string expected)
    {
        var manager = CreateManager(T(text, translation));
        var time = new DateTime(2026, 12, 20, 14, 5, 0);

        manager.GetFormattedString(Texts.Domain, null, text, new object?[] { time }).Should().Be(expected.Replace("20-12-2026 at", time.ToString("d", Cultures.Danish) + " at", StringComparison.Ordinal));
    }

    [Test]
    public void GetFormattedString_When_AValueThrowsAnotherExceptionForANumberWithTwoFormats_Then_TheSourceTextShows()
    {
        var manager = CreateManager(T("{0:kg} net, {0:kg} gross, {0}", "{0:kg} netto, {0:lb} brutto"));

        manager.GetFormattedString(Texts.Domain, null, "{0:kg} net, {0:kg} gross, {0}", new object?[] { new Weight(5, "kg", true) }).Should().Be("5 kg net, 5 kg gross, 5");
    }

    [Test]
    [Arguments(1L, "1 af 2,5 GB", "1 of 2,5 GB")]
    [Arguments(1200L, "1.200 af 2,50 GB", "1.200 of 2,50 GB")]
    public void GetFormattedPluralString_When_TheTwoNumberedSourceTextsHaveDifferentFormats_Then_TheOneForTheCountGivesTheFormats(long count, string expected, string expectedCopy)
    {
        var manager = CreateManager(
            P("{0} of {1} GB", "{0:N0} of {1:N2} GB", "{0} af {1} GB", "{0} af {1} GB"),
            PC("Copy", "{0} of {1} GB", "{0:N0} of {1:N2} GB", "{0} of {1} GB", "{0:N0} of {1:N2} GB"));
        var arguments = new object?[] { count, 2.5 };

        manager.GetFormattedPluralString(Texts.Domain, null, "{0} of {1} GB", "{0:N0} of {1:N2} GB", count, arguments).Should().Be(expected);
        manager.GetFormattedPluralString(Texts.Domain, "Copy", "{0} of {1} GB", "{0:N0} of {1:N2} GB", count, arguments).Should().Be(expectedCopy);
        manager.GetFormattedPluralString("Other", null, "{0} of {1} GB", "{0:N0} of {1:N2} GB", count, arguments).Should().Be(expectedCopy);
    }

    [Test]
    public void GetPluralString_When_AFormShowsACountTheSourceTextsDoNot_Then_ABadFormatShowsThePlainCount()
    {
        var manager = CreateManager(P("One file", "Many files", "{0:Q} fil", "{0:Q} filer"), P("One file in {0:N0}", "Many files in {0:N0}", "Én fil", "{0} filer"));

        manager.GetPluralString(Texts.Domain, "One file", "Many files", 1).Should().Be("1 fil");
        manager.GetPluralString(Texts.Domain, "One file", "Many files", 3).Should().Be("3 filer");
        manager.GetPluralString(Texts.Domain, "One file in {0:N0}", "Many files in {0:N0}", 1200).Should().Be("1.200 filer");
    }

    [Test]
    [Arguments("{0} MB af {1}", "2,7 MB af 7")]
    [Arguments("{0:N2} MB af {1:N1}", "2,66 MB af 7,0")]
    [Arguments("{0} MB af {1:Q}", "2,7 MB af 7")]
    [Arguments("{0} MB af {2}", "2,7 MB")]
    public void GetFormattedString_When_ATranslationUsesMoreArgumentsThanTheSourceText_Then_TheOthersKeepTheCodesFormats(string translation, string expected)
    {
        var manager = CreateManager(T("{0:N1} MB", translation));

        manager.GetFormattedString(Texts.Domain, null, "{0:N1} MB", new object?[] { 2.66, 7 }).Should().Be(expected);
    }

    [Test]
    public void Text_When_SeveralThreadsFormatABadTranslation_Then_ItIsTracedOnce()
    {
        const int Rounds = 200;
        const int ThreadCount = 8;
        var managers = Enumerable.Range(0, Rounds).Select(_ => CreateManager(T("{0:N1} (threads)", "{0:Q} (tråde)"), T("{Name} (threads)", "{Nam} (tråde)"))).ToArray();
        using var trace = new TraceRecorder("(tråde)");
        using var barrier = new Barrier(ThreadCount);
        var threads = Enumerable.Range(0, ThreadCount).Select(_ => new Thread(() =>
        {
            foreach (var manager in managers)
            {
                barrier.SignalAndWait();
                manager.GetFormattedString(Texts.Domain, null, "{0:N1} (threads)", new object?[] { 1.5 });
                manager.GetFormattedString(Texts.Domain, null, "{Name} (threads)", new object?[] { 1.5 });
            }
        })).ToList();

        threads.ForEach(x => x.Start());
        threads.ForEach(x => x.Join());

        trace.Messages.Should().HaveCount(2 * Rounds);
    }

    [Test]
    public void GetPluralString_When_ALanguageHasSixForms_Then_EachIsConvertedAndTracedOnce()
    {
        const string ArabicHeader = "Content-Type: text/plain; charset=UTF-8\nPlural-Forms: nplurals=6; plural=(n % 6);\n";
        const string Text = "{0:N0} file (six)";
        const string PluralText = "{0:N0} files (six)";
        var forms = Enumerable.Range(0, 6).Select(x => "{0} f" + x + " (six)").ToArray();
        var badForms = Enumerable.Range(0, 6).Select(x => "{N} f" + x + " (six forms)").ToArray();
        var source = new MoBytesCatalogSource("ar", MoWriter.Write(ArabicHeader, new[] { P(Text, PluralText, forms), P("{Count} bad (six)", "{Count} bads (six)", badForms) }));
        var manager = new LocalizationManager(new CultureInfo("ar"), new Dictionary<string, ICatalogSource> { [Texts.Domain] = source });
        using var trace = new TraceRecorder("(six forms)");
        for (var count = 0; count < 12; count++)
        {
            manager.GetPluralString(Texts.Domain, Text, PluralText, count).Should().EndWith(" f" + (count % 6) + " (six)");
            manager.GetFormattedPluralString(Texts.Domain, null, "{Count} bad (six)", "{Count} bads (six)", count, new object?[] { count });
        }

        trace.Messages.Should().HaveCount(6);
        var allocatedForOne = Measure(_ => 2);
        var allocatedForAll = Measure(x => 2 + (x % 6));

        // Counts of one digit give texts of one length, so only another conversion could allocate more.
        allocatedForAll.Should().Be(allocatedForOne);

        long Measure(Func<int, long> getCount)
        {
            var start = GC.GetAllocatedBytesForCurrentThread();
            for (var index = 0; index < 60; index++)
            {
                manager.GetPluralString(Texts.Domain, Text, PluralText, getCount(index));
            }

            return GC.GetAllocatedBytesForCurrentThread() - start;
        }
    }

    [Test]
    [NotInParallel("CatalogRefresh")]
    public void Text_When_TheLanguageOrALiveArgumentChanges_Then_TheFormatOfTheLanguageIsUsed()
    {
        var source = new DictionaryCatalogSource()
            .Add("da", "{unit}: {price}", "{unit}: {price:N0}")
            .Add("da", "Box", "Kasse")
            .Add("de", "{unit}: {price}", "{price:N1} ({unit,-7})")
            .Add("de", "Box", "Kiste")
            .Add("en", "{unit}: {price}", "{unit}: {price:N3}");
        var manager = new LocalizationManager(Cultures.Danish, new Dictionary<string, ICatalogSource> { [Texts.Domain] = source });
        var unit = Texts.For(manager).L("Box");
        var price = 1234.6;
        var text = Texts.For(manager).L($"{unit}: {price:N2}");
        var format = manager.Format(Texts.Domain, $"{unit}: {price:N2}");
        var texts = new List<string>();
        foreach (var culture in new[] { Cultures.Danish, Cultures.German, Cultures.UsEnglish, Cultures.French })
        {
            manager.Culture = culture;
            texts.Add(text.Text);
            format.Text.Should().Be(text.Text);
        }

        texts.Should().Equal("Kasse: 1.235", "1.234,6 (Kiste  )", "Box: 1,234.600", string.Format(Cultures.French, "Box: {0:N2}", price));
        manager.Culture = Cultures.Danish;
        format[0] = "Pose";
        format[1] = 7.0;

        format.Text.Should().Be("Pose: 7");
    }

    /// <summary>
    /// Shows a value with an alignment and a format in the code and in the translation, by each way to format a text.
    /// </summary>
    private static List<string> ShowEverywhere(string codeSuffix, string suffix, object value)
    {
        var numberedText = "[{0" + codeSuffix + "}] each";
        var translation = "] stk.";
        var entries = new[]
        {
            T("[{Price}] each", "[{Price" + suffix + "}" + translation),
            T("[{0}] each", "[{0" + suffix + "}" + translation),
            T(numberedText, "[{0" + suffix + "}" + translation),
        };
        var manager = CreateManager(entries.DistinctBy(x => x.Key).ToArray());
        var composite = manager.Format(Texts.Domain, numberedText);
        composite[0] = value;
        return new List<string>
        {
            manager.Text(Texts.Domain, Interpolate("Price", codeSuffix, value)).Text,
            manager.Text(Texts.Domain, Interpolate("GetPrice()", codeSuffix, value)).Text,
            manager.GetString(Texts.Domain, Interpolate("Price", codeSuffix, value)),
            manager.GetString(Texts.Domain, Interpolate("GetPrice()", codeSuffix, value)),
            manager.Format(Texts.Domain, Interpolate("Price", codeSuffix, value)).Text,
            manager.GetFormattedString(Texts.Domain, null, "[{Price" + codeSuffix + "}] each", new[] { value }),
            manager.GetFormattedString(Texts.Domain, null, numberedText, new[] { value }),
            composite.Text,
        };
    }

    /// <summary>
    /// Makes what the compiler makes of <c>$"[{expression,alignment:format}] each"</c>.
    /// </summary>
    private static LocalizeFormat Interpolate(string expression, string suffix, object value)
    {
        var colon = suffix.IndexOf(':', StringComparison.Ordinal);
        var alignment = suffix.StartsWith(',') ? suffix.Substring(1, (colon < 0 ? suffix.Length : colon) - 1) : "0";
        var text = new LocalizeFormat(7, 1);
        text.AppendLiteral("[");
        text.AppendFormatted(value, int.Parse(alignment, CultureInfo.InvariantCulture), colon < 0 ? null : suffix.Substring(colon + 1), expression);
        text.AppendLiteral("] each");
        return text;
    }

    private static LocalizationManager CreateManager(params KeyValuePair<string, string[]>[] entries)
    {
        var source = new MoBytesCatalogSource("da", MoWriter.Write(Header, entries));
        return new LocalizationManager(Cultures.Danish, new Dictionary<string, ICatalogSource> { [Texts.Domain] = source });
    }

    private static KeyValuePair<string, string[]> T(string text, string translation)
    {
        return new KeyValuePair<string, string[]>(text, new[] { translation });
    }

    private static KeyValuePair<string, string[]> C(string context, string text, string translation)
    {
        return new KeyValuePair<string, string[]>(context + Catalog.CONTEXTGLUE + text, new[] { translation });
    }

    private static KeyValuePair<string, string[]> P(string text, string pluralText, params string[] translations)
    {
        return new KeyValuePair<string, string[]>(text + "\0" + pluralText, translations);
    }

    private static KeyValuePair<string, string[]> PC(string context, string text, string pluralText, params string[] translations)
    {
        return P(context + Catalog.CONTEXTGLUE + text, pluralText, translations);
    }

    /// <summary>
    /// A value that knows one unit as its format and throws an <see cref="ArgumentException"/> for any other.
    /// </summary>
    private sealed class Weight : IFormattable
    {
        private readonly int value;
        private readonly string unit;

        private readonly bool isPlainAllowed;

        public Weight(int value, string unit, bool isPlainAllowed = false)
        {
            this.value = value;
            this.unit = unit;
            this.isPlainAllowed = isPlainAllowed;
        }

        public string ToString(string? format, IFormatProvider? formatProvider)
        {
            if (format is null && this.isPlainAllowed)
            {
                return this.value.ToString(formatProvider);
            }

            return format == this.unit ? this.value.ToString(formatProvider) + " " + format : throw new ArgumentException("The unit is not known.", nameof(format));
        }
    }
}
