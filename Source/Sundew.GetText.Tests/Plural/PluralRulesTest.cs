// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralRulesTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Plural;

using System;
using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Plural;
using TUnit.Core;

/// <summary>
/// <see cref="PluralRules"/>: the values of formulas, caching and registration.
/// </summary>
public class PluralRulesTest
{
    [Test]
    [Arguments("2 + 3", 5)]
    [Arguments("3 - 2", 1)]
    [Arguments("2 * 3", 6)]
    [Arguments("6 / 3", 2)]
    [Arguments("7 / 4", 1)]
    [Arguments("7 % 4", 3)]
    [Arguments("!0", 1)]
    [Arguments("!1", 0)]
    [Arguments("!1", 0)]
    [Arguments("5 == 5", 1)]
    [Arguments("5 == 4", 0)]
    [Arguments("5 != 5", 0)]
    [Arguments("5 != 4", 1)]
    [Arguments("5 > 4", 1)]
    [Arguments("5 > 5", 0)]
    [Arguments("5 >= 5", 1)]
    [Arguments("5 >= 6", 0)]
    [Arguments("5 < 6", 1)]
    [Arguments("5 < 5", 0)]
    [Arguments("5 <= 5", 1)]
    [Arguments("5 <= 4", 0)]
    [Arguments("1 && 1", 1)]
    [Arguments("1 && 0", 0)]
    [Arguments("1 || 0", 1)]
    [Arguments("0 || 0", 0)]
    [Arguments("n", 0)]
    public void FromFormula_When_GivenABasicExpression_Then_ItHasItsValueInC(string formula, int expected)
    {
        PluralRules.FromFormula(100, formula).Evaluate(0).Should().Be(expected);
    }

    [Test]
    [Arguments(
        "n != 1",
        "10111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111")]
    [Arguments(
        "n>1",
        "00111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111")]
    [Arguments(
        "n==1 ? 0 : n==2 ? 1 : 2",
        "20122222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222222")]
    [Arguments(
        "n==1 ? 0 : (n==0 || (n%100 > 0 && n%100 < 20)) ? 1 : 2",
        "10111111111111111111222222222222222222222222222222222222222222222222222222222222222222222222222222222111111111111111111122222222222222222222222222222222222222222222222222222222222222222222222222222222")]
    [Arguments(
        "n%10==1 && n%100!=11 ? 0 : n%10>=2 && (n%100<10 || n%100>=20) ? 1 : 2",
        "20111111112222222222201111111120111111112011111111201111111120111111112011111111201111111120111111112011111111222222222220111111112011111111201111111120111111112011111111201111111120111111112011111111")]
    [Arguments(
        "n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2",
        "20111222222222222222201112222220111222222011122222201112222220111222222011122222201112222220111222222011122222222222222220111222222011122222201112222220111222222011122222201112222220111222222011122222")]
    [Arguments(
        "n%100/10==1 ? 2 : n%10==1 ? 0 : (n+9)%10>3 ? 2 : 1",
        "20111222222222222222201112222220111222222011122222201112222220111222222011122222201112222220111222222011122222222222222220111222222011122222201112222220111222222011122222201112222220111222222011122222")]
    [Arguments(
        "n==1 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2",
        "20111222222222222222221112222222111222222211122222221112222222111222222211122222221112222222111222222211122222222222222222111222222211122222221112222222111222222211122222221112222222111222222211122222")]
    [Arguments(
        "n%100==1 ? 0 : n%100==2 ? 1 : n%100==3 || n%100==4 ? 2 : 3",
        "30122333333333333333333333333333333333333333333333333333333333333333333333333333333333333333333333333012233333333333333333333333333333333333333333333333333333333333333333333333333333333333333333333333")]
    public void FromFormula_When_GivenAFormulaOfGnuGettextsTests_Then_TheFormsOf0To199AreGnuGettexts(string formula, string expected)
    {
        var rule = PluralRules.FromFormula(100, formula);

        string.Concat(Enumerable.Range(0, expected.Length).Select(x => rule.Evaluate(x))).Should().Be(expected);
    }

    [Test]
    public void FromFormula_When_CalledTwiceWithSpellingsOfOneFormula_Then_TheSameRuleIsReturned()
    {
        var first = PluralRules.FromFormula(3, "n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2");
        var second = PluralRules.FromFormula(3, " ( n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2 ) ;");

        second.Should().BeSameAs(first);
        first.NumPlurals.Should().Be(3);
    }

    [Test]
    public void FromFormula_When_TheNumberOfFormsDiffers_Then_EachRuleHasItsOwnNumberOfForms()
    {
        var two = PluralRules.FromFormula(2, "n != 1");
        var three = PluralRules.FromFormula(3, "n != 1");

        two.NumPlurals.Should().Be(2);
        three.NumPlurals.Should().Be(3);
        three.Evaluate(2).Should().Be(1);
    }

    [Test]
    public void GetSource_When_TheFormulaIsNotBuiltIn_Then_ItIsCompiled()
    {
        var formula = "n%7==0 ? 0 : n%7==1 ? 1 : 2";

        PluralRules.GetSource(formula).Should().Be(ResolutionSource.Compiled);
        var rule = PluralRules.FromFormula(3, formula);
        rule.Evaluate(14).Should().Be(0);
        rule.Evaluate(15).Should().Be(1);
        rule.Evaluate(16).Should().Be(2);
    }

