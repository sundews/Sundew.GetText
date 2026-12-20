// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NamedMsgIdTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The C# shorthand looks up named msgids and converts each translation to an indexed format once per catalog entry (named msgids at run
/// time): reordered names, the code's alignment and format, translations converted already, rejected translations, legacy numbered
/// catalogs, plural forms and live language changes.
/// </summary>
public class NamedMsgIdTest
{
    private const string Header = "Content-Type: text/plain; charset=UTF-8\nPlural-Forms: nplurals=2; plural=(n != 1);\n";

    private readonly int total = 7;

    private enum Status
    {
        None,
        Active,
    }

    [Test]
    public void L_When_TheTranslationReordersTheNames_Then_TheArgumentsFollowTheNames()
    {
        var manager = CreateManager(Cultures.Danish, T("{done} of {total} files", "{total} filer, {done} færdige"));
        var done = 2;
        var total = 7;

        var text = Texts.For(manager).L($"{done} of {total} files");

        text.Text.Should().Be("{done} of {total} files");
        text.Arguments.Should().Equal(2, 7);
        text.Value.Should().Be("7 filer, 2 færdige");
        manager.GetString(Texts.Domain, $"{done} of {total} files").Should().Be("7 filer, 2 færdige");
    }

    [Test]
    public void L_When_TheTranslatorWritesAnAlignmentOrFormat_Then_TheCodesApplyInstead()
    {
        var manager = CreateManager(Cultures.Danish, T("{size} MB", "{size:.1f} MB"), T("{size} of {total} MB", "{total,20} MB, {size:X} brugt"));
        var size = 1234.56;
        var total = 2000.0;

        Texts.For(manager).L($"{size:N1} MB").Value.Should().Be("1.234,6 MB");
        Texts.For(manager).L($"{size:N1} of {total,8:N0} MB").Value.Should().Be("   2.000 MB, 1.234,6 brugt");
    }

    [Test]
    public void L_When_ThereIsNoTranslation_Then_TheMsgidIsShownWithTheCodesAlignmentAndFormat()
    {
        var manager = CreateManager(Cultures.UsEnglish);
        var size = 1234.56;
        var items = new List<int> { 1, 2, 3 };

        Texts.For(manager).L($"{size,10:N1} MB").Value.Should().Be("   1,234.6 MB");
#pragma warning disable SGT0008 // A hole named by its index is what this test is about.
        Texts.For(manager).L($"{{{items.Count}}} {GetName()}").Value.Should().Be("{3} Kim");
#pragma warning restore SGT0008
    }

    [Test]
    public void L_When_TheTranslationIsIndexedAlready_Then_ItIsUsed()
    {
        var manager = CreateManager(Cultures.Danish, T("{done} of {total} files", "{1} filer, {0} færdige"));
        var done = 2;
        var total = 7;

        Texts.For(manager).L($"{done} of {total} files").Value.Should().Be("7 filer, 2 færdige");
    }

    [Test]
    [Arguments("{totl} filer, {done} færdige")]
    [Arguments("{2} filer")]
    [Arguments("{total} filer}")]
    [Arguments("{total filer")]
    public void L_When_TheTranslationIsRejected_Then_TheMsgidIsShownAndTheRejectionIsTraced(string translation)
    {
        var msgId = "{done} of {total} files (rejected " + translation + ")";
        var manager = CreateManager(Cultures.Danish, T(msgId, translation));
        var done = 2;
        var total = 7;
        using var trace = new TraceRecorder(msgId);

        var text = Texts.For(manager).L($"{done} of {total} files (rejected {translation})");
        var value = text.Value;

        text.Text.Should().Be("{done} of {total} files (rejected {translation})");
        value.Should().Be("2 of 7 files (rejected " + translation + ")");
    }

    [Test]
    public void L_When_TheTranslationIsRejected_Then_ItIsTracedOnce()
    {
        var manager = CreateManager(Cultures.Danish, T("{done} of {total} items", "{totl} ting"));
        var done = 2;
        var total = 7;
        using var trace = new TraceRecorder("\"{totl} ting\"");

        for (var i = 0; i < 3; i++)
        {
            Texts.For(manager).L($"{done} of {total} items").Value.Should().Be("2 of 7 items");
        }

        trace.Messages.Should().ContainSingle().Which.Should().Contain("{done} of {total} items").And.Contain("done, total");
    }

