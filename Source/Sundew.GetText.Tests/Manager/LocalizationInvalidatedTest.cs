// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationInvalidatedTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using AwesomeAssertions;
using Sundew.Base.Notifications;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// <see cref="LocalizationManager.LocalizationInvalidated"/> is raised for culture changes and for late catalog registrations, and the
/// live translations listen to it; <see cref="LocalizationManager.LanguageChanged"/> stays culture-only (decision 8, follow-up design 6).
/// </summary>
[NotInParallel("CatalogRefresh")]
public class LocalizationInvalidatedTest
{
    [Test]
    public void Culture_When_Changed_Then_LocalizationInvalidatedLanguageChangedAndPropertyChangedAreRaisedInThatOrder()
    {
        var domain = CreateDomain();
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var order = new List<string>();
        var text = manager.Text(domain, "Open");
        text.PropertyChanged += (_, _) => order.Add("LiveText " + text.Value);
        manager.LocalizationInvalidated.Subscribe((_, _, _) => Record("Invalidated"), owner);
        manager.LanguageChanged.Subscribe((_, _, _) => Record("LanguageChanged"), owner);
        manager.PropertyChanged += (_, e) => order.Add("PropertyChanged " + e.PropertyName);

        manager.Culture = Cultures.French;

        order.Should().Equal("LiveText Ouvrir", "Invalidated", "LanguageChanged", "PropertyChanged Culture");
        GC.KeepAlive(owner);

        System.Threading.Tasks.ValueTask Record(string name)
        {
            order.Add(name);
            return default;
        }
    }

    [Test]
    public void Culture_When_Changed_Then_ThePayloadSaysCultureChangedWithNoDomains()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var received = new List<LocalizationInvalidated>();
        manager.LocalizationInvalidated.Subscribe((e, _, _) => Add(received, e), owner);

        manager.Culture = Cultures.French;

