// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ListenerExceptionTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base.Notifications;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// One failing listener must not stop a language change from reaching the others (design 5.4 and 5.6).
/// </summary>
[NotInParallel("CatalogRefresh")]
public class ListenerExceptionTest
{
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da");
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr");

    [Test]
    public void Culture_When_OnePropertyChangedHandlerThrows_Then_OtherTextsAreRefreshedAndTheExceptionIsRethrown()
    {
        var domain = CreateDomain();
        var manager = new LocalizationManager(Danish);
        var first = manager.Text(domain, "Open");
        var middle = manager.Text(domain, "Save");
        var last = manager.Text(domain, "Close");
        var notified = new List<string>();
        first.PropertyChanged += (_, _) => notified.Add(first.Value);
        middle.PropertyChanged += (_, _) => throw new InvalidOperationException("middle");
        last.PropertyChanged += (_, _) => notified.Add(last.Value);
        first.Value.Should().Be("Åbn");

        var act = () => manager.Culture = French;

        act.Should().Throw<InvalidOperationException>().WithMessage("middle");
        manager.Culture.Should().BeSameAs(French);
        notified.Should().Equal("Ouvrir", "Fermer");
        middle.Value.Should().Be("Enregistrer");
    }

    [Test]
    public void Culture_When_ApplicationLanguageChangedHandlerThrows_Then_LiveTextsAreStillRefreshed()
    {
        var domain = CreateDomain();
        var manager = new LocalizationManager(Danish);
        var owner = new Owner();
        manager.LanguageChanged.Subscribe((_, _, _) => throw new InvalidOperationException("application"), owner);
        var text = manager.Text(domain, "Open");
        var notified = new List<string>();
        text.PropertyChanged += (_, _) => notified.Add(text.Value);

        var act = () => manager.Culture = French;

        act.Should().Throw<InvalidOperationException>().WithMessage("application");
        notified.Should().Equal("Ouvrir");
        GC.KeepAlive(owner);
    }

    [Test]
    public void Culture_When_ALanguageChangedSubscriberThrows_Then_TheLaterSubscribersAreStillNotified()
    {
        // Review wf8: DelegateEvent stops at the first handler that throws, so the subscribers after it were never called, although the
        // Culture docs promise that every listener is notified. Review wf10: a subscriber that continues asynchronously is not awaited
        // (awaiting it deadlocked a UI thread), so its exception is traced instead of rethrown.
        var third = "third " + Guid.NewGuid().ToString("N");
        using var trace = new TraceRecorder(third);
        var manager = new LocalizationManager(Danish);
        var owner = new Owner();
        var notified = new List<string>();
        manager.LanguageChanged.Subscribe((_, _, _) => throw new InvalidOperationException("first"), owner);
        manager.LanguageChanged.Subscribe((e, _, _) => Record("second", e), owner);
        manager.LanguageChanged.Subscribe((_, _, _) => new ValueTask(Task.Run(() => throw new InvalidOperationException(third))), owner);
        manager.LanguageChanged.Subscribe((_, _, _) => throw new InvalidOperationException("fourth"), owner);
        manager.LanguageChanged.Subscribe((e, _, _) => Record("fifth", e), owner);

        var act = () => manager.Culture = French;

        act.Should().Throw<AggregateException>().Which.InnerExceptions.Select(x => x.Message).Should().Equal("first", "fourth");
        notified.Should().Equal("second fr", "fifth fr");
        System.Threading.SpinWait.SpinUntil(() => trace.Messages.Count != 0, TimeSpan.FromSeconds(10)).Should().BeTrue();
        trace.Messages.Should().ContainSingle().Which.Should().Contain("LanguageChanged subscriber threw");
        GC.KeepAlive(owner);

        ValueTask Record(string name, LanguageChanged e)
        {
            notified.Add(name + " " + e.Culture.Name);
            return default;
        }
    }

    [Test]
    public void Culture_When_TwoListenersThrow_Then_AnAggregateExceptionIsThrown()
    {
        var domain = CreateDomain();
        var manager = new LocalizationManager(Danish);
        var owner = new Owner();
        manager.LanguageChanged.Subscribe((_, _, _) => throw new InvalidOperationException("application"), owner);
        var text = manager.Text(domain, "Open");
        text.PropertyChanged += (_, _) => throw new InvalidOperationException("text");
        var cultureNotified = 0;
        manager.PropertyChanged += (_, e) => cultureNotified += e.PropertyName == nameof(LocalizationManager.Culture) ? 1 : 0;

        var act = () => manager.Culture = French;

        act.Should().Throw<AggregateException>().Which.InnerExceptions.Should().HaveCount(2);
        cultureNotified.Should().Be(1);
        text.Value.Should().Be("Ouvrir");
        GC.KeepAlive(owner);
    }