    [Test]
    public void L_When_TheCatalogIsALegacyNumberedOne_Then_TheTranslationIsUsedAsWritten()
    {
        var manager = CreateManager(Cultures.Danish, T("{0} files", "{0:N0} filer"), T("{0} MB", "{0} MB i alt"), T("{1} of {0}", "{0} af {1}"));

#pragma warning disable SGT0008 // Holes named by their index make the legacy numbered msgids this test is about.
        Texts.For(manager).L($"{GetCount()} files").Value.Should().Be("1.234 filer");
        Texts.For(manager).L($"{GetSize():N1} MB").Value.Should().Be("1.234,6 MB i alt");
#pragma warning restore SGT0008
        manager.GetFormattedString(Texts.Domain, null, "{1} of {0}", new object?[] { "a", "b" }).Should().Be("a af b");
    }

    [Test]
    [Arguments(1L, "Én fil i C:")]
    [Arguments(4L, "C:: 4 filer")]
    public void LN_When_TheFormsHaveNames_Then_EveryFormIsConverted(long n, string expected)
    {
        var manager = CreateManager(Cultures.Danish, P("One file in {dir}", "{n} files in {dir}", "Én fil i {dir}", "{dir}: {n} filer"));
        var dir = "C:";

        var files = Texts.For(manager).LN($"One file in {dir}", $"{n} files in {dir}", n);

        files.Text.Should().Be("One file in {dir}");
        files.PluralText.Should().Be("{n} files in {dir}");
        files.Arguments.Should().Equal(n, "C:");
        files.Value.Should().Be(expected);
    }

    [Test]
    public void LN_When_ANameIsOnlyInTheSingular_Then_ItIsAnArgumentAfterThePluralsNames()
    {
        var manager = CreateManager(Cultures.Danish, P("{name} has one file", "{count} files", "{name} har én fil", "{count:D3} filer hos {name}"));
        var name = "Kim";
        var count = 3;

        var files = manager.Plural(Texts.Domain, $"{name} has one file", $"{count:N0} files", count);

        files.Arguments.Should().Equal(3, "Kim");
        files.Value.Should().Be("3 filer hos Kim");
        files.Count = 1;
        files.Value.Should().Be("Kim har én fil");
        files.Count = 1234;
        files.Value.Should().Be("1.234 filer hos Kim");
    }

    [Test]
    public void LN_When_TheSingularIsConstant_Then_ThePluralsArgumentsServeBothForms()
    {
        var manager = CreateManager(Cultures.Danish, P("One file", "{count} files", "Én fil", "{count} filer"));
        var count = 1;

        var files = Texts.For(manager).LN("One file", $"{count} files", count);
        files.Value.Should().Be("Én fil");
        files.Count = 5;

        files.Value.Should().Be("5 filer");
    }

    [Test]
    [NotInParallel("CatalogRefresh")]
    public void Value_When_TheLanguageChanges_Then_TheNamedTextsAreReformatted()
    {
        var manager = CreateMultilingualManager(
            Cultures.Danish,
            ("da", new[] { T("{done} of {total} files", "{total} filer, {done} færdige"), P("{count} file", "{count} files", "{count} fil", "{count} filer") }),
            ("fr", new[] { T("{done} of {total} files", "{done} sur {total} fichiers"), P("{count} file", "{count} files", "{count} fichier", "{count} fichiers") }));
        var done = 1234;
        var total = 5000;
        var count = 2;
        var text = Texts.For(manager).L($"{done:N0} of {total:N0} files");
        var files = Texts.For(manager).LN($"{count} file", $"{count} files", count);
        var values = new List<string>();
        text.PropertyChanged += (_, _) => values.Add(text.Value);
        text.Value.Should().Be("5.000 filer, 1.234 færdige");
        files.Value.Should().Be("2 filer");

        manager.Culture = Cultures.French;

        values.Should().Equal(string.Format(Cultures.French, "{0:N0} sur {1:N0} fichiers", 1234, 5000));
        files.Value.Should().Be("2 fichiers");
        manager.Culture = Cultures.Danish;
        values.Last().Should().Be("5.000 filer, 1.234 færdige");
    }

