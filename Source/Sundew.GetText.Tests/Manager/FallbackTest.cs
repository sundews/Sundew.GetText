// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FallbackTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System.Globalization;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

// The literal hole {1234.5:N2} is on purpose: the test catalogs have the numbered msgid "Balance: {0}".
#pragma warning disable SGT0008

/// <summary>
/// A lookup falls back from fr-CA to fr to the msgid; formatting uses the manager's culture (design 5.3, plan: fallback).
/// </summary>
public class FallbackTest
{
    [Test]
    public void L_When_TheRegionalCultureHasNoCatalog_Then_TheNeutralCatalogIsUsed()
    {
        LocalizationManager.Current.Culture = Cultures.CanadianFrench;
        L("Open").Value.Should().Be("Ouvrir");

        LocalizationManager.Current.Culture = Cultures.AustrianGerman;
        L("Open").Value.Should().Be("Öffnen");
    }

    [Test]
    public void L_When_NoCatalogExistsForTheCulture_Then_TheMsgidIsReturned()
    {
        LocalizationManager.Current.Culture = Cultures.Japanese;

        L("Open").Value.Should().Be("Open");
        LC("Menu", "Open").Value.Should().Be("Open");
    }

    [Test]
    public void L_When_TheCultureIsInvariant_Then_TheMsgidIsReturned()
    {
        LocalizationManager.Current.Culture = CultureInfo.InvariantCulture;

        L("Open").Value.Should().Be("Open");
        L($"Balance: {1234.5:N2}").Value.Should().Be("Balance: 1,234.50");
    }

    [Test]
    [Arguments("da", "Saldo: {0:N2}")]
    [Arguments("fr-CA", "Solde : {0:N2}")]
    [Arguments("de-AT", "Kontostand: {0:N2}")]
    [Arguments("ja", "Balance: {0:N2}")]
    public void L_When_TheTextIsFormatted_Then_TheManagersCultureFormatsTheArguments(string cultureName, string expectedFormat)
    {
        var culture = Cultures.Get(cultureName);
        LocalizationManager.Current.Culture = culture;

        var balance = L($"Balance: {1234.5:N2}");

        balance.Value.Should().Be(string.Format(culture, expectedFormat, 1234.5));
    }

    [Test]
    public void L_When_FormattedInDanish_Then_DanishSeparatorsAreUsed()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;

        L($"Balance: {1234.5:N2}").Value.Should().Be("Saldo: 1.234,50");
    }

    [Test]
    [Arguments(1L, "1 apple")]
    [Arguments(0L, "0 apples")]
    [Arguments(2L, "2 apples")]
    public void LN_When_ThereIsNoTranslation_Then_TheEnglishRuleChoosesTheMsgid(long count, string expected)
    {
        LocalizationManager.Current.Culture = Cultures.Danish;

        LN($"{count} apple", $"{count} apples", count).Value.Should().Be(expected);
    }

    [Test]
    public void LN_When_TheDomainIsNotRegistered_Then_TheEnglishRuleChoosesTheMsgid()
    {
        var manager = new LocalizationManager(Cultures.Danish);

        manager.Plural("Test.Unregistered", "{0} file", "{0} files", 1).Value.Should().Be("1 file");
        manager.Plural("Test.Unregistered", "{0} file", "{0} files", 7).Value.Should().Be("7 files");
    }
}
