// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogLoadFailedTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base.Notifications;
using Sundew.GetText.Loaders;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// A catalog that fails to load is swallowed and traced, and reported through <see cref="LocalizationManager.CatalogLoadFailed"/>
/// (decision 2, follow-up design 2).
/// </summary>
/// <remarks>
/// The event is static, so each test uses its own domain and looks only at the events of that domain.
/// </remarks>
[NotInParallel("CatalogRefresh")]
public class CatalogLoadFailedTest
{
    [Test]
    public void CatalogLoadFailed_When_ASourceThrows_Then_ItIsRaisedOnceWithDomainCultureSourceAndException()
    {
        var domain = NewDomain();
        var exception = new InvalidOperationException("broken");
        var source = new CountingSource(exception);
        using var recorder = new Recorder(domain);
        using var registration = LocalizationManager.RegisterCatalogs(domain, source);
        var manager = new LocalizationManager(Cultures.Danish);

        manager.GetString(domain, "Open").Should().Be("Open");
        manager.GetString(domain, "Save").Should().Be("Save");

        recorder.Events.Should().Equal(new CatalogLoadFailed(domain, "da", source, exception));
        source.Calls.Should().Be(1);
    }

    [Test]
    public void CatalogLoadFailed_When_TheSourceReturnsNoCatalog_Then_ItIsNotRaised()
    {
        var domain = NewDomain();
        var source = new CountingSource(null);
        using var recorder = new Recorder(domain);
        using var registration = LocalizationManager.RegisterCatalogs(domain, source);

        new LocalizationManager(Cultures.Danish).GetString(domain, "Open").Should().Be("Open");

        source.Calls.Should().Be(1);
        recorder.Events.Should().BeEmpty();
    }

    [Test]
    public void CatalogLoadFailed_When_ASubscriberThrows_Then_TheNextSubscriberRunsAndTheLookupReturnsTheMsgid()
    {
        var domain = NewDomain();
        var owner = new Owner();
        var received = new List<string>();
        LocalizationManager.CatalogLoadFailed.Subscribe(
            (e, _, _) => e.Domain == domain ? throw new InvalidOperationException("subscriber") : default,
            owner);
        LocalizationManager.CatalogLoadFailed.Subscribe(
            (e, _, _) =>
            {
                if (e.Domain == domain)
                {
                    received.Add(e.CultureName);
                }

                return default;
            },
            owner);
        using var registration = LocalizationManager.RegisterCatalogs(domain, new CountingSource(new InvalidOperationException("broken")));

        var act = () => new LocalizationManager(Cultures.Danish).GetString(domain, "Open");

        act.Should().NotThrow().Which.Should().Be("Open");
        received.Should().Equal("da");
        GC.KeepAlive(owner);
    }

    [Test]
    public void CatalogLoadFailed_When_TheSubscriberTranslatesTheSameText_Then_ItGetsTheMsgidWithoutLoadingAgain()
    {
        var domain = NewDomain();
        var source = new CountingSource(new InvalidOperationException("broken"));
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var translated = new List<string>();
        LocalizationManager.CatalogLoadFailed.Subscribe(
            (e, _, _) =>
            {
                if (e.Domain == domain)
                {
                    translated.Add(manager.GetString(domain, "Open"));
                }

                return default;
            },
            owner);
        using var registration = LocalizationManager.RegisterCatalogs(domain, source);

        manager.GetString(domain, "Open").Should().Be("Open");

        translated.Should().Equal("Open");
        source.Calls.Should().Be(1);
        GC.KeepAlive(owner);
    }

    [Test]
    public void CatalogLoadFailed_When_TheDomainIsRegisteredAgain_Then_TheNextLookupReportsAgain()
    {
        var domain = NewDomain();
        var source = new CountingSource(new InvalidOperationException("broken"));
        using var recorder = new Recorder(domain);
        using var registration = LocalizationManager.RegisterCatalogs(domain, source);
        var manager = new LocalizationManager(Cultures.Danish);
        manager.GetString(domain, "Open");
        manager.GetString(domain, "Open");
        recorder.Events.Should().HaveCount(1);

        using var second = LocalizationManager.RegisterCatalogs(domain, new CountingSource(null));
        manager.GetString(domain, "Open");

        recorder.Events.Should().HaveCount(2);
        source.Calls.Should().Be(2);
    }

