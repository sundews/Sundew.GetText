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
using Sundew.GetText.Loaders;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// A catalog that fails to load is swallowed and traced, and reported through
/// <see cref="LocalizationManager.CatalogLoadFailed"/>.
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
        var message = "subscriber " + domain;
        var received = new List<string>();
        using var trace = new TraceRecorder(message);
        using var throwing = new Subscriber(domain, _ => throw new InvalidOperationException(message));
        using var second = new Subscriber(domain, e => received.Add(e.CultureName));
        using var registration = LocalizationManager.RegisterCatalogs(domain, new CountingSource(new InvalidOperationException("broken")));

        var act = () => new LocalizationManager(Cultures.Danish).GetString(domain, "Open");

        act.Should().NotThrow().Which.Should().Be("Open");
        received.Should().Equal("da");
        trace.Messages.Should().ContainSingle().Which.Should().Contain("CatalogLoadFailed subscriber threw");
    }

    [Test]
    public void CatalogLoadFailed_When_ALiveTextLoadsTheCatalogAndASubscriberThrows_Then_TheNextSubscriberRunsAndTheTextIsTheMsgid()
    {
        var domain = NewDomain();
        var received = new List<string>();
        using var throwing = new Subscriber(domain, _ => throw new InvalidOperationException("subscriber"));
        using var second = new Subscriber(domain, e => received.Add(e.CultureName));
        using var registration = LocalizationManager.RegisterCatalogs(domain, new CountingSource(new InvalidOperationException("broken")));
        var text = new LocalizationManager(Cultures.Danish).Text(domain, "Open");

        text.Text.Should().Be("Open");

        received.Should().Equal("da");
    }

    [Test]
    public void CatalogLoadFailed_When_ItIsRaised_Then_TheSenderIsNull()
    {
        var domain = NewDomain();
        var senders = new List<object?>();
        EventHandler<CatalogLoadFailed> handler = (sender, e) =>
        {
            if (e.Domain == domain)
            {
                senders.Add(sender);
            }
        };
        LocalizationManager.CatalogLoadFailed += handler;
        try
        {
            using var registration = LocalizationManager.RegisterCatalogs(domain, new CountingSource(new InvalidOperationException("broken")));
            new LocalizationManager(Cultures.Danish).GetString(domain, "Open");
        }
        finally
        {
            LocalizationManager.CatalogLoadFailed -= handler;
        }

        senders.Should().Equal(new object?[] { null });
    }

    [Test]
    public void CatalogLoadFailed_When_TheSubscriberTranslatesTheSameText_Then_ItGetsTheMsgidWithoutLoadingAgain()
    {
        var domain = NewDomain();
        var source = new CountingSource(new InvalidOperationException("broken"));
        var manager = new LocalizationManager(Cultures.Danish);
        var translated = new List<string>();
        using var subscriber = new Subscriber(domain, _ => translated.Add(manager.GetString(domain, "Open")));
        using var registration = LocalizationManager.RegisterCatalogs(domain, source);

        manager.GetString(domain, "Open").Should().Be("Open");

        translated.Should().Equal("Open");
        source.Calls.Should().Be(1);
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
    public void CatalogLoadFailed_When_NothingElseReferencesTheSubscriber_Then_ItIsKeptAliveAndStillGetsTheEvent()
    {
        var domain = NewDomain();
        var calls = new StrongBox<int>();
        var subscriber = SubscribeUnreferencedLogger(domain, calls);
        using var registration = LocalizationManager.RegisterCatalogs(domain, new CountingSource(new InvalidOperationException("broken")));

        Collect();
        new LocalizationManager(Cultures.Danish).GetString(domain, "Open");

        calls.Value.Should().Be(1);

        // It unsubscribed when it got the event, so nothing keeps it alive any more.
        Collect();
        subscriber.TryGetTarget(out _).Should().BeFalse();
    }

    [Test]
    public void CatalogLoadFailed_When_TheSubscriberUnsubscribed_Then_ItGetsNoMoreEvents()
    {
        var domain = NewDomain();
        var recorder = new Recorder(domain);
        using var registration = LocalizationManager.RegisterCatalogs(domain, new CountingSource(new InvalidOperationException("broken")));
        new LocalizationManager(Cultures.Danish).GetString(domain, "Open");
        recorder.Events.Should().HaveCount(1);

        recorder.Dispose();
        new LocalizationManager(Cultures.French).GetString(domain, "Open");

        recorder.Events.Should().HaveCount(1);
    }

    [Test]
    public void CatalogLoadFailed_When_AnAsynchronousSubscriberContinuesOnTheUiThreadThatLookedUp_Then_TheLookupDoesNotWaitForIt()
    {
        var domain = NewDomain();
        using var context = new SingleThreadSynchronizationContext();
        var logged = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscriber = new Subscriber(domain, e => _ = LogAsync(e));
        using var registration = LocalizationManager.RegisterCatalogs(domain, new CountingSource(new InvalidOperationException("broken")));
        var manager = new LocalizationManager(Cultures.Danish);

        context.Run(() => manager.GetString(domain, "Open"), "look up on the UI thread").Should().Be("Open");

        logged.Task.Wait(TimeSpan.FromSeconds(10)).Should().BeTrue();
        logged.Task.Result.Should().Be("da");

        async Task LogAsync(CatalogLoadFailed e)
        {
            // An asynchronous logger that continues on the UI thread, after the lookup returned.
            await Task.Yield();
            logged.TrySetResult(e.CultureName);
        }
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
        text.PropertyChanged += (_, _) => shown = text.Text;
        using var subscriber = new Subscriber(
            domain,
            _ =>
            {
                if (ReferenceEquals(manager.Culture, Cultures.Danish))
                {
                    manager.Culture = Cultures.English;
                }
            });

        shown = text.Text;

        manager.Culture.Should().BeSameAs(Cultures.English);
        shown.Should().Be("Open (en)");
        text.Text.Should().Be("Open (en)");
    }

    [Test]
    public void CatalogLoadFailed_When_TheSubscriberWaitsForAThreadThatReadsTheSameLiveText_Then_ThatThreadIsNotBlocked()
    {
        var domain = NewDomain();
        using var registration = LocalizationManager.RegisterCatalogs(domain, new CountingSource(new InvalidOperationException("broken")));
        var manager = new LocalizationManager(Cultures.Danish);
        var text = manager.Text(domain, "Open");
        var otherThreadFinished = false;
        using var subscriber = new Subscriber(
            domain,
            e =>
            {
                // Like Dispatcher.Invoke: run work on another thread and wait for it; that work reads the same live text.
                var other = new Thread(() => _ = text.Text) { IsBackground = true };
                other.Start();
                otherThreadFinished = other.Join(TimeSpan.FromSeconds(5));
            });

        text.Text.Should().Be("Open");

        otherThreadFinished.Should().BeTrue();
    }

    private static string NewDomain()
    {
        return "Test." + Guid.NewGuid().ToString("N");
    }

    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<OneTimeLogger> SubscribeUnreferencedLogger(string domain, StrongBox<int> calls)
    {
        return new WeakReference<OneTimeLogger>(new OneTimeLogger(domain, calls));
    }

    /// <summary>
    /// Counts the first event of one domain and then unsubscribes itself; only the event references it.
    /// </summary>
    private sealed class OneTimeLogger
    {
        private readonly string domain;
        private readonly StrongBox<int> calls;

        public OneTimeLogger(string domain, StrongBox<int> calls)
        {
            this.domain = domain;
            this.calls = calls;
            LocalizationManager.CatalogLoadFailed += this.OnCatalogLoadFailed;
        }

        private void OnCatalogLoadFailed(object? sender, CatalogLoadFailed e)
        {
            if (e.Domain == this.domain)
            {
                this.calls.Value++;
                LocalizationManager.CatalogLoadFailed -= this.OnCatalogLoadFailed;
            }
        }
    }

    /// <summary>
    /// Calls a handler for the events of one domain until it is disposed.
    /// </summary>
    private sealed class Subscriber : IDisposable
    {
        private readonly string domain;
        private readonly Action<CatalogLoadFailed> handler;

        public Subscriber(string domain, Action<CatalogLoadFailed> handler)
        {
            this.domain = domain;
            this.handler = handler;
            LocalizationManager.CatalogLoadFailed += this.OnCatalogLoadFailed;
        }

        public void Dispose()
        {
            LocalizationManager.CatalogLoadFailed -= this.OnCatalogLoadFailed;
        }

        private void OnCatalogLoadFailed(object? sender, CatalogLoadFailed e)
        {
            if (e.Domain == this.domain)
            {
                this.handler(e);
            }
        }
    }

    /// <summary>
    /// Records the events of one domain until it is disposed.
    /// </summary>
    private sealed class Recorder : IDisposable
    {
        private readonly ConcurrentQueue<CatalogLoadFailed> events = new();
        private readonly Subscriber subscriber;

        public Recorder(string domain)
        {
            this.subscriber = new Subscriber(domain, this.events.Enqueue);
        }

        public IReadOnlyList<CatalogLoadFailed> Events => this.events.ToArray();

        public void Dispose()
        {
            this.subscriber.Dispose();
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

        public IReadOnlyCollection<string> GetCultureNames(string domain) => this.inner.GetCultureNames(domain);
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

        public IReadOnlyCollection<string> GetCultureNames(string domain) => Array.Empty<string>();
    }
}
