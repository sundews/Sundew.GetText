// --------------------------------------------------------------------------------------------------------------------
// <copyright file="KnownPluralFormulasTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Plural;

using System.Collections.Generic;
using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Plural;
using Sundew.GetText.Plural.Ast;
using Sundew.GetText.Plural.Formulas;
using TUnit.Core;

/// <summary>
/// The built-in methods for the standard gettext formulas (decision 14), checked against GNU gettext's semantics.
/// </summary>
/// <remarks>
/// The expected values come from CPython 3.12's <c>gettext.c2py</c>, which evaluates a formula with C precedence, with <c>(n+9)</c> wrapped
/// to 64 bits so that the counts near 2^64 follow C's <c>unsigned long</c>. The negative counts are the unsigned values of their bits (decision 21).
/// A scratch run compared every method, the closure compiler, the tree interpreter and the matching <see cref="DefaultPluralRuleGenerator"/>
/// rules with the same oracle for every count from 0 to 10,000.
/// </remarks>
public class KnownPluralFormulasTest
{
    private static readonly long[] OracleCounts =
    {
        0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25,
        99, 100, 101, 102, 103, 104, 105, 110, 111, 112, 113, 114, 115, 119, 120, 121, 122, 125, 200, 211, 212,
        1000, 1001, 1002, 1011, 1012, 1021, 1022, 1025, 1111, 10011, 10021, 1000000, 2147483647, 2147483648, 4294967297,
        long.MaxValue, long.MinValue, -22, -21, -12, -11, -2, -1,
    };

    // Name, the formula as gettext's documentation and Poedit write it, and the plural form index for each of OracleCounts.
    private static readonly (string Name, string Formula, string Expected)[] Oracle =
    {
        ("NotOne", "n != 1", "1011111111111111111111111111111111111111111111111111111111111111111111"),
        ("French", "(n > 1)", "0011111111111111111111111111111111111111111111111111111111111111111111"),
        ("OneForm", "0", "0000000000000000000000000000000000000000000000000000000000000000000000"),
        ("Polish", "n==1 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2", "2011122222222222222222111222211122222222221222222122212222222222121222"),
        ("PolishOld", "n==1 ? 0 : n%10>=2 && n%10<=4 && (n%100<12 || n%100>14) ? 1 : 2", "2011122222222222222222111222211122222222221222222122212222222222121222"),
        ("Russian", "n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2", "2011122222222222222220111222011122222222201222220122012220222222121222"),
        ("RussianOld", "n%100/10==1 ? 2 : n%10==1 ? 0 : (n+9)%10>3 ? 2 : 1", "2011122222222222222220111222011122222222201222220122012220222222121222"),
        ("Czech", "(n==1) ? 0 : (n>=2 && n<=4) ? 1 : 2", "2011122222222222222222222222222222222222222222222222222222222222222222"),
        ("Arabic", "n==0 ? 0 : n==1 ? 1 : n==2 ? 2 : n%100>=3 && n%100<=10 ? 3 : n%100>=11 ? 4 : 5", "0123333333344444444444444445553333444444444454455544444444544433443344"),
        ("Irish", "n==1 ? 0 : n==2 ? 1 : (n>2 && n<7) ? 2 :(n>6 && n<11) ? 3 : 4", "4012222333344444444444444444444444444444444444444444444444444444444444"),
        ("Slovenian", "n%100==1 ? 0 : n%100==2 ? 1 : n%100==3 || n%100==4 ? 2 : 3", "3012233333333333333333333333012233333333333333330133333333333333332333"),
        ("Lithuanian", "n%10==1 && n%100!=11 ? 0 : n%10>=2 && (n%100<10 || n%100>=20) ? 1 : 2", "2011111111222222222220111112011112222222201122220122011220211111111122"),
        ("Latvian", "n%10==1 && n%100!=11 ? 0 : n != 0 ? 1 : 2", "2011111111111111111110111111011111111111101111110111011110111111111111"),
        ("Romanian", "n==1 ? 0 : (n==0 || (n%100 > 0 && n%100 < 20)) ? 1 : 2", "1011111111111111111122222222111111111111222221121111222112222211221111"),
        ("Welsh", "(n==1) ? 0 : (n==2) ? 1 : (n != 8 && n != 11) ? 2 : 3", "2012222232232222222222222222222222222222222222222222222222222222222222"),
        ("ScottishGaelic", "(n==1 || n==11) ? 0 : (n==2 || n==12) ? 1 : (n > 2 && n < 20) ? 2 : 3", "3012222222201222222233333333333333333333333333333333333333333333333333"),
        ("Maltese", "n==1 ? 0 : n==0 || ( n%100>1 && n%100<11) ? 1 : (n%100>10 && n%100<20 ) ? 2 : 3", "1011111111122222222233333333311111222222333332233122333223333311331122"),
        ("Icelandic", "n%10!=1 || n%100==11", "1011111111111111111110111111011111111111101111110111011110111111111111"),
    };