    [Test]
    public void CatalogLoadFailed_When_AnOverrideSourceThrows_Then_ItIsRaised()
    {
        var domain = NewDomain();
        var exception = new InvalidOperationException("override");
        var source = new CountingSource(exception);
        using var recorder = new Recorder(domain);
        var manager = new LocalizationManager(Cultures.Danish, new Dictionary<string, ICatalogSource> { [domain] = source });

        manager.GetString(domain, "Open").Should().Be("Open");
        manager.GetString(domain, "Open").Should().Be("Open");

        recorder.Events.Should().Equal(new CatalogLoadFailed(domain, "da", source, exception));
    }

    [Test]
    public void CatalogLoadFailed_When_TheCharsetIsUnknown_Then_TheCatalogLoadingExceptionReachesTheEvent()
    {
        var domain = NewDomain();
        var bytes = MoWriter.Write("Content-Type: text/plain; charset=x-nonexistent\n", new[] { new KeyValuePair<string, string[]>("Open", new[] { "Åbn" }) });
        using var recorder = new Recorder(domain);
        using var registration = LocalizationManager.RegisterCatalogs(domain, new MoBytesCatalogSource("da", bytes));

        new LocalizationManager(Cultures.Danish).GetString(domain, "Open").Should().Be("Open");

        recorder.Events.Should().ContainSingle().Which.Exception.Should().BeOfType<CatalogLoadingException>()
            .Which.Message.Should().Contain("x-nonexistent").And.Contain("Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)");
    }

    [Test]
    public void CatalogLoadFailed_When_TheSubscriberIsCollected_Then_ItIsNotKeptAlive()
    {
        var domain = NewDomain();
        var calls = new StrongBox<int>();
        var owner = SubscribeWithUnreferencedOwner(domain, calls);
        using var registration = LocalizationManager.RegisterCatalogs(domain, new CountingSource(new InvalidOperationException("broken")));

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        new LocalizationManager(Cultures.Danish).GetString(domain, "Open");

        owner.TryGetTarget(out _).Should().BeFalse();
        calls.Value.Should().Be(0);
    }

    [Test]
    public void CatalogLoadFailed_When_AnAsynchronousSubscriberContinuesOnTheUiThreadThatLookedUp_Then_TheLookupDoesNotWaitForIt()
    {
        var domain = NewDomain();
        using var context = new SingleThreadSynchronizationContext();
        var owner = new Owner();
        var logged = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        LocalizationManager.CatalogLoadFailed.Subscribe(
            async (e, _, _) =>
            {
                if (e.Domain == domain)
                {
                    // An asynchronous logger that continues on the UI thread, after the lookup returned.
                    await Task.Yield();
                    logged.TrySetResult(e.CultureName);
                }
            },
            owner);
        using var registration = LocalizationManager.RegisterCatalogs(domain, new CountingSource(new InvalidOperationException("broken")));
        var manager = new LocalizationManager(Cultures.Danish);

        context.Run(() => manager.GetString(domain, "Open"), "look up on the UI thread").Should().Be("Open");

        logged.Task.Wait(TimeSpan.FromSeconds(10)).Should().BeTrue();
        logged.Task.Result.Should().Be("da");
        GC.KeepAlive(owner);
    }

    [Test]
    public void CatalogLoadFailed_When_TheSubscriberOfALiveTextsFirstReadFallsBackToAnotherCulture_Then_TheReadAndTheBindingGetTheNewTranslation()
    {
        var domain = NewDomain();
        var source = new FailingCultureSource("da", new DictionaryCatalogSource().Add("en", "Open", "Open (en)"));
        using var registration = LocalizationManager.RegisterCatalogs(domain, source);
        var manager = new LocalizationManager(Cultures.Danish);
        var text = manager.Text(domain, "Open");
        string? shown = null;
        text.PropertyChanged += (_, _) => shown = text.Value;
        var owner = new Owner();
        LocalizationManager.CatalogLoadFailed.Subscribe(
            (e, _, _) =>
            {
                if (e.Domain == domain && ReferenceEquals(manager.Culture, Cultures.Danish))
                {
                    manager.Culture = Cultures.English;
                }

                return default;
            },
            owner);

        shown = text.Value;

        manager.Culture.Should().BeSameAs(Cultures.English);
        shown.Should().Be("Open (en)");
        text.Value.Should().Be("Open (en)");
        GC.KeepAlive(owner);
    }

