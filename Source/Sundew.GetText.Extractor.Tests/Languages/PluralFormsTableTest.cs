// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralFormsTableTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Languages;

using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Gettext;
using Sundew.GetText.Extractor.Languages;
using Sundew.GetText.Extractor.Po;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using Sundew.GetText.Plural;
using TUnit.Core;

/// <summary>
/// The plural rules of <c>sgx add</c>: compared with GNU gettext's <c>msginit</c>, and those it does not know with the examples of CLDR.
/// </summary>
public class PluralFormsTableTest
{
    /// <summary>The languages msginit writes "nplurals=INTEGER; plural=EXPRESSION;" for; their rules are CLDR's, except that lld, scn and vec
    /// leave out CLDR's many, which is for whole millions.</summary>
    private const string NotInMsginit =
        "af ak am an ar ars as asa ast az bal bem bez bho blo bm bn bo br brx bs ce ceb cgg chr ckb csw cv cy doi dsb dv dz ee eu fa ff fil fur "
        + "fy gd gl gsw gu guw gv ha haw hi hnj hsb hy ia id ie ig ii io is iu jbo jgo jmc jv ka kab kaj kcg kde kea kk kkj kl km kn kok ks ksb "
        + "ksh ku kw ky lag lb lg lij lkt lld ln lo mas mg mgo mk ml mn mr ms mt my nah naq nd ne nnh nqo nr nso ny nyn om or os osa pa pap pcm "
        + "prg ps rm rof rwk sah saq sat sc scn sd sdh se seh ses sg sgs shi si sma smi smj smn sms sn so sq ss ssy st su sw syr ta te teo th "
        + "ti tig tk tn to tpi ts tzm ug ur uz ve vec vo vun wa wae wo xh xog yi yo yue zh zu";

    [Test]
    [RequiresGettext]
    public async Task Find_When_MsginitKnowsTheLanguage_Then_TheRuleIsItsRule()
    {
        using var folder = new TempFolder();
        folder.Write("in.pot", "msgid \"\"\nmsgstr \"\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\"Plural-Forms: nplurals=INTEGER; plural=EXPRESSION;\\n\"\n\nmsgid \"a\"\nmsgid_plural \"b\"\nmsgstr[0] \"\"\nmsgstr[1] \"\"\n");
        var tools = RequiresGettextAttribute.Locate() ?? throw new InvalidOperationException("GNU gettext was not found.");
        var rules = new ConcurrentDictionary<string, string>();

        await Parallel.ForEachAsync(PluralFormsTable.Names, async (name, _) =>
        {
            var po = name + ".po";
            var result = await tools.RunAsync(new ProcessRunner(), "msginit", new[] { "-i", "in.pot", "-o", po, "-l", name, "--no-translator" }, folder.Path);
            result.ExitCode.Should().Be(0, result.Error);
            rules[name] = PoReader.ReadFile(folder.GetPath(po)).HeaderFields.Get("Plural-Forms")!;
        });

        var notInMsginit = NotInMsginit.Split(' ');
        rules.Where(x => x.Value.Contains("INTEGER", StringComparison.Ordinal)).Select(x => x.Key).Should().BeEquivalentTo(notInMsginit);
        foreach (var (name, rule) in rules.Where(x => !notInMsginit.Contains(x.Key)))
        {
            Find(name).Should().Be(rule, name);
        }
    }

