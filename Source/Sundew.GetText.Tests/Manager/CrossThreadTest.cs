// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CrossThreadTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// A change raised on another thread is posted to the synchronization context the translation captured (plan: cross-thread updates, design 5.6).
/// </summary>
[NotInParallel("CatalogRefresh")]
public class CrossThreadTest
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Test]
    public async Task Culture_When_ChangedOnAWorkerThread_Then_EveryKindOfTextNotifiesOnItsContextThread()
    {
        using var context = new SingleThreadSynchronizationContext();
        var manager = new LocalizationManager(Cultures.Danish);
        var threads = new ConcurrentQueue<(string Kind, int ThreadId)>();
        var armed = 0;
        using var arrived = new CountdownEvent(8);
        var subscriptions = new List<IDisposable>();
        var texts = context.Run(
            () =>
            {
                ILocalized[] created =
                {
                    manager.Text(Texts.Domain, "Open"),
                    manager.Plural(Texts.Domain, "{0} file", "{0} files", 2),
                    manager.Format(Texts.Domain, null, "Signed in as {0}", 1),
                    manager.EnumText(Status.InProgress),
                };
                foreach (var text in created)
                {
                    var kind = text.GetType().Name;
                    text.PropertyChanged += (_, _) => Record(kind + ".PropertyChanged");
                    subscriptions.Add(text.Subscribe(new DelegateObserver(_ => Record(kind + ".OnNext"))));
                }

                return created;
            },
            "create the texts");
        Volatile.Write(ref armed, 1);

        await Task.Run(() => manager.Culture = Cultures.French);

        arrived.Wait(Timeout).Should().BeTrue("all eight notifications should arrive within the timeout");
        threads.Should().HaveCount(8);
        threads.Should().OnlyContain(x => x.ThreadId == context.ManagedThreadId);
        texts.Select(x => x.ToString()).Should().Equal("Ouvrir", "2 fichiers", "Connecté en tant que ", "En cours");
        subscriptions.ForEach(x => x.Dispose());

        void Record(string kind)
        {
            if (Volatile.Read(ref armed) == 1)
            {
                threads.Enqueue((kind, Environment.CurrentManagedThreadId));
                arrived.Signal();
            }
        }
    }

    [Test]
    public async Task Culture_When_TheTextHasNoContext_Then_ItIsNotifiedOnTheRaisingThread()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var notifiedOn = -1;
        var text = await Task.Run(() =>
        {
            var created = manager.Text(Texts.Domain, "Open");
            created.PropertyChanged += (_, _) => notifiedOn = Environment.CurrentManagedThreadId;
            return created;
        });

        var raisedOn = await Task.Run(() =>
        {
            manager.Culture = Cultures.French;
            return Environment.CurrentManagedThreadId;
        });

        notifiedOn.Should().Be(raisedOn);
        text.Value.Should().Be("Ouvrir");
    }

    [Test]
    public async Task Culture_When_TheTextWasCreatedWithoutAContextButFirstListenedToOnOne_Then_ItIsNotifiedOnThatContext()
    {
        using var context = new SingleThreadSynchronizationContext();
        var manager = new LocalizationManager(Cultures.Danish);
        var text = await Task.Run(() => manager.Plural(Texts.Domain, "{0} file", "{0} files", 1));
        using var notified = new ManualResetEventSlim();
        var notifiedOn = -1;
        context.Run(
            () => text.PropertyChanged += (_, _) =>
            {
                notifiedOn = Environment.CurrentManagedThreadId;
                notified.Set();
            },
            "listen on the context");

        await Task.Run(() => manager.Culture = Cultures.French);

        notified.Wait(Timeout).Should().BeTrue("the posted notification should run within the timeout");
        notifiedOn.Should().Be(context.ManagedThreadId);
        text.Value.Should().Be("1 fichier");
    }

    [Test]
    public void Culture_When_ChangedOnTheContextThreadUnderANewContextOfTheSameType_Then_TheTextIsNotifiedInline()
    {
        using var context = new SingleThreadSynchronizationContext();
        var manager = new LocalizationManager(Cultures.Danish);
        var notifications = 0;
        var text = context.Run(
            () =>
            {
                var created = manager.Text(Texts.Domain, "Open");
                created.PropertyChanged += (_, _) => notifications++;
                return created;
            },
            "create on the context");

        var (inline, postsToCaptured, postsToCurrent) = context.Run(
            () =>
            {
                // WPF installs a new DispatcherSynchronizationContext for each dispatcher operation (review 13).
                using var other = new SingleThreadSynchronizationContext();
                SynchronizationContext.SetSynchronizationContext(other);
                try
                {
                    var capturedBefore = context.PostCount;
                    var currentBefore = other.PostCount;
                    manager.Culture = Cultures.French;
                    return (notifications == 1, context.PostCount - capturedBefore, other.PostCount - currentBefore);
                }
                finally
                {
                    SynchronizationContext.SetSynchronizationContext(context);
                }
            },
            "change on the context thread");

        inline.Should().BeTrue();
        postsToCaptured.Should().Be(0);
        postsToCurrent.Should().Be(0);
        text.Value.Should().Be("Ouvrir");
    }

    [Test]
    public async Task Culture_When_ChangedOnAnotherThreadUnderAContextOfTheSameType_Then_TheChangeIsPosted()
    {
        using var context = new SingleThreadSynchronizationContext();
        using var worker = new SingleThreadSynchronizationContext();
        var manager = new LocalizationManager(Cultures.Danish);
        using var notified = new ManualResetEventSlim();
        var notifiedOn = -1;
        var text = context.Run(
            () =>
            {
                var created = manager.Text(Texts.Domain, "Open");
                created.PropertyChanged += (_, _) =>
                {
                    notifiedOn = Environment.CurrentManagedThreadId;
                    notified.Set();
                };
                return created;
            },
            "create on the context");

        worker.Run(() => manager.Culture = Cultures.French, "change on another context of the same type");
        await Task.Yield();

        notified.Wait(Timeout).Should().BeTrue("the posted notification should run within the timeout");
        notifiedOn.Should().Be(context.ManagedThreadId);
        text.Value.Should().Be("Ouvrir");
    }

    [Test]
    public async Task Culture_When_TenThousandListenedTextsAreOnAContext_Then_OnePostPerTextIsMadeAndAllAreUpdated()
    {
        const int count = 10_000;
        using var context = new SingleThreadSynchronizationContext();
        var manager = new LocalizationManager(Cultures.Danish);
        var notifications = 0;
        var texts = context.Run(
            () =>
            {
                var created = new LocalizedText[count];
                for (var i = 0; i < created.Length; i++)
                {
                    created[i] = manager.Text(Texts.Domain, "Open");
                    created[i].PropertyChanged += (_, _) => notifications++;
                }

                return created;
            },
            "create the texts");
        var postsBefore = context.PostCount;

        var stopwatch = Stopwatch.StartNew();
        var raised = await Task.Run(() =>
        {
            manager.Culture = Cultures.French;
            return stopwatch.Elapsed;
        });
        context.Drain("drain the posted notifications");
        var drained = stopwatch.Elapsed;

        // Drain posts one callback of its own.
        (context.PostCount - postsBefore - 1).Should().Be(count);
        context.Run(() => notifications, "read the count").Should().Be(count);
        texts.Should().OnlyContain(x => x.Value == "Ouvrir");
        Console.WriteLine($"Posting cost: {count} listened texts, {count} posts; the setter returned after {raised.TotalMilliseconds:F1} ms, all notified after {drained.TotalMilliseconds:F1} ms.");
    }
}