        received.Should().ContainSingle().Which.Should().Be(new LocalizationInvalidated(manager, Cultures.French, LocalizationInvalidationReason.CultureChanged, Array.Empty<string>()));
        GC.KeepAlive(owner);
    }

    [Test]
    public void RegisterCatalogs_When_TheDomainWasLookedUp_Then_LocalizationInvalidatedIsRaisedWithTheDomainAndLanguageChangedIsNot()
    {
        var domain = "Test." + Guid.NewGuid().ToString("N");
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var invalidated = new List<LocalizationInvalidated>();
        var languageChanged = 0;
        var propertyChanged = 0;
        manager.LocalizationInvalidated.Subscribe((e, _, _) => e.Domains.Contains(domain) ? Add(invalidated, e) : default, owner);
        manager.LanguageChanged.Subscribe((_, _, _) => Increment(ref languageChanged), owner);
        manager.PropertyChanged += (_, _) => propertyChanged++;
        var text = manager.Text(domain, "Open");
        text.Value.Should().Be("Open");

        using var registration = LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn"));

        invalidated.Should().Equal(new LocalizationInvalidated(manager, Cultures.Danish, LocalizationInvalidationReason.CatalogsChanged, new[] { domain }));
        languageChanged.Should().Be(0);
        propertyChanged.Should().Be(0);
        text.Value.Should().Be("Åbn");
        GC.KeepAlive(owner);
    }

    [Test]
    public void RegisterCatalogs_When_TheDomainWasNeverLookedUp_Then_LocalizationInvalidatedIsNotRaised()
    {
        var domain = "Test." + Guid.NewGuid().ToString("N");
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var invalidated = new List<LocalizationInvalidated>();
        manager.LocalizationInvalidated.Subscribe((e, _, _) => e.Domains.Contains(domain) ? Add(invalidated, e) : default, owner);

        using var registration = LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn"));

        invalidated.Should().BeEmpty();
        GC.KeepAlive(owner);
    }

    [Test]
    public void Dispose_When_ARegistrationOfALookedUpDomainIsRemoved_Then_LocalizationInvalidatedIsRaised()
    {
        var domain = "Test." + Guid.NewGuid().ToString("N");
        var registration = LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn"));
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var invalidated = new List<LocalizationInvalidated>();
        manager.LocalizationInvalidated.Subscribe((e, _, _) => e.Domains.Contains(domain) ? Add(invalidated, e) : default, owner);
        var text = manager.Text(domain, "Open");
        var notifications = 0;
        text.PropertyChanged += (_, _) => notifications++;
        text.Value.Should().Be("Åbn");

        registration.Dispose();

        invalidated.Should().Equal(new LocalizationInvalidated(manager, Cultures.Danish, LocalizationInvalidationReason.CatalogsChanged, new[] { domain }));
        notifications.Should().Be(1);
        text.Value.Should().Be("Open");
        GC.KeepAlive(owner);
    }

    [Test]
    public void RegisterCatalogs_When_TheManagerOverridesTheDomain_Then_ThatManagerIsNotInvalidated()
    {
        var domain = "Test." + Guid.NewGuid().ToString("N");
        var overriding = new LocalizationManager(Cultures.Danish, new Dictionary<string, ICatalogSource> { [domain] = new DictionaryCatalogSource().Add("da", "Open", "Åben") });
        var shared = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var invalidated = new List<LocalizationManager>();
        overriding.LocalizationInvalidated.Subscribe((e, _, _) => e.Domains.Contains(domain) ? Add(invalidated, e.Manager) : default, owner);
        shared.LocalizationInvalidated.Subscribe((e, _, _) => e.Domains.Contains(domain) ? Add(invalidated, e.Manager) : default, owner);
        overriding.GetString(domain, "Open").Should().Be("Åben");
        shared.GetString(domain, "Open").Should().Be("Open");

        using var registration = LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn"));

        invalidated.Should().Equal(shared);
        overriding.GetString(domain, "Open").Should().Be("Åben");
        shared.GetString(domain, "Open").Should().Be("Åbn");
        GC.KeepAlive(owner);
    }

    [Test]
    public void LocalizationInvalidated_When_TheSubscriberIsCollected_Then_ItIsNotKeptAlive()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var calls = new StrongBox<int>();
        var owner = SubscribeWithUnreferencedOwner(manager, calls);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        manager.Culture = Cultures.French;

        owner.TryGetTarget(out _).Should().BeFalse();
        calls.Value.Should().Be(0);
    }

    [Test]
    public void LocalizationInvalidated_When_ComparedWithTheSameValues_Then_Equal()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var first = new LocalizationInvalidated(manager, CultureInfo.GetCultureInfo("da"), LocalizationInvalidationReason.CatalogsChanged, new[] { "A", "B" });
        var second = new LocalizationInvalidated(manager, CultureInfo.GetCultureInfo("da"), LocalizationInvalidationReason.CatalogsChanged, new List<string> { "A", "B" });

        first.Should().Be(second);
        first.GetHashCode().Should().Be(second.GetHashCode());
        first.Should().NotBe(second with { Domains = new[] { "B", "A" } });
        first.Should().NotBe(second with { Reason = LocalizationInvalidationReason.CultureChanged });
        first.Should().NotBe(second with { Culture = Cultures.French });
        first.Should().NotBe(second with { Manager = new LocalizationManager(Cultures.Danish) });
        first.Equals(null).Should().BeFalse();
    }

    [Test]
    public void Culture_When_SubscribersContinueAsynchronouslyOnAUiThread_Then_TheSetterDoesNotWaitForThem()
    {
        using var context = new SingleThreadSynchronizationContext();
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var continued = new System.Threading.Tasks.TaskCompletionSource<string>(System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);
        manager.LocalizationInvalidated.Subscribe(
            async (e, _, _) =>
            {
                // Continues on the UI thread, after the setter returned: awaiting it there would deadlock.
                await System.Threading.Tasks.Task.Yield();
                continued.TrySetResult(e.Culture.Name);
            },
            owner);
        manager.LanguageChanged.Subscribe(async (_, _, _) => await System.Threading.Tasks.Task.Yield(), owner);

        context.Run(() => manager.Culture = Cultures.French, "set the culture on the UI thread");

        continued.Task.Wait(TimeSpan.FromSeconds(10)).Should().BeTrue();
        continued.Task.Result.Should().Be("fr");
        GC.KeepAlive(owner);
    }

    [Test]
    public void Culture_When_ASubscriberThrowsAfterItsFirstAwait_Then_TheExceptionIsTracedAndNotRethrown()
    {
        var message = "late " + Guid.NewGuid().ToString("N");
        using var trace = new TraceRecorder(message);
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        manager.LocalizationInvalidated.Subscribe(
            async (_, _, _) =>
            {
                await System.Threading.Tasks.Task.Yield();
                throw new InvalidOperationException(message);
            },
            owner);

        var act = () => manager.Culture = Cultures.French;

        act.Should().NotThrow();
        System.Threading.SpinWait.SpinUntil(() => trace.Messages.Count != 0, TimeSpan.FromSeconds(10)).Should().BeTrue();
        trace.Messages.Should().ContainSingle().Which.Should().Contain("LocalizationInvalidated subscriber threw");
        GC.KeepAlive(owner);
    }

    [Test]
    public void Culture_When_ASubscriberSetsItAgainWhileTheChangeIsDelivered_Then_LanguageChangedAndPropertyChangedAreRaisedOnlyForTheNewerCulture()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var order = new List<string>();
        manager.LocalizationInvalidated.Subscribe(
            (e, _, _) =>
            {
                order.Add("Invalidated " + e.Culture.Name);
                if (ReferenceEquals(e.Culture, Cultures.French))
                {
                    manager.Culture = Cultures.German;
                }

                return default;
            },
            owner);
        manager.LanguageChanged.Subscribe((e, _, _) => Add(order, "LanguageChanged " + e.Culture.Name), owner);
        manager.PropertyChanged += (_, e) => order.Add("PropertyChanged " + e.PropertyName + " " + manager.Culture.Name);

        manager.Culture = Cultures.French;

        manager.Culture.Should().BeSameAs(Cultures.German);
        order.Should().Equal("Invalidated fr", "Invalidated de", "LanguageChanged de", "PropertyChanged Culture de");
        GC.KeepAlive(owner);
    }

    [Test]
    public void RegisterCatalogs_When_ASubscriberWritesIntoTheDomains_Then_TheyAreReadOnly()
    {
        var domain = "Test." + Guid.NewGuid().ToString("N");
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var received = new List<IReadOnlyList<string>>();
        manager.LocalizationInvalidated.Subscribe((e, _, _) => e.Domains.Contains(domain) ? Add(received, e.Domains) : default, owner);
        manager.GetString(domain, "Open");

        using var registration = LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn"));

        var domains = received.Should().ContainSingle().Subject;
        var act = () => ((IList<string>)domains)[0] = "Changed";
        act.Should().Throw<NotSupportedException>();
        domains.Should().Equal(domain);
        GC.KeepAlive(owner);
    }

    private static string CreateDomain()
    {
        var domain = "Test." + Guid.NewGuid().ToString("N");
        LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn").Add("fr", "Open", "Ouvrir"));
        return domain;
    }

    private static System.Threading.Tasks.ValueTask Add<T>(List<T> list, T item)
    {
        list.Add(item);
        return default;
    }

    private static System.Threading.Tasks.ValueTask Increment(ref int value)
    {
        value++;
        return default;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<Owner> SubscribeWithUnreferencedOwner(LocalizationManager manager, StrongBox<int> calls)
    {
        var owner = new Owner();
        manager.LocalizationInvalidated.Subscribe(
            (_, _, _) =>
            {
                calls.Value++;
                return default;
            },
            owner);
        return new WeakReference<Owner>(owner);
    }

    private sealed class Owner : INotificationOwner
    {
        public Subscriptions TargetSubscriptions { get; } = new();
    }
}