    [Test]
    public void CatalogLoadFailed_When_TheSubscriberWaitsForAThreadThatReadsTheSameLiveText_Then_ThatThreadIsNotBlocked()
    {
        var domain = NewDomain();
        using var registration = LocalizationManager.RegisterCatalogs(domain, new CountingSource(new InvalidOperationException("broken")));
        var manager = new LocalizationManager(Cultures.Danish);
        var text = manager.Text(domain, "Open");
        var owner = new Owner();
        var otherThreadFinished = false;
        LocalizationManager.CatalogLoadFailed.Subscribe(
            (e, _, _) =>
            {
                if (e.Domain == domain)
                {
                    // Like Dispatcher.Invoke: run work on another thread and wait for it; that work reads the same live text.
                    var other = new Thread(() => _ = text.Value) { IsBackground = true };
                    other.Start();
                    otherThreadFinished = other.Join(TimeSpan.FromSeconds(5));
                }

                return default;
            },
            owner);

        text.Value.Should().Be("Open");

        otherThreadFinished.Should().BeTrue();
        GC.KeepAlive(owner);
    }

    private static string NewDomain()
    {
        return "Test." + Guid.NewGuid().ToString("N");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<Owner> SubscribeWithUnreferencedOwner(string domain, StrongBox<int> calls)
    {
        var owner = new Owner();
        LocalizationManager.CatalogLoadFailed.Subscribe(
            (e, _, _) =>
            {
                if (e.Domain == domain)
                {
                    Interlocked.Increment(ref calls.Value);
                }

                return default;
            },
            owner);
        return new WeakReference<Owner>(owner);
    }

    private sealed class Owner : INotificationOwner
    {
        public Subscriptions TargetSubscriptions { get; } = new();
    }

    /// <summary>
    /// Records the events of one domain while it is not disposed.
    /// </summary>
    private sealed class Recorder : IDisposable
    {
        private readonly ConcurrentQueue<CatalogLoadFailed> events = new();
        private readonly Owner owner = new();
        private readonly Subscription subscription;

        public Recorder(string domain)
        {
            this.subscription = LocalizationManager.CatalogLoadFailed.Subscribe(
                (e, _, _) =>
                {
                    if (e.Domain == domain)
                    {
                        this.events.Enqueue(e);
                    }

                    return default;
                },
                this.owner);
        }

        public IReadOnlyList<CatalogLoadFailed> Events => this.events.ToArray();

        public void Dispose()
        {
            this.subscription.Unsubscribe();
        }
    }

    /// <summary>
    /// A source that throws for one culture and loads the others from an inner source.
    /// </summary>
    private sealed class FailingCultureSource : ICatalogSource
    {
        private readonly string failingCulture;
        private readonly ICatalogSource inner;

        public FailingCultureSource(string failingCulture, ICatalogSource inner)
        {
            this.failingCulture = failingCulture;
            this.inner = inner;
        }

        public Catalog? TryLoad(string domain, string cultureName)
        {
            if (string.Equals(cultureName, this.failingCulture, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("The " + cultureName + " catalog is broken.");
            }

            return this.inner.TryLoad(domain, cultureName);
        }
    }

    /// <summary>
    /// A source that counts the calls and throws the given exception, or has no catalog.
    /// </summary>
    private sealed class CountingSource : ICatalogSource
    {
        private readonly Exception? failure;
        private int calls;

        public CountingSource(Exception? failure)
        {
            this.failure = failure;
        }

        public int Calls => Volatile.Read(ref this.calls);

        public Catalog? TryLoad(string domain, string cultureName)
        {
            Interlocked.Increment(ref this.calls);
            if (this.failure != null)
            {
                throw this.failure;
            }

            return null;
        }
    }
}
