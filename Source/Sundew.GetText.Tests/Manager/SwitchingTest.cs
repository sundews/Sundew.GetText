// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SwitchingTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Collections.Generic;
using System.Globalization;
using AwesomeAssertions;
using Sundew.Base.Notifications;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// A language change reaches the live translations the generated shorthand created (plan: switching).
/// </summary>
[NotInParallel("CatalogRefresh")]
public class SwitchingTest
{
    [Test]
    public void L_When_TheCultureChanges_Then_TheSameObjectFollows()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var open = L("Open");
        open.Value.Should().Be("Åbn");

        LocalizationManager.Current.Culture = Cultures.French;
        open.Value.Should().Be("Ouvrir");

        LocalizationManager.Current.Culture = Cultures.Danish;
        open.Value.Should().Be("Åbn");
    }

    [Test]
    public void LC_When_TheCultureChanges_Then_TheContextTranslationFollows()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var open = LC("Menu", "Open");
        open.Value.Should().Be("Åbn (menu)");
        open.Context.Should().Be("Menu");

        LocalizationManager.Current.Culture = Cultures.French;

        open.Value.Should().Be("Ouvrir (menu)");
    }

    [Test]
    public void LN_When_TheCultureChanges_Then_ThePluralFollows()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var count = 3;
        var files = LN($"{count} file", $"{count} files", count);
        files.Value.Should().Be("3 filer");

        LocalizationManager.Current.Culture = Cultures.French;

        files.Value.Should().Be("3 fichiers");
    }

    [Test]
    public void LNC_When_TheCultureChanges_Then_TheContextPluralFollows()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var count = 1;
        var files = LNC("Disk", $"{count} file", $"{count} files", count);
        files.Value.Should().Be("1 fil på disken");

        LocalizationManager.Current.Culture = Cultures.French;

        files.Value.Should().Be("1 fichier sur le disque");
    }

    [Test]
    public void PropertyChanged_When_TheCultureChanges_Then_ItIsRaisedOncePerChange()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var open = L("Open");
        var values = new List<string>();
        open.PropertyChanged += (_, e) =>
        {
            e.PropertyName.Should().Be(nameof(LocalizedText.Value));
            values.Add(open.Value);
        };

        LocalizationManager.Current.Culture = Cultures.French;
        LocalizationManager.Current.Culture = Cultures.German;
        LocalizationManager.Current.Culture = Cultures.Danish;

        values.Should().Equal("Ouvrir", "Öffnen", "Åbn");
    }

    [Test]
    public void PropertyChanged_When_TheSameCultureInstanceIsSetAgain_Then_NothingIsRaised()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var open = L("Open");
        var notifications = 0;
        open.PropertyChanged += (_, _) => notifications++;

        LocalizationManager.Current.Culture = Cultures.Danish;

        notifications.Should().Be(0);
    }

    [Test]
    public void GetString_When_TheCultureChanges_Then_OneShotsUseTheNewCulture()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;
        manager.GetString(Texts.Domain, "Open").Should().Be("Åbn");
        manager.GetParticularString(Texts.Domain, "Menu", "Open").Should().Be("Åbn (menu)");
        manager.GetPluralString(Texts.Domain, "{0} file", "{0} files", 2).Should().Be("2 filer");

        manager.Culture = Cultures.French;

        manager.GetString(Texts.Domain, "Open").Should().Be("Ouvrir");
        manager.GetParticularPluralString(Texts.Domain, "Disk", "{0} file", "{0} files", 0).Should().Be("0 fichier sur le disque");
    }

    [Test]
    public void ManagerPropertyChanged_When_TheCultureChanges_Then_CultureIsRaisedOncePerChangeAndNotForTheSameInstance()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;
        var cultures = new List<CultureInfo>();
        manager.PropertyChanged += (sender, e) =>
        {
            sender.Should().BeSameAs(manager);
            e.PropertyName.Should().Be(nameof(LocalizationManager.Culture));
            cultures.Add(manager.Culture);
        };

        manager.Culture = Cultures.French;
        manager.Culture = Cultures.French;
        manager.Culture = Cultures.Danish;

        cultures.Should().Equal(Cultures.French, Cultures.Danish);
    }

    [Test]
    public void LanguageChanged_When_TheCultureChanges_Then_TheApplicationEventIsRaisedWithTheManagerAndCulture()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;
        var owner = new Owner();
        var received = new List<LanguageChanged>();
        manager.LanguageChanged.Subscribe(
            (languageChanged, _, _) =>
            {
                received.Add(languageChanged);
                return default;
            },
            owner);

        manager.Culture = Cultures.French;

        received.Should().ContainSingle().Which.Should().Be(new LanguageChanged(manager, Cultures.French));
        GC.KeepAlive(owner);
    }

    private sealed class Owner : INotificationOwner
    {
        public Subscriptions TargetSubscriptions { get; } = new();
    }
}