    [Test]
    public void Culture_When_AnObserverThrows_Then_TheNextObserverOfTheSameTextIsNotified()
    {
        var domain = CreateDomain();
        var manager = new LocalizationManager(Danish);
        var text = manager.Text(domain, "Open");
        var received = new List<string>();
        using var throwing = text.Subscribe(new Observer(value =>
        {
            if (value == "Ouvrir")
            {
                throw new InvalidOperationException("observer");
            }
        }));
        using var next = text.Subscribe(new Observer(received.Add));

        var act = () => manager.Culture = French;

        act.Should().Throw<InvalidOperationException>().WithMessage("observer");
        received.Should().Equal("Åbn", "Ouvrir");
    }

    [Test]
    public void RegisterCatalogs_When_AListenerThrowsDuringTheRefresh_Then_RegistrationDoesNotThrowAndTheTextIsUpdated()
    {
        var domain = "Test." + Guid.NewGuid().ToString("N");
        var manager = new LocalizationManager(Danish);
        var text = manager.Text(domain, "Open");
        text.Value.Should().Be("Open");
        var notifications = 0;
        text.PropertyChanged += (_, _) =>
        {
            notifications++;
            throw new InvalidOperationException("late");
        };

        using var registration = LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn"));

        notifications.Should().Be(1);
        text.Value.Should().Be("Åbn");
    }

    [Test]
    public async Task Culture_When_ChangedOnAnotherThread_Then_TheSetterStillCollectsTheExceptionsOfInlineListeners()
    {
        var domain = CreateDomain();
        var manager = new LocalizationManager(Danish);
        var text = await Task.Run(() =>
        {
            var created = manager.Text(domain, "Open");
            created.PropertyChanged += (_, _) => throw new InvalidOperationException("worker");
            return created;
        });

        var act = () => Task.Run(() => manager.Culture = French);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("worker");
        text.Value.Should().Be("Ouvrir");
    }

    [Test]
    public void Culture_When_ALocalizationInvalidatedSubscriberThrows_Then_LanguageChangedAndPropertyChangedStillRunAndTheSetterRethrows()
    {
        var domain = CreateDomain();
        var manager = new LocalizationManager(Danish);
        var owner = new Owner();
        var notified = new List<string>();
        var text = manager.Text(domain, "Open");
        text.PropertyChanged += (_, _) => notified.Add("text " + text.Value);
        manager.LocalizationInvalidated.Subscribe((_, _, _) => throw new InvalidOperationException("invalidated"), owner);
        manager.LocalizationInvalidated.Subscribe((e, _, _) => Record("later invalidated " + e.Culture.Name), owner);
        manager.LanguageChanged.Subscribe((e, _, _) => Record("language " + e.Culture.Name), owner);
        manager.PropertyChanged += (_, e) => notified.Add("property " + e.PropertyName);

        var act = () => manager.Culture = French;

        act.Should().Throw<InvalidOperationException>().WithMessage("invalidated");
        manager.Culture.Should().BeSameAs(French);
        notified.Should().Equal("text Ouvrir", "later invalidated fr", "language fr", "property Culture");
        GC.KeepAlive(owner);

        ValueTask Record(string entry)
        {
            notified.Add(entry);
            return default;
        }
    }

    [Test]
    public void RegisterCatalogs_When_ALocalizationInvalidatedSubscriberThrows_Then_RegistrationDoesNotThrowAndTheLaterSubscribersAndLiveTextsAreRefreshed()
    {
        var domain = "Test." + Guid.NewGuid().ToString("N");
        var manager = new LocalizationManager(Danish);
        var owner = new Owner();
        var notified = new List<string>();
        var text = manager.Text(domain, "Open");
        text.Value.Should().Be("Open");
        text.PropertyChanged += (_, _) => notified.Add("text " + text.Value);
        manager.LocalizationInvalidated.Subscribe((e, _, _) => e.Domains.Contains(domain) ? throw new InvalidOperationException("invalidated") : default, owner);
        manager.LocalizationInvalidated.Subscribe((e, _, _) => e.Domains.Contains(domain) ? Record("later " + e.Reason) : default, owner);

        var act = () => LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn"));

        using var registration = act.Should().NotThrow().Subject;
        notified.Should().Equal("text Åbn", "later CatalogsChanged");
        text.Value.Should().Be("Åbn");
        GC.KeepAlive(owner);

        ValueTask Record(string entry)
        {
            notified.Add(entry);
            return default;
        }
    }

    private static string CreateDomain()
    {
        var domain = "Test." + Guid.NewGuid().ToString("N");
        var source = new DictionaryCatalogSource()
            .Add("da", "Open", "Åbn").Add("da", "Save", "Gem").Add("da", "Close", "Luk")
            .Add("fr", "Open", "Ouvrir").Add("fr", "Save", "Enregistrer").Add("fr", "Close", "Fermer");
        LocalizationManager.RegisterCatalogs(domain, source);
        return domain;
    }

    private sealed class Owner : INotificationOwner
    {
        public Subscriptions TargetSubscriptions { get; } = new();
    }

    private sealed class Observer : IObserver<string>
    {
        private readonly Action<string> onNext;

        public Observer(Action<string> onNext)
        {
            this.onNext = onNext;
        }

        public void OnCompleted()
        {
        }

        public void OnError(Exception error)
        {
        }

        public void OnNext(string value)
        {
            this.onNext(value);
        }
    }
}
