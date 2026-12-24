// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EmbeddedCatalogSourceTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Sources;

using System;
using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Development.SampleLibrary;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Resource names and matching of <see cref="EmbeddedCatalogSource"/>. This assembly embeds Catalogs/*.mo and Sources/Catalogs/**.
/// </summary>
public class EmbeddedCatalogSourceTest
{
    private static readonly EmbeddedCatalogSource Source = new(typeof(EmbeddedCatalogSourceTest).Assembly);

    [Test]
    public void ResourceNames_When_Embedded_Then_TheyAreTheProjectRelativePaths()
    {
        var names = typeof(EmbeddedCatalogSourceTest).Assembly.GetManifestResourceNames().Where(x => x.StartsWith("Sundew.GetText.Catalogs/", StringComparison.Ordinal));

        names.Should().BeEquivalentTo(
            "Sundew.GetText.Catalogs/Catalogs/da.mo",
            "Sundew.GetText.Catalogs/Catalogs/de.mo",
            "Sundew.GetText.Catalogs/Catalogs/fr.mo",
            "Sundew.GetText.Catalogs/Catalogs/ru.mo",
            "Sundew.GetText.Catalogs/Sources/Catalogs/Locales/da/Messages.mo",
            "Sundew.GetText.Catalogs/Sources/Catalogs/Gnu/fr_CA/LC_MESSAGES/Messages.mo",
            "Sundew.GetText.Catalogs/Locales/da/Both.mo",
            "Sundew.GetText.Catalogs/Locales/da/Both.po",
            "Sundew.GetText.Catalogs/Locales/fr_CA/LC_MESSAGES/Both.po",
            "Sundew.GetText.Catalogs/Live/da/Live.po");
    }

    [Test]
    public void TryLoad_When_TheFileIsNamedAfterTheCulture_Then_ItIsUsedForAnyDomain()
    {
        var catalog = Source.TryLoad(TestCatalogData.TestDomain, "da");

        catalog.Should().NotBeNull();
        catalog!.GetString("Open").Should().Be("Åbn");
    }

    [Test]
    public void TryLoad_When_TheFileIsNamedAfterTheDomainBehindLeadingFolders_Then_ItIsMatchedByPathSuffix()
    {
        Source.TryLoad(TestCatalogData.MessagesDomain, "da")!.GetString("Open").Should().Be("Åbn (Messages)");
    }

    [Test]
    public void TryLoad_When_TheGnuLayoutWithAnUnderscoreIsUsed_Then_ItIsMatched()
    {
        Source.TryLoad(TestCatalogData.MessagesDomain, "fr-CA")!.GetString("Open").Should().Be("Ouvrir (Messages, fr-CA)");
    }

    [Test]
    public void TryLoad_When_NoResourceMatches_Then_NullIsReturned()
    {
        Source.TryLoad(TestCatalogData.TestDomain, "ja").Should().BeNull();
        new EmbeddedCatalogSource(typeof(LocalizationManager).Assembly).TryLoad("Sundew.GetText", "da").Should().BeNull();
    }

    [Test]
    [Arguments("Both", "da", "Åbn (po)")]
    [Arguments("Both", "fr-CA", "Ouvrir (po, fr-CA)")]
    public void TryLoad_When_APoIsEmbedded_Then_ItIsFoundAtTheSamePlacesAndBeforeTheMo(string domain, string cultureName, string expected)
    {
        Source.TryLoad(domain, cultureName)!.GetString("Open").Should().Be(expected);
    }

    [Test]
    public void TryLoad_When_ThePoIsNamedAfterTheCulture_Then_ItIsUsedForAnyDomain()
    {
        var assembly = new FakeAssembly("en", "Locales/sv.po");

        new EmbeddedCatalogSource(assembly).TryLoad("Any", "sv")!.GetString("Open").Should().Be("Locales/sv.po");
        GC.KeepAlive(assembly);
    }

    [Test]
    [Arguments(TestCatalogData.TestDomain, "da de fr ru")]
    [Arguments(TestCatalogData.MessagesDomain, "da de fr fr-CA ru")]
    [Arguments("Both", "da de fr fr-CA ru")]
    public void GetCultureNames_When_CatalogsAreEmbedded_Then_ThoseOfTheDomainAndThoseForAnyDomainAreNamed(string domain, string expected)
    {
        Source.GetCultureNames(domain).Should().Equal(expected.Split(' '));
    }

    [Test]
    public void Equals_When_TheAssemblyIsTheSame_Then_TheSourcesAreEqual()
    {
        var same = new EmbeddedCatalogSource(typeof(EmbeddedCatalogSourceTest).Assembly);
        var other = new EmbeddedCatalogSource(typeof(FileDialog).Assembly);

        same.Should().Be(Source);
        same.GetHashCode().Should().Be(Source.GetHashCode());
        other.Should().NotBe(Source);
    }
}