    private static readonly long[] EdgeCounts = { long.MaxValue, long.MaxValue - 1, -1, -2, -9, -10, -11, -22, -100, -101, long.MinValue, long.MinValue + 1, int.MaxValue, (long)int.MaxValue + 1, uint.MaxValue };

    [Test]
    public void Oracle_When_EveryBuiltInFormulaIsListed_Then_ItCoversTheWholeTable()
    {
        Oracle.Select(x => PluralFormulaText.Canonical(PluralFormulaParser.Parse(x.Formula)))
            .Should().BeEquivalentTo(KnownPluralFormulas.ByCanonicalText.Keys);
    }

    [Test]
    public void BuiltInMethods_When_EvaluatedForTheOracleCounts_Then_TheyMatchGnuGettext()
    {
        var mismatches = new List<string>();
        foreach (var (name, formula, expected) in Oracle)
        {
            var canonical = PluralFormulaText.Canonical(PluralFormulaParser.Parse(formula));
            KnownPluralFormulas.ByCanonicalText.TryGetValue(canonical, out var evaluate).Should().BeTrue(name);
            var paths = new (string Path, IPluralRule Rule)[]
            {
                ("built-in", new PluralRule(100, evaluate!)),
                ("PluralRules", PluralRules.FromFormula(100, formula)),
                ("closure", new PluralRule(100, PluralFormulaCompiler.Compile(PluralFormulaParser.Parse(formula)))),
                ("tree interpreter", new AstPluralRule(100, new AstTokenParser().Parse(formula))),
            };

            for (var i = 0; i < OracleCounts.Length; i++)
            {
                foreach (var (path, rule) in paths)
                {
                    var actual = rule.Evaluate(OracleCounts[i]);
                    if (actual != expected[i] - '0')
                    {
                        mismatches.Add($"{name} ({path}) n={OracleCounts[i]}: {actual}, expected {expected[i]}");
                    }
                }
            }
        }

        mismatches.Should().BeEmpty();
    }

    [Test]
    public void BuiltInMethods_When_ComparedWithTheClosureCompiler_Then_TheyAgreeFrom0To10000AndAtTheEdges()
    {
        var mismatches = new List<string>();
        foreach (var pair in KnownPluralFormulas.ByCanonicalText)
        {
            var compiled = PluralFormulaCompiler.Compile(PluralFormulaParser.Parse(pair.Key));
            foreach (var n in Enumerable.Range(0, 10001).Select(x => (long)x).Concat(EdgeCounts))
            {
                if (pair.Value(n) != compiled(n))
                {
                    mismatches.Add($"{pair.Key} n={n}: {pair.Value(n)}, closure {compiled(n)}");
                }
            }
        }

        mismatches.Should().BeEmpty();
    }

    [Test]
    public void TableKeys_When_ParsedAndPrinted_Then_TheyAreTheirOwnCanonicalText()
    {
        foreach (var key in KnownPluralFormulas.ByCanonicalText.Keys)
        {
            PluralFormulaText.Canonical(PluralFormulaParser.Parse(key)).Should().Be(key);
        }
    }

