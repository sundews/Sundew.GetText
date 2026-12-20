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
/// <see cref="DefaultPluralRuleGenerator"/> finds the language from the culture name when the culture data is invariant (design 6.7, NativeAOT section).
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
    [Arguments("ar-SA", 999L, 5)]
    public void CreateRule_When_TheCultureReportsTheInvariantLanguage_Then_TheLanguageIsTakenFromTheName(string name, long count, int expected)
    {
        var rule = new DefaultPluralRuleGenerator().CreateRule(new InvariantDataCulture(name));

        rule.Evaluate(count).Should().Be(expected);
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