    /// <summary>
    /// One group of whole numbers per form, as in the examples of CLDR's cardinal rules; only the whole millions of <c>scn</c> are not CLDR's.
    /// </summary>
    /// <param name="name">The language.</param>
    /// <param name="examples">The numbers of each form, separated by <c>|</c>.</param>
    [Test]
    [Arguments("zh", "0 1 2 15 100 1000000")]
    [Arguments("af", "1|0 2 11 100 1000000")]
    [Arguments("hi", "0 1|2 17 100 1000000")]
    [Arguments("scn", "1|0 2 17 100 1000000")]
    [Arguments("se", "1|2|0 3 17 100 1000000")]
    [Arguments("bs", "1 21 31 101 1001|2 3 4 22 24 32 102|0 5 11 12 14 19 100 111 112 1000000")]
    [Arguments("hsb", "1 101 201 1001|2 102 202 1002|3 4 103 104 1003|0 5 19 100 111 1000000")]
    [Arguments("ar", "0|1|2|3 10 103 110 1003|11 26 99 111 1011|100 102 200 202 1000000")]
    [Arguments("lag", "0|1|2 17 100 1000000")]
    [Arguments("is", "1 21 31 101 1001|0 2 11 16 100 111 1000000")]
    [Arguments("fil", "0 1 2 3 5 7 8 10 13 15 17 18 20 21 100 1000000|4 6 9 14 16 19 24 26 104 1004")]
    [Arguments("br", "1 21 31 41 51 61 81 101 1001|2 22 32 42 52 62 82 102 1002|3 4 9 23 24 29 33 109 1009|1000000 2000000|0 5 8 10 19 71 72 73 79 91 92 94 100 1000")]
    [Arguments("cy", "0|1|2|3|6|4 5 7 20 100 1000000")]
    [Arguments("gd", "1 11|2 12|3 10 13 19|0 20 34 100 101 111 1000000")]
    [Arguments("gv", "1 11 21 101 1001|2 12 22 102 1002|0 20 40 60 80 100 120 1000000|3 10 13 19 23 103 1003")]
    [Arguments("kw", "0|1|2 22 42 62 82 102 122 142 1000 10000 20000 40000 100000|3 23 43 63 83 103 1003|21 41 61 81 101 121 1001|4 19 24 39 100 1004 100004 1000000")]
    [Arguments("mt", "1|2|0 3 10 103 109 1003|11 19 111 117 1011|20 35 100 102 1000 1000000")]
    [Arguments("prg", "0 10 11 19 20 30 60 100 111 1000000|1 21 31 81 101 1001|2 9 22 29 102 1002")]
    [Arguments("sgs", "1 21 31 101 1001|2|3 9 22 29 102 103 1002|0 10 11 12 19 20 100 112 1000000")]
    [Arguments("shi", "0 1|2 10|11 26 100 1000000")]
    [Arguments("tzm", "0 1 11 24 99|2 10 100 106 1000000")]
    public void Find_When_MsginitDoesNotKnowTheLanguage_Then_TheRuleGivesCldrsForms(string name, string examples)
    {
        var pluralForms = PluralForms.Parse(Find(name)!);
        var rule = pluralForms.CreateRule();

        var groups = examples.Split('|');
        pluralForms.NumPlurals.Should().Be(groups.Length);
        for (var form = 0; form < groups.Length; form++)
        {
            foreach (var number in groups[form].Split(' ').Select(x => long.Parse(x, CultureInfo.InvariantCulture)))
            {
                rule.Evaluate(number).Should().Be(form, "of " + number);
            }
        }
    }

    [Test]
    public void Find_When_AnyLanguageOfTheTableIsAsked_Then_TheRuleIsValidAndWrittenAsGettextWritesIt()
    {
        foreach (var name in PluralFormsTable.Names)
        {
            var rule = Find(name)!;

            PluralFormsOption.Parse(rule).Should().Be(rule, name);
        }
    }

    [Test]
    [Arguments("pt-BR", "nplurals=2; plural=(n > 1);")]
    [Arguments("pt-PT", "nplurals=2; plural=(n != 1);")]
    [Arguments("zh-Hans", "nplurals=1; plural=0;")]
    [Arguments("tt", null)]
    public void Find_When_ARegionOrScriptIsGiven_Then_ItsOwnRuleWinsOverTheLanguages(string name, string? expected)
    {
        PluralFormsTable.Find(new LanguageName(name)).Should().Be(expected);
    }

    private static string? Find(string gettextName)
    {
        return PluralFormsTable.Find(new LanguageName(gettextName.Replace('_', '-')));
    }
}
