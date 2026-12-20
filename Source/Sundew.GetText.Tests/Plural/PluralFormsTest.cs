// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralFormsTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Plural;

using System;
using AwesomeAssertions;
using Sundew.GetText.Plural;
using TUnit.Core;

/// <summary>
/// <see cref="PluralForms"/>: the parsed Plural-Forms header, with the data of <see cref="AstPluralRuleGeneratorTest"/>.
/// </summary>
public class PluralFormsTest
{
    [Test]
    public void Parse_When_NPluralsIs9_Then_NumPluralsIs9()
    {
        PluralForms.Parse("nplurals=9; plural=n").NumPlurals.Should().Be(9);
    }

    [Test]
    public void Parse_When_GivenAFormula_Then_TheFormulaRoundTrips()
    {
        var formulaString = "n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2";

        var pluralForms = PluralForms.Parse("nplurals=9; plural=" + formulaString);

        pluralForms.Formula.Should().Be(formulaString);
        pluralForms.ToString().Should().Be("nplurals=9; plural=" + formulaString + ";");
    }

    [Test]
    [Arguments("nplurals=2; plural=(n != 1);", 2, "(n != 1)")]
    [Arguments("nplurals=2; plural=(n != 1)", 2, "(n != 1)")]
    [Arguments("  nplurals = 2 ;plural=n>1;", 0, "")]
    [Arguments("nplurals= 3; plural=n%10==1 ? 0 : 1;\n", 3, "n%10==1 ? 0 : 1")]
    [Arguments("NPLURALS=1; PLURAL=0;", 1, "0")]
    [Arguments("plural=n != 1; nplurals=2;", 2, "n != 1")]
    public void TryParse_When_GivenHeaderSpellings_Then_TheyAreReadAsGnuGettextReadsThem(string header, int numPlurals, string formula)
    {
        var result = PluralForms.TryParse(header, out var pluralForms);

        if (numPlurals == 0)
        {
            // GNU gettext needs "nplurals=" without a space before the '='.
            result.Should().BeFalse();
            pluralForms.Should().BeNull();
            return;
        }

        result.Should().BeTrue();
        pluralForms!.NumPlurals.Should().Be(numPlurals);
        pluralForms.Formula.Should().Be(formula);
    }

    [Test]
    [Arguments("")]
    [Arguments("plural=n != 1;")]
    [Arguments("nplurals=; plural=n != 1;")]
    [Arguments("nplurals=0; plural=0;")]
    [Arguments("nplurals=x; plural=0;")]
    [Arguments("nplurals=99999999999; plural=0;")]
    [Arguments("nplurals=2;")]
    [Arguments("nplurals=2; plural=;")]
    [Arguments("nplurals=2; plural=n !! 1;")]
    [Arguments("nplurals=2; plural=(n != 1;")]
    public void Parse_When_TheHeaderIsMalformed_Then_FormatExceptionIsThrownAndTryParseReturnsFalse(string header)
    {
        var act = () => PluralForms.Parse(header);

        act.Should().Throw<FormatException>();
        PluralForms.TryParse(header, out var pluralForms).Should().BeFalse();
        pluralForms.Should().BeNull();
    }

    [Test]
    public void Parse_When_HeaderIsNull_Then_ArgumentNullExceptionIsThrown()
    {
        var act = () => PluralForms.Parse(null!);

        act.Should().Throw<ArgumentNullException>();
        PluralForms.TryParse(null, out _).Should().BeFalse();
    }

    [Test]
    public void CreateRule_When_CalledForTwoHeadersWithTheSameFormula_Then_TheRuleIsCached()
    {
        var first = PluralForms.Parse("nplurals=3; plural=n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2;");
        var second = PluralForms.Parse("nplurals=3; plural=(n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2);");

        first.CreateRule().Should().BeSameAs(first.CreateRule());
        second.CreateRule().Should().BeSameAs(first.CreateRule());
        first.CreateRule().NumPlurals.Should().Be(3);
        first.CreateRule().Evaluate(22).Should().Be(1);
    }
}
