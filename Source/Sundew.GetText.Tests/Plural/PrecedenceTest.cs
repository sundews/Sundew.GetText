// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PrecedenceTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Plural;

using System.Collections.Generic;
using AwesomeAssertions;
using Sundew.GetText.Plural;
using Sundew.GetText.Plural.Ast;
using Sundew.GetText.Plural.Formulas;
using TUnit.Core;

/// <summary>
/// C precedence, truth values, division by zero and unsigned evaluation (decision 21) on every formula path: <see cref="PluralRules"/>
/// (compiled closures), the shared parser, and the kept tree interpreter (<see cref="AstTokenParser"/> and <see cref="AstPluralRule"/>).
/// </summary>
public class PrecedenceTest
{
    private const string RussianFormula = "n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2";

    [Test]
    [Arguments("n==1<2", 0L, 0)]
    [Arguments("n==1<2", 1L, 1)]
    [Arguments("n==1<2", 2L, 0)]
    [Arguments("n == 2 < 3", 0L, 0)]
    [Arguments("n == 2 < 3", 1L, 1)]
    [Arguments("n!=1>0", 1L, 0)]
    [Arguments("n!=1>0", 0L, 1)]
    [Arguments("n<2==1", 1L, 1)]
    [Arguments("n<2==1", 5L, 0)]
    [Arguments("n>=1!=n<=1", 1L, 0)]
    [Arguments("n>=1!=n<=1", 2L, 1)]
    public void Evaluate_When_EqualityAndRelationalOperatorsAreMixed_Then_RelationalOperatorsBindTighter(string formula, long count, int expected)
    {
        // The plan's "found on the way": GetText.NET gave == and < the same precedence, so n==1<2 was (n==1)<2, always 1.
        foreach (var (path, rule) in Paths(formula))
        {
            rule.Evaluate(count).Should().Be(expected, path);
        }
    }

    [Test]
    [Arguments("n==1<2", "n==1<2")]
    [Arguments("(n==1)<2", "(n==1)<2")]
    [Arguments("n==(1<2)", "n==1<2")]
    [Arguments("(n<2)==1", "n<2==1")]
    [Arguments("n%10==1 && (n%100!=11)", "n%10==1&&n%100!=11")]
    [Arguments("(n+9)%10", "(n+9)%10")]
    [Arguments("n-(1-1)", "n-(1-1)")]
    [Arguments("(n-1)-1", "n-1-1")]
    [Arguments("!(n==1)", "!(n==1)")]
    [Arguments("!!n", "!!n")]
    [Arguments("(n ? 1 : 2) ? 3 : 4", "(n?1:2)?3:4")]
    [Arguments("n ? (n ? 1 : 2) : (3 ? 4 : 5)", "n?n?1:2:3?4:5")]
    [Arguments("(n || n) && n", "(n||n)&&n")]
    public void Canonical_When_Printed_Then_OnlyTheParenthesesCPrecedenceNeedsRemain(string formula, string canonical)
    {
        PluralFormulaText.Canonical(PluralFormulaParser.Parse(formula)).Should().Be(canonical);
    }

    [Test]
    [Arguments("n && 5", 3L, 1)]
    [Arguments("n && 5", 0L, 0)]
    [Arguments("n || 0", 7L, 1)]
    [Arguments("!n", 7L, 0)]
    [Arguments("!n", 0L, 1)]
    [Arguments("!!n", 7L, 1)]
    [Arguments("n == 0 || 10 / n > 2", 0L, 1)]
    [Arguments("n != 0 && 10 / n > 2", 0L, 0)]
    [Arguments("n != 0 && 10 / n > 2", 3L, 1)]
    [Arguments("n ? 5 : 6", 2L, 5)]
    [Arguments("n ? 5 : 6", 0L, 6)]
    [Arguments("n==1 ? 0 : n==2 ? 1 : 2", 2L, 1)]
    [Arguments("n==1 ? 0 : n==2 ? 1 : 2", 3L, 2)]
    [Arguments("2 + 3 * n", 2L, 8)]
    [Arguments("(2 + 3) * n", 2L, 10)]
    [Arguments("10 - 3 - n", 2L, 5)]
    [Arguments("100 / 10 / n", 5L, 2)]
    public void Evaluate_When_UsingLogicalAndArithmeticOperators_Then_TheyFollowC(string formula, long count, int expected)
    {
        foreach (var (path, rule) in Paths(formula))
        {
            rule.Evaluate(count).Should().Be(expected, path);
        }
    }

    [Test]
    [Arguments("n / 0", 5L)]
    [Arguments("n % 0", 5L)]
    [Arguments("5 / n", 0L)]
    [Arguments("5 % n", 0L)]
    [Arguments("n % (n - n)", 5L)]
    [Arguments("n / (n - n)", 5L)]
    public void Evaluate_When_DividingByZero_Then_TheValueIs0(string formula, long count)
    {
        // Design 6.4 [choice]: no standard formula divides by a variable; 0 keeps evaluation total and the same on every path.
        foreach (var (path, rule) in Paths(formula))
        {
            rule.Evaluate(count).Should().Be(0, path);
        }
    }

    [Test]
    [Arguments(-22L, 1)]
    [Arguments(-25L, 0)]
    [Arguments(-1L, 2)]
    [Arguments(long.MinValue, 2)]
    public void Evaluate_When_TheCountIsNegative_Then_ItIsReadAsUnsigned(long count, int expected)
    {
        // Decision 21: evaluate as unsigned, as GNU gettext does; GetText.NET evaluated signed, so Russian -22 was form 2.
        foreach (var (path, rule) in Paths(RussianFormula))
        {
            rule.Evaluate(count).Should().Be(expected, path);
        }

        new DefaultPluralRuleGenerator().CreateRule(new System.Globalization.CultureInfo("ru-RU")).Evaluate(count).Should().Be(expected);
    }

    [Test]
    public void Evaluate_When_TheValueDoesNotFitAnInt_Then_EveryPathReturnsMinusOne()
    {
        foreach (var (path, rule) in Paths("n * 2"))
        {
            rule.Evaluate(int.MaxValue).Should().Be(-1, path);
            rule.Evaluate(-1).Should().Be(-1, path);
            rule.Evaluate(1000).Should().Be(2000, path);
        }
    }

    [Test]
    public void Evaluate_When_ArithmeticOverflows_Then_ItWrapsAround64Bits()
    {
        foreach (var (path, rule) in Paths("(n + 9) % 10"))
        {
            // -1 is 2^64 - 1; adding 9 wraps to 8, as in C.
            rule.Evaluate(-1).Should().Be(8, path);
        }

        foreach (var (path, rule) in Paths("0 - n"))
        {
            rule.Evaluate(-5).Should().Be(5, path);
        }
    }

    private static IEnumerable<(string Path, IPluralRule Rule)> Paths(string formula)
    {
        yield return ("PluralRules", PluralRules.FromFormula(100, formula));
        yield return ("closure", new PluralRule(100, PluralFormulaCompiler.Compile(PluralFormulaParser.Parse(formula))));
        yield return ("tree interpreter", new AstPluralRule(100, new AstTokenParser().Parse(formula)));
    }
}
