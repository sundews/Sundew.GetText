// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DefaultPluralRuleGeneratorLanguageTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Plural;

using System.Globalization;
using AwesomeAssertions;
using Sundew.GetText.Plural;
using TUnit.Core;

/// <summary>
/// <see cref="DefaultPluralRuleGenerator"/> finds the language from the culture name when the culture data is invariant (InvariantGlobalization).
/// </summary>
public class DefaultPluralRuleGeneratorLanguageTest
{
    [Test]
    [Arguments("ru-RU", 22L, 1)]
    [Arguments("ru-RU", 5L, 2)]
    [Arguments("pl-PL", 22L, 1)]
    [Arguments("fr-CA", 0L, 0)]
    [Arguments("fr-CA", 2L, 1)]
    [Arguments("ja-JP", 5L, 0)]
    [Arguments("ar-SA", 999L, 4)]
    [Arguments("pt-BR", 0L, 0)]
    [Arguments("pt-PT", 0L, 1)]
    public void CreateRule_When_TheCultureReportsTheInvariantLanguage_Then_TheLanguageIsTakenFromTheName(string name, long count, int expected)
    {
        var rule = new DefaultPluralRuleGenerator().CreateRule(new InvariantDataCulture(name));

        rule.Evaluate(count).Should().Be(expected);
    }

    [Test]
    [Arguments("hu", 2, new[] { 1, 0, 1, 1 })]
    [Arguments("tr-TR", 2, new[] { 1, 0, 1, 1 })]
    [Arguments("ga-IE", 3, new[] { 2, 0, 1, 2 })]
    [Arguments("pt", 2, new[] { 1, 0, 1, 1 })]
    [Arguments("pt-PT", 2, new[] { 1, 0, 1, 1 })]
    [Arguments("pt-BR", 2, new[] { 0, 0, 1, 1 })]
    [Arguments("az", 2, new[] { 1, 0, 1, 1 })]
    [Arguments("ka-GE", 2, new[] { 1, 0, 1, 1 })]
    [Arguments("fa-IR", 2, new[] { 0, 0, 1, 1 })]
    [Arguments("kn", 2, new[] { 0, 0, 1, 1 })]
    public void CreateRule_When_SgxWritesARuleForTheLanguage_Then_ItIsTheSame(string name, int pluralCount, int[] expected)
    {
        var rule = new DefaultPluralRuleGenerator().CreateRule(new CultureInfo(name));

        rule.NumPlurals.Should().Be(pluralCount);
        new[] { rule.Evaluate(0), rule.Evaluate(1), rule.Evaluate(2), rule.Evaluate(7) }.Should().Equal(expected);
    }

    [Test]
    public void CreateRule_When_TheCultureIsInvariant_Then_TheDefaultRuleIsUsed()
    {
        new DefaultPluralRuleGenerator().CreateRule(CultureInfo.InvariantCulture).Should().BeSameAs(PluralRule.Default);
    }

    /// <summary>
    /// A culture as InvariantGlobalization creates it with predefinedOnly: false: the name is kept, the data is the invariant culture's.
    /// </summary>
    private sealed class InvariantDataCulture : CultureInfo
    {
        public InvariantDataCulture(string name)
            : base(name)
        {
        }

        public override string TwoLetterISOLanguageName => "iv";
    }
}