    [Test]
    public void Format_When_AHoleIsWrittenTwice_Then_TheIndexerCountsDistinctArguments()
    {
        var manager = CreateManager(Cultures.Danish, T("{total} files: {done} of {total}", "{done} af {total} (af {total} filer)"));
        var done = 2;
        var total = 7;

        var format = manager.Format(Texts.Domain, $"{total} files: {done} of {total}");
        format.ArgumentCount.Should().Be(2);
        format.Value.Should().Be("2 af 7 (af 7 filer)");
        format[0] = 9;
        format[1] = 3;

        format.Text.Should().Be("{total} files: {done} of {total}");
        format.Value.Should().Be("3 af 9 (af 9 filer)");
    }

    [Test]
    public void GetString_When_TheContextHasANamedTranslation_Then_ItIsUsed()
    {
        var manager = CreateManager(Cultures.Danish, C("Toolbar", "{count} files", "{count} filer i værktøjslinjen"));
        var count = 3;

        manager.GetParticularString(Texts.Domain, "Toolbar", $"{count} files").Should().Be("3 filer i værktøjslinjen");
        Texts.For(manager).LC("Toolbar", $"{count} files").Value.Should().Be("3 filer i værktøjslinjen");
    }

    [Test]
    public void GetString_When_ACastAndThePlainValueAreWritten_Then_EachShowsItsOwnValue()
    {
        var manager = CreateManager(Cultures.Danish, T("{status} ({1})", "{1} [{status}]"));
        var status = Status.Active;
        var ratio = 2.7;

        // Review finding: (int)x and x were one argument, so both holes showed the first hole's value.
        manager.GetString(Texts.Domain, $"{(int)ratio} vs {ratio}").Should().Be("2 vs 2,7");
        manager.GetString(Texts.Domain, $"{(int)status} ({status})").Should().Be("Active [1]");
        manager.Text(Texts.Domain, $"{(int)status} ({status})").Arguments.Should().Equal(1, Status.Active);
    }

    [Test]
    public void L_When_ANamePathIsWrittenWithThisOrWithout_Then_ItIsOneArgument()
    {
        var manager = CreateManager(
            Cultures.Danish,
            T("{total} of {total}", "{total} af {total}"),
            T("{name} and {name}", "{name} og {name}"),
            T("{maybe.Count} or {maybe.Count}", "{maybe.Count} eller {maybe.Count}"));
        string? name = "Kim";
        List<int>? maybe = new List<int> { 1, 2 };

        // The user's decision A: {this.total} and {total} are the same name, so they are one argument.
#pragma warning disable SA1101 // The field written without this. is what the test is about.
        var text = Texts.For(manager).L($"{this.total} of {total}");
#pragma warning restore SA1101
        var bang = Texts.For(manager).L($"{name!} and {name}");
        var conditional = Texts.For(manager).L($"{maybe.Count} or {maybe?.Count}");

        text.Text.Should().Be("{total} of {total}");
        text.Arguments.Should().Equal(7);
        text.Value.Should().Be("7 af 7");
        bang.Text.Should().Be("{name} and {name}");
        bang.Arguments.Should().Equal("Kim");
        bang.Value.Should().Be("Kim og Kim");
        conditional.Text.Should().Be("{maybe.Count} or {maybe.Count}");
        conditional.Arguments.Should().Equal(2);
        conditional.Value.Should().Be("2 eller 2");
    }

    [Test]
    public void L_When_TheSameCastIsWrittenTwiceOrACastAndThePlainValue_Then_OneOrTwoArguments()
    {
        var manager = CreateManager(Cultures.Danish, T("{ratio} and {ratio}", "{ratio} og {ratio}"), T("{ratio} vs {1}", "{1} mod {ratio}"));
        var ratio = 2.7;

        var same = Texts.For(manager).L($"{(int)ratio} and {(int)ratio}");
#pragma warning disable SGT0009 // The user's decision B: a cast and the plain value are two arguments, reported by the analyzer.
        var different = Texts.For(manager).L($"{(int)ratio} vs {ratio}");
#pragma warning restore SGT0009

        same.Text.Should().Be("{ratio} and {ratio}");
        same.Arguments.Should().Equal(2);
        same.Value.Should().Be("2 og 2");
        different.Text.Should().Be("{ratio} vs {1}");
        different.Arguments.Should().Equal(2, 2.7);
        different.Value.Should().Be("2,7 mod 2");
    }

    [Test]
    public void L_When_ALocalShadowsTheField_Then_BothHolesShowTheFirstHolesValue()
    {
        var manager = CreateManager(Cultures.Danish);
        var total = 3;

        // The runtime sees only "this.total" and "total", so it joins them by name (decision A); the analyzer reports it (decision C).
#pragma warning disable SGT0009 // The value the runtime shows for holes the analyzer reports is what the test is about.
        var text = Texts.For(manager).L($"{this.total} and {total}");
#pragma warning restore SGT0009

        text.Text.Should().Be("{total} and {total}");
        text.Value.Should().Be("7 and 7");
    }

    [Test]
    public void LN_When_TheHoleIsTheCountWrittenWithThis_Then_SettingCountReplacesIt()
    {
        var manager = CreateManager(Cultures.Danish, P("{total} file", "{total} files", "{total} fil", "{total} filer"));

        // The user's decision D: the count total matches the hole this.total by name.
#pragma warning disable SA1101 // The field written without this. is what the test is about.
        var files = Texts.For(manager).LN($"{this.total} file", $"{this.total} files", total);
#pragma warning restore SA1101

        files.Value.Should().Be("7 filer");
        files.Count = 1;
        files.Value.Should().Be("1 fil");
        files.Arguments.Should().Equal(1);
    }

    [Test]
    public void GetString_When_AnUnnamedExpressionIsWrittenTwice_Then_EachHoleIsEvaluatedAndShown()
    {
        var manager = CreateManager(Cultures.Danish);
        var i = 0;
        var calls = 0;

        // Review finding: repeated expressions that are no name paths were one argument, so a side effect was lost.
        manager.GetString(Texts.Domain, $"{i++} then {i++}").Should().Be("0 then 1");
        manager.GetString(Texts.Domain, $"{++calls} and {++calls}").Should().Be("1 and 2");
        var format = manager.Format(Texts.Domain, $"{GetCount()} and {GetCount()}");
        format.Text.Should().Be("{0} and {1}");
        format.ArgumentCount.Should().Be(2);
    }

    [Test]
    public void Text_When_AnInterpolatedTextHasNoHoles_Then_ItsEscapedBracesShowSingle()
    {
        var manager = CreateManager(Cultures.Danish, T("{{y}} da", "{{y}}-da"));
        LocalizeFormat untranslated = $"{{x}}";
        LocalizeFormat translated = $"{{y}} da";

        // Review finding: a text without holes showed its msgid's doubled braces, unlike the plural forms of such a text.
        untranslated.MsgId.Should().Be("{{x}}");
        manager.Text(Texts.Domain, untranslated).Value.Should().Be("{x}");
        manager.Text(Texts.Domain, translated).Value.Should().Be("{y}-da");
        manager.GetString(Texts.Domain, untranslated).Should().Be("{x}");
    }

    private static LocalizationManager CreateManager(CultureInfo culture, params KeyValuePair<string, string[]>[] entries)
    {
        return CreateMultilingualManager(culture, (culture.Name, entries));
    }

    private static LocalizationManager CreateMultilingualManager(CultureInfo culture, params (string CultureName, KeyValuePair<string, string[]>[] Entries)[] catalogs)
    {
        var sources = catalogs.Select(x => new MoBytesCatalogSource(x.CultureName, MoWriter.Write(Header, x.Entries))).ToArray();
        return new LocalizationManager(culture, new Dictionary<string, ICatalogSource> { [Texts.Domain] = new CompositeSource(sources) });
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

    private static int GetCount() => 1234;

    private static double GetSize() => 1234.56;

    private static string GetName() => "Kim";

    /// <summary>
    /// The catalogs of several cultures, one source each.
    /// </summary>
    private sealed class CompositeSource : ICatalogSource
    {
        private readonly ICatalogSource[] sources;

        public CompositeSource(ICatalogSource[] sources)
        {
            this.sources = sources;
        }

        public Catalog? TryLoad(string domain, string cultureName)
        {
            return this.sources.Select(x => x.TryLoad(domain, cultureName)).FirstOrDefault(x => x != null);
        }
    }
}
