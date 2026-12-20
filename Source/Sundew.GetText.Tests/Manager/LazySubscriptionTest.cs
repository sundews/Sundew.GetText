// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LazySubscriptionTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using AwesomeAssertions;
using Sundew.Base.Notifications;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// A live translation subscribes to its manager only while something listens, and its value is current on every read (design 5.6, decision 2).
/// </summary>
[NotInParallel("CatalogRefresh")]
public class LazySubscriptionTest
{
    [Test]
    public void PropertyChanged_When_HandlersAreAddedAndRemoved_Then_TheTextSubscribesOnlyWhileOneIsAttached()
    {
        var text = new LocalizationManager(Cultures.Danish).Text(Texts.Domain, "Open");
        SubscriptionCount(text).Should().Be(0);
        PropertyChangedEventHandler first = (_, _) => { };
        PropertyChangedEventHandler second = (_, _) => { };

        text.PropertyChanged += first;
        SubscriptionCount(text).Should().Be(1);
        text.PropertyChanged += second;
        SubscriptionCount(text).Should().Be(1);
        text.PropertyChanged -= first;
        SubscriptionCount(text).Should().Be(1);
        text.PropertyChanged -= second;

        SubscriptionCount(text).Should().Be(0);
    }

    [Test]
    public void Subscribe_When_ObserversAreAddedAndDisposed_Then_TheTextSubscribesOnlyWhileOneIsAttached()
    {
        var plural = new LocalizationManager(Cultures.Danish).Plural(Texts.Domain, "{0} file", "{0} files", 2);
        SubscriptionCount(plural).Should().Be(0);
        var values = new List<string>();

        var first = plural.Subscribe(new DelegateObserver(values.Add));
        SubscriptionCount(plural).Should().Be(1);
        var second = plural.Subscribe(new DelegateObserver(_ => { }));
        first.Dispose();
        first.Dispose();
        SubscriptionCount(plural).Should().Be(1);
        second.Dispose();

        SubscriptionCount(plural).Should().Be(0);
        values.Should().Equal("2 filer");
    }

    [Test]
    public void Value_When_TheCultureChangedWhileNobodyListened_Then_ItIsCurrentOnReadAndNothingWasRaised()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var text = manager.Text(Texts.Domain, "Open");
        var notifications = 0;
        PropertyChangedEventHandler handler = (_, _) => notifications++;
        text.PropertyChanged += handler;
        text.PropertyChanged -= handler;

        manager.Culture = Cultures.French;

        notifications.Should().Be(0);
        text.Value.Should().Be("Ouvrir");
    }

    [Test]
    public void Subscribe_When_AttachedAfterAChange_Then_TheObserverGetsTheCurrentValue()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var text = manager.Text(Texts.Domain, "Open");
        text.Value.Should().Be("Åbn");
        manager.Culture = Cultures.French;
        var values = new List<string>();

        using var subscription = text.Subscribe(new DelegateObserver(values.Add));
        manager.Culture = Cultures.German;

        values.Should().Equal("Ouvrir", "Öffnen");
    }

    [Test]
    public void Value_When_ACatalogIsRegisteredAfterTheTextWasRead_Then_TheNextReadShowsIt()
    {
        var domain = "Test." + Guid.NewGuid().ToString("N");
        var manager = new LocalizationManager(Cultures.Danish);
        var text = manager.Text(domain, "Open");
        text.Value.Should().Be("Open");

        using var registration = LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn"));

        text.Value.Should().Be("Åbn");
    }

    [Test]
    public void Text_When_Created_Then_NothingIsLookedUpUntilTheFirstRead()
    {
        var domain = "Test." + Guid.NewGuid().ToString("N");
        var source = new DictionaryCatalogSource().Add("da", "Open", "Åbn");
        using var registration = LocalizationManager.RegisterCatalogs(domain, source);
        var manager = new LocalizationManager(Cultures.Danish);

        var text = manager.Text(domain, "Open");
        source.LoadCount.Should().Be(0);

        text.Value.Should().Be("Åbn");
        source.LoadCount.Should().Be(1);
    }

    private static int SubscriptionCount(INotificationOwner owner)
    {
        return owner.TargetSubscriptions.Count;
    }
}
