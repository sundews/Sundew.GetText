// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AstPluralRuleGeneratorTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Plural;

using System;
using AwesomeAssertions;
using TUnit.Core;
using Sundew.GetText.Plural;

[NotInParallel("ProcessWideState")]
public class AstPluralRuleGeneratorTest
{
    [Test]
    public void ParseNumPluralsTest()
    {
        AstPluralRuleGenerator.ParseNumPlurals("nplurals=9; plural=n").Should().Be(9);
    }

    [Test]
    public void ParsePluralFormulaTextTest()
    {
        var formulaString = "n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2";
        AstPluralRuleGenerator.ParsePluralFormulaText("nplurals=9; plural=" + formulaString).Should().Be(formulaString);
    }
}
