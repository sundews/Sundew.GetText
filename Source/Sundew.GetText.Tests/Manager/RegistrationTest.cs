// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RegistrationTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Collections.Generic;
using System.IO;
using AwesomeAssertions;
using Sundew.Base.Notifications;
using Sundew.GetText.Loaders;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Catalog registrations (design 5.2). Every test uses a domain of its own, so parallel tests cannot see its registrations. Changing the
/// registrations of a domain that has been looked up refreshes the listened-to texts of every manager, hence the key.
/// </summary>
[NotInParallel("CatalogRefresh")]
public class RegistrationTest
{
    [Test]
    public void RegisterCatalogs_When_TheSameSourceIsRegisteredTwice_Then_NothingThrowsAndTheTextIsTranslated()
    {
        var domain = CreateDomain();
        var manager = new LocalizationManager(Cultures.Danish);
        var source = new DictionaryCatalogSource().Add("da", "Open", "Åbn");

        using var first = LocalizationManager.RegisterCatalogs(domain, source);
        using var second = LocalizationManager.RegisterCatalogs(domain, source);

        manager.GetString(domain, "Open").Should().Be("Åbn");
        second.Dispose();
        manager.GetString(domain, "Open").Should().Be("Åbn");
    }

    [Test]
    public void RegisterCatalogs_When_TwoSourcesAreRegistered_Then_TheNewestWinsAndDisposingItRestoresTheFirst()
    {
        var domain = CreateDomain();
        var manager = new LocalizationManager(Cultures.Danish);
        using var first = LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn").Add("da", "Save", "Gem"));
        manager.GetString(domain, "Open").Should().Be("Åbn");

        var second = LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn nu"));

        manager.GetString(domain, "Open").Should().Be("Åbn nu");
        manager.GetString(domain, "Save").Should().Be("Gem");
        second.Dispose();
        manager.GetString(domain, "Open").Should().Be("Åbn");
        second.Dispose();
        manager.GetString(domain, "Open").Should().Be("Åbn");
    }

    [Test]
    public void RegisterCatalogs_When_TheDomainWasLookedUpBefore_Then_TheMissIsNotCached()
    {
        var domain = CreateDomain();
        var manager = new LocalizationManager(Cultures.Danish);
        manager.GetString(domain, "Open").Should().Be("Open");

        using var registration = LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn"));

        manager.GetString(domain, "Open").Should().Be("Åbn");
    }

    [Test]
    public void RegisterCatalogs_When_AListenedTextWasLookedUpBefore_Then_ItIsNotifiedOnceAndShowsTheTranslation()
    {
        var domain = CreateDomain();
        var manager = new LocalizationManager(Cultures.Danish);
        var text = manager.Text(domain, "Open");
        text.Value.Should().Be("Open");
        var values = new List<string>();
        text.PropertyChanged += (_, _) => values.Add(text.Value);
        var listener = Listener.Attach(manager);

        using var registration = LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn"));

        values.Should().Equal("Åbn");
        listener.Events.Should().BeEmpty("a registration does not change the language");
    }

    [Test]
    public void RegisterCatalogs_When_TheDomainWasNeverLookedUp_Then_NothingIsRaised()
    {
        var seenDomain = CreateDomain();
        var unseenDomain = CreateDomain();
        var manager = new LocalizationManager(Cultures.Danish);
        var text = manager.Text(seenDomain, "Open");
        text.Value.Should().Be("Open");
        var notifications = 0;
        text.PropertyChanged += (_, _) => notifications++;
        var listener = Listener.Attach(manager);

        using var registration = LocalizationManager.RegisterCatalogs(unseenDomain, new DictionaryCatalogSource().Add("da", "Open", "Åbn"));

        notifications.Should().Be(0);
        listener.Events.Should().BeEmpty();
        manager.GetString(unseenDomain, "Open").Should().Be("Åbn");
    }

    [Test]
    public void RegisterCatalogs_When_TheSourceThrows_Then_TheMsgidIsReturned()
    {
        var domain = CreateDomain();
        var manager = new LocalizationManager(Cultures.Danish);
        var source = new DictionaryCatalogSource { Failure = new CatalogLoadingException("broken") }.Add("da", "Open", "Åbn");
        using var registration = LocalizationManager.RegisterCatalogs(domain, source);

        manager.GetString(domain, "Open").Should().Be("Open");
        manager.Text(domain, "Open").Value.Should().Be("Open");
    }

    [Test]
    public void RegisterCatalogs_When_TheSourceThrowsAnIOException_Then_TheMsgidIsReturned()
    {
        var domain = CreateDomain();
        var manager = new LocalizationManager(Cultures.Danish);
        var source = new DictionaryCatalogSource { Failure = new IOException("unreadable") };
        using var registration = LocalizationManager.RegisterCatalogs(domain, source);

        manager.Plural(domain, "{0} file", "{0} files", 2).Value.Should().Be("2 files");
    }

    [Test]
    public void RegisterCatalogs_When_TheSourceThrowsAnUnforeseenException_Then_TheMsgidIsReturned()
    {
        // Review wf8: only a list of exception types counted as a failed load, so a custom source that threw anything else broke every lookup.
        var domain = CreateDomain();
        var manager = new LocalizationManager(Cultures.Danish);
        var source = new DictionaryCatalogSource { Failure = new InvalidOperationException("custom source") }.Add("da", "Open", "Åbn");
        using var registration = LocalizationManager.RegisterCatalogs(domain, source);
        var preview = new LocalizationManager(Cultures.Danish, new Dictionary<string, ICatalogSource> { [domain] = source });

        manager.GetString(domain, "Open").Should().Be("Open");
        manager.Text(domain, "Open").Value.Should().Be("Open");
        preview.Text(domain, "Open").Value.Should().Be("Open");
    }

    [Test]
    public void Overrides_When_GivenToOneManager_Then_OtherManagersUseTheSharedRegistrations()
    {
        var domain = CreateDomain();
        using var registration = LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn"));
        var preview = new LocalizationManager(
            Cultures.Danish,
            new Dictionary<string, ICatalogSource> { [domain] = new DictionaryCatalogSource().Add("da", "Open", "Åbn (eksempel)") });
        var other = new LocalizationManager(Cultures.Danish);

        preview.GetString(domain, "Open").Should().Be("Åbn (eksempel)");
        other.GetString(domain, "Open").Should().Be("Åbn");
        preview.GetString(Texts.Domain, "Open").Should().Be("Åbn");
    }

    [Test]
    public void RegisterCatalogs_When_TheDomainIsEmptyOrTheSourceNull_Then_ArgumentsAreValidated()
    {
        var act = () => LocalizationManager.RegisterCatalogs(string.Empty, new DictionaryCatalogSource());
        var nullSource = () => LocalizationManager.RegisterCatalogs(CreateDomain(), null!);

        act.Should().Throw<ArgumentException>();
        nullSource.Should().Throw<ArgumentNullException>();
    }

    private static string CreateDomain()
    {
        return "Test." + Guid.NewGuid().ToString("N");
    }

    private sealed class Listener : INotificationOwner
    {
        public List<string> Events { get; } = new();

        public Subscriptions TargetSubscriptions { get; } = new();

        public static Listener Attach(LocalizationManager manager)
        {
            var listener = new Listener();
            manager.PropertyChanged += (_, e) => listener.Events.Add("PropertyChanged(" + e.PropertyName + ")");
            manager.LanguageChanged.Subscribe(
                (_, _, _) =>
                {
                    listener.Events.Add("LanguageChanged");
                    return default;
                },
                listener);
            return listener;
        }
    }
}