    [Test]
    [Arguments("n != 1", "n!=1")]
    [Arguments("(n != 1)", "n!=1")]
    [Arguments("(n != 1);", "n!=1")]
    [Arguments("(n > 1)", "n>1")]
    [Arguments("(n==1 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2)", "n==1?0:n%10>=2&&n%10<=4&&(n%100<10||n%100>=20)?1:2")]
    [Arguments("(n==1) ? 0 : ((n%10>=2) && (n%10<=4) && ((n%100<10) || (n%100>=20))) ? 1 : 2", "n==1?0:n%10>=2&&n%10<=4&&(n%100<10||n%100>=20)?1:2")]
    [Arguments("(n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2)", "n%10==1&&n%100!=11?0:n%10>=2&&n%10<=4&&(n%100<10||n%100>=20)?1:2")]
    [Arguments("((((n%10)==1)&&((n%100)!=11))?(0):(((((n%10)>=2)&&((n%10)<=4))&&(((n%100)<10)||((n%100)>=20)))?(1):2))", "n%10==1&&n%100!=11?0:n%10>=2&&n%10<=4&&(n%100<10||n%100>=20)?1:2")]
    [Arguments("(n==0 ? 0 : n==1 ? 1 : n==2 ? 2 : n%100>=3 && n%100<=10 ? 3 : n%100>=11 ? 4 : 5)", "n==0?0:n==1?1:n==2?2:n%100>=3&&n%100<=10?3:n%100>=11?4:5")]
    public void Spellings_When_TheyDifferOnlyInSpacesAndParentheses_Then_TheyResolveToTheBuiltInMethod(string formula, string canonical)
    {
        PluralFormulaText.Canonical(PluralFormulaParser.Parse(formula)).Should().Be(canonical);
        PluralRules.GetSource(formula).Should().Be(ResolutionSource.BuiltIn);

        var rule = PluralRules.FromFormula(6, formula);
        var builtIn = KnownPluralFormulas.ByCanonicalText[canonical];
        foreach (var n in Enumerable.Range(0, 1000))
        {
            rule.Evaluate(n).Should().Be(builtIn(n));
        }
    }

    [Test]
    [Arguments("Russian", 1L, 0)]
    [Arguments("Russian", 2L, 1)]
    [Arguments("Russian", 5L, 2)]
    [Arguments("Russian", 11L, 2)]
    [Arguments("Russian", 21L, 0)]
    [Arguments("Russian", 22L, 1)]
    [Arguments("Russian", 101L, 0)]
    [Arguments("Russian", -22L, 1)]
    [Arguments("Polish", 1L, 0)]
    [Arguments("Polish", 3L, 1)]
    [Arguments("Polish", 12L, 2)]
    [Arguments("Polish", 22L, 1)]
    [Arguments("Polish", 25L, 2)]
    [Arguments("Arabic", 0L, 0)]
    [Arguments("Arabic", 2L, 2)]
    [Arguments("Arabic", 103L, 3)]
    [Arguments("Arabic", 111L, 4)]
    [Arguments("Arabic", 100L, 5)]
    [Arguments("Irish", 2L, 1)]
    [Arguments("Irish", 6L, 2)]
    [Arguments("Irish", 7L, 3)]
    [Arguments("Irish", 11L, 4)]
    [Arguments("Slovenian", 101L, 0)]
    [Arguments("Slovenian", 102L, 1)]
    [Arguments("Slovenian", 104L, 2)]
    [Arguments("Slovenian", 5L, 3)]
    [Arguments("French", 0L, 0)]
    [Arguments("French", 1L, 0)]
    [Arguments("French", 2L, 1)]
    public void KnownValues_When_Evaluated_Then_TheyAreTheFormsOfTheLanguage(string name, long count, int expected)
    {
        var formula = Oracle.Single(x => x.Name == name).Formula;

        PluralRules.FromFormula(6, formula).Evaluate(count).Should().Be(expected);
    }
}