    [Test]
    public void FromFormula_When_TheValueDoesNotFitAnInt_Then_TheIndexIsMinusOne()
    {
        PluralRules.FromFormula(2, "n").Evaluate((long)int.MaxValue + 1).Should().Be(-1);
        PluralRules.FromFormula(2, "n").Evaluate(-1).Should().Be(-1);
        PluralRules.FromFormula(2, "n").Evaluate(int.MaxValue).Should().Be(int.MaxValue);
        PluralRules.FromFormula(2, "n ? 4294967296 : 1").Evaluate(1).Should().Be(-1);
    }

    [Test]
    [Arguments("")]
    [Arguments("n +")]
    [Arguments("n = 1")]
    [Arguments("n & 1")]
    [Arguments("n ? 1")]
    [Arguments("(n")]
    [Arguments("n)")]
    [Arguments("x")]
    [Arguments("18446744073709551616")]
    [Arguments("n; 1")]
    public void FromFormula_When_TheFormulaIsMalformed_Then_FormatExceptionIsThrown(string formula)
    {
        var act = () => PluralRules.FromFormula(2, formula);

        act.Should().Throw<FormatException>();
    }

    [Test]
    public void FromFormula_When_TheFormulaNestsTooDeeply_Then_FormatExceptionIsThrownInsteadOfAStackOverflow()
    {
        var nested = new string('(', 100000) + "n" + string.Concat(Enumerable.Repeat("+n)", 100000));
        var negated = new string('!', 100000) + "n";
        var chained = string.Concat(Enumerable.Repeat("n+", 100000)) + "n";

        foreach (var formula in new[] { nested, negated, chained })
        {
            var act = () => PluralRules.FromFormula(2, formula);

            act.Should().Throw<FormatException>();
        }
    }

    [Test]
    public void FromFormula_When_RedundantParenthesesNestDeeply_Then_NormalizingDropsThemQuickly()
    {
        var formula = new string('(', 100000) + "n != 1" + new string(')', 100000);

        PluralRules.FromFormula(2, formula).Evaluate(2).Should().Be(1);
    }

    [Test]
    public void FromFormula_When_ArgumentsAreInvalid_Then_ArgumentExceptionsAreThrown()
    {
        ((Action)(() => PluralRules.FromFormula(0, "n != 1"))).Should().Throw<ArgumentOutOfRangeException>();
        ((Action)(() => PluralRules.FromFormula(2, null!))).Should().Throw<ArgumentNullException>();
    }

    [Test]
    public void Register_When_TheFormulaIsNotBuiltIn_Then_TheRegisteredEvaluatorIsUsedForEverySpelling()
    {
        // A formula of this test only, so the registration cannot affect other tests.
        const string formula = "n==0 ? 0 : n==1 ? 1 : n<=7 ? 2 : 3";
        PluralRules.Register(formula, Generated);

        PluralRules.GetSource(formula).Should().Be(ResolutionSource.Registered);
        PluralRules.GetSource("(n==0) ? 0 : (n==1) ? 1 : (n<=7) ? 2 : 3;").Should().Be(ResolutionSource.Registered);
        PluralRules.FromFormula(4, formula).Evaluate(6).Should().Be(2);

        static int Generated(long number)
        {
            ulong n = unchecked((ulong)number);
            return n == 0UL ? 0 : n == 1UL ? 1 : n <= 7UL ? 2 : 3;
        }
    }

    [Test]
    public void Register_When_TheFormulaWasCompiledBefore_Then_RulesCreatedAfterwardsUseTheRegisteredEvaluator()
    {
        const string formula = "n%11==0 ? 0 : n%11==1 ? 1 : 2";
        var compiled = PluralRules.FromFormula(3, formula);
        PluralRules.GetSource(formula).Should().Be(ResolutionSource.Compiled);

        PluralRules.Register(formula, number => unchecked((ulong)number) % 11UL == 0UL ? 0 : unchecked((ulong)number) % 11UL == 1UL ? 1 : 2);

        PluralRules.GetSource(formula).Should().Be(ResolutionSource.Registered);
        var registered = PluralRules.FromFormula(3, formula);
        registered.Should().NotBeSameAs(compiled);
        registered.Evaluate(12).Should().Be(1);
        compiled.Evaluate(12).Should().Be(1);
    }

    [Test]
    public void Register_When_TheFormulaIsBuiltIn_Then_TheBuiltInMethodIsKept()
    {
        PluralRules.Register("(n > 1)", _ => 7);

        PluralRules.GetSource("n > 1").Should().Be(ResolutionSource.BuiltIn);
        PluralRules.FromFormula(2, "(n > 1)").Evaluate(2).Should().Be(1);
    }

    [Test]
    public void Register_When_ArgumentsAreInvalid_Then_ExceptionsAreThrown()
    {
        ((Action)(() => PluralRules.Register(null!, _ => 0))).Should().Throw<ArgumentNullException>();
        ((Action)(() => PluralRules.Register("n", null!))).Should().Throw<ArgumentNullException>();
        ((Action)(() => PluralRules.Register("n +", _ => 0))).Should().Throw<FormatException>();
    }
}
