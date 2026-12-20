// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralRuleTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Plural;

using AwesomeAssertions;
using TUnit.Core;
using Sundew.GetText.Plural;

[NotInParallel("ProcessWideState")]
public class PluralRuleTest
{
    [Test]
    public void TestCustomForms()
    {
        var rule1 = new PluralRule(1, number => (int)number);
        var rule2 = new PluralRule(1, number => (int)(number * 2));

        foreach (var n in new long[] { 0, 1, 2, 3, 100, 101, 102, 103 })
        {
            ((long)rule1.Evaluate(n)).Should().Be(n);
            ((long)rule2.Evaluate(n)).Should().Be(n * 2);
        }
    }
}