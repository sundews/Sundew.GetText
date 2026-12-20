// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DomainsTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using AwesomeAssertions;
using Sundew.GetText.Development.SampleLibrary;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Each assembly has its own domain, and one language change reaches every library (plan: Managers, libraries and tests).
/// </summary>
public class DomainsTest
{
    [Test]
    public void Domain_When_Generated_Then_ItIsTheAssemblyName()
    {
        Texts.Domain.Should().Be(TestCatalogData.TestDomain);
        Texts.Domain.Should().Be(typeof(DomainsTest).Assembly.GetName().Name);
        FileDialog.Domain.Should().Be(TestCatalogData.LibraryDomain);
    }

    [Test]
    public void L_When_TheLibraryTranslatesTheSameText_Then_EachDomainUsesItsOwnCatalog()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;

        L("Open").Value.Should().Be("Åbn");
        FileDialog.OpenTitle().Value.Should().Be("Åbn fil");
    }

    [Test]
    public void Culture_When_Changed_Then_OneSwitchUpdatesTheAppAndTheLibrary()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var app = L("Open");
        var library = FileDialog.OpenTitle();
        var libraryPlural = FileDialog.FilesSelected(2);
        app.Value.Should().Be("Åbn");
        library.Value.Should().Be("Åbn fil");
        libraryPlural.Value.Should().Be("2 filer valgt");

        LocalizationManager.Current.Culture = Cultures.French;

        app.Value.Should().Be("Ouvrir");
        library.Value.Should().Be("Ouvrir le fichier");
        libraryPlural.Value.Should().Be("2 fichiers sélectionnés");
    }

    [Test]
    public void For_When_AnExplicitManagerIsGiven_Then_ItIsUsedInsteadOfCurrent()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var preview = new LocalizationManager(Cultures.French);

        var open = For(preview).L("Open");

        open.Manager.Should().BeSameAs(preview);
        open.Domain.Should().Be(Texts.Domain);
        open.Value.Should().Be("Ouvrir");
        For(preview).LC("Menu", "Open").Value.Should().Be("Ouvrir (menu)");
        For(preview).LN("{0} file", "{0} files", 2).Value.Should().Be("2 fichiers");
        FileDialog.OpenWith(preview).Should().Be("Ouvrir le fichier");
        L("Open").Value.Should().Be("Åbn");
    }

    [Test]
    public void L_When_GivenALocalizableText_Then_TheDeclaringDomainIsUsed()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var own = Localizable("Menu", "Open");

        own.Should().Be(new LocalizableText(Texts.Domain, "Menu", "Open"));
        own.ToString().Should().Be("Open");
        L(own).Value.Should().Be("Åbn (menu)");
        L(FileDialog.OpenCaption).Value.Should().Be("Åbn fil");
        L(FileDialog.OpenCaption).Domain.Should().Be(FileDialog.Domain);
    }

    [Test]
    public void TryGetDomain_When_TheLibraryRegisteredEmbeddedCatalogs_Then_ItsDomainIsReturned()
    {
        // Loads the library's assembly; its module initializer may not have run yet, which TryGetDomain handles under JIT (design 5.2).
        typeof(Connection).Assembly.GetName().Name.Should().Be(TestCatalogData.LibraryDomain);

        LocalizationManager.TryGetDomain(TestCatalogData.LibraryDomain, out var libraryDomain).Should().BeTrue();
        LocalizationManager.TryGetDomain(TestCatalogData.TestDomain, out var testDomain).Should().BeTrue();

        libraryDomain.Should().Be(FileDialog.Domain);
        testDomain.Should().Be(Texts.Domain);
        LocalizationManager.TryGetDomain("Sundew.GetText.NoSuchAssembly", out _).Should().BeFalse();
    }

    [Test]
    public void LocalizedEnum_When_DeclaredInTheLibrary_Then_TheLibrarysDomainTranslatesIt()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;

        LocalizationManager.Current.GetEnumString(Connection.Disconnected).Should().Be("Ikke forbundet");
        FileDialog.ConnectionStatus(Connection.Connected).Value.Should().Be("Forbindelse: Forbundet");
        L($"Status: {Connection.Disconnected}").Value.Should().Be("Tilstand: Ikke forbundet");
    }
}
