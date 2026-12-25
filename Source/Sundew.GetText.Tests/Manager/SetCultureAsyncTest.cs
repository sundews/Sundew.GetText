// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SetCultureAsyncTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base.Notifications;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// <see cref="LocalizationManager.SetCultureAsync"/> changes the language like the setter and waits for the asynchronous subscribers.
/// </summary>
[NotInParallel(new[] { "CatalogRefresh", "ProcessWideState" })]
public class SetCultureAsyncTest
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Test]
    public async Task SetCultureAsync_When_SubscribersAreAsynchronous_Then_AllStartInOrderOnTheCallingThreadAndTheTaskWaitsForAll()
    {
        using var ui = new SingleThreadSynchronizationContext();
        var domain = CreateDomain();
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var order = new ConcurrentQueue<string>();
        var gates = new Dictionary<string, TaskCompletionSource>
        {
            ["Invalidated 1"] = CreateGate(), ["Invalidated 2"] = CreateGate(), ["Language 1"] = CreateGate(), ["Language 2"] = CreateGate(),
        };
        var text = manager.Text(domain, "Open");
        text.PropertyChanged += (_, _) => Record("Text " + text.Text);
        manager.LocalizationInvalidated.Subscribe(async (_, _, _) => await Handle("Invalidated 1"), owner);
        manager.LocalizationInvalidated.Subscribe(async (_, _, _) => await Handle("Invalidated 2"), owner);
        manager.LanguageChanged.Subscribe(async (_, _, _) => await Handle("Language 1"), owner);
        manager.LanguageChanged.Subscribe(async (_, _, _) => await Handle("Language 2"), owner);
        manager.PropertyChanged += (_, e) => Record("Property " + e.PropertyName);

        var (task, whenReturned) = ui.Run(
            () =>
            {
                var started = manager.SetCultureAsync(Cultures.French);
                return (started, order.ToArray());
            },
            "change the culture");

        whenReturned.Should().Equal("Text Ouvrir ui", "Invalidated 1 ui", "Invalidated 2 ui", "Language 1 ui", "Language 2 ui", "Property Culture ui");
        manager.Culture.Should().BeSameAs(Cultures.French);
        foreach (var name in new[] { "Language 2", "Invalidated 2", "Language 1", "Invalidated 1" })
        {
            ui.Drain("before " + name);
            task.IsCompleted.Should().BeFalse($"{name} still waits");
            gates[name].SetResult();
        }

        await task.WaitAsync(Timeout);
        order.Skip(whenReturned.Length).Should().BeEquivalentTo("Invalidated 1 done ui", "Invalidated 2 done ui", "Language 1 done ui", "Language 2 done ui");
        GC.KeepAlive(owner);

        void Record(string entry)
        {
            order.Enqueue(entry + (Environment.CurrentManagedThreadId == ui.ManagedThreadId ? " ui" : " other"));
        }

        async Task Handle(string name)
        {
            Record(name);
            await gates[name].Task;
            Record(name + " done");
        }
    }

    [Test]
    public async Task SetCultureAsync_When_AwaitedOnTheUiThread_Then_TheThreadStaysFreeAndTheCallerContinuesOnItAfterTheSubscribers()
    {
        using var ui = new SingleThreadSynchronizationContext();
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var order = new ConcurrentQueue<string>();
        var gate = CreateGate();
        manager.LanguageChanged.Subscribe(
            async (e, _, _) =>
            {
                await gate.Task;
                order.Enqueue("subscriber " + Environment.CurrentManagedThreadId);
            },
            owner);

        var caller = ui.Run(
            async () =>
            {
                await manager.SetCultureAsync(Cultures.French);
                order.Enqueue("caller " + Environment.CurrentManagedThreadId);
            },
            "change the culture");

        // The UI thread runs other work while the subscriber waits.
        ui.Run(() => order.Enqueue("other work"), "other work");
        gate.SetResult();
        await caller.WaitAsync(Timeout);
        order.Should().Equal("other work", "subscriber " + ui.ManagedThreadId, "caller " + ui.ManagedThreadId);
        GC.KeepAlive(owner);
    }

    [Test]
    public void SetCultureAsync_When_EverySubscriberIsSynchronous_Then_TheTaskIsCompleted()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var received = new List<string>();
        manager.LocalizationInvalidated.Subscribe((e, _, _) => Add(received, e.Reason + " " + e.Culture.Name), owner);
        manager.LanguageChanged.Subscribe((e, _, _) => Add(received, e.Culture.Name), owner);

        var task = manager.SetCultureAsync(Cultures.French);

        task.IsCompletedSuccessfully.Should().BeTrue();
        received.Should().Equal("CultureChanged fr", "fr");
        GC.KeepAlive(owner);
    }

    [Test]
    public async Task SetCultureAsync_When_OneSubscriberThrowsAfterAnAwait_Then_TheTaskFailsWithThatExceptionAfterAllAreDone()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var failure = new InvalidOperationException("late");
        var gate = CreateGate();
        var notified = new List<string>();
        manager.LocalizationInvalidated.Subscribe(
            async (_, _, _) =>
            {
                await Task.Yield();
                throw failure;
            },
            owner);
        manager.LanguageChanged.Subscribe(
            async (_, _, _) =>
            {
                await gate.Task;
                notified.Add("slow");
            },
            owner);
        manager.PropertyChanged += (_, _) => notified.Add("property");

        var task = manager.SetCultureAsync(Cultures.French);

        await Task.Delay(50);
        task.IsCompleted.Should().BeFalse("the other subscriber still runs");
        gate.SetResult();
        (await Catch(task)).Should().BeSameAs(failure);
        notified.Should().Equal("property", "slow");
        manager.Culture.Should().BeSameAs(Cultures.French);
        GC.KeepAlive(owner);
    }

    [Test]
    public async Task SetCultureAsync_When_SeveralListenersThrow_Then_AllRunAndTheTaskFailsWithAnAggregateException()
    {
        var domain = CreateDomain();
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var notified = new List<string>();
        var text = manager.Text(domain, "Open");
        text.PropertyChanged += (_, _) => throw new InvalidOperationException("text");
        manager.LocalizationInvalidated.Subscribe((_, _, _) => throw new InvalidOperationException("at once"), owner);
        manager.LocalizationInvalidated.Subscribe(
            async (_, _, _) =>
            {
                await Task.Yield();
                throw new InvalidOperationException("late");
            },
            owner);
        manager.LanguageChanged.Subscribe((_, _, _) => new ValueTask(Task.FromException(new InvalidOperationException("failed task"))), owner);
        manager.LanguageChanged.Subscribe((e, _, _) => Add(notified, e.Culture.Name), owner);
        manager.PropertyChanged += (_, _) => throw new InvalidOperationException("property");
        manager.PropertyChanged += (_, e) => notified.Add(e.PropertyName!);

        // The call itself does not throw.
        var task = manager.SetCultureAsync(Cultures.French);

        var exception = await Catch(task);
        exception.Should().BeOfType<AggregateException>().Which.InnerExceptions.Select(x => x.Message)
            .Should().BeEquivalentTo("text", "at once", "late", "failed task", "property");
        notified.Should().Equal("fr", nameof(LocalizationManager.Culture));
        text.Text.Should().Be("Ouvrir");
        manager.Culture.Should().BeSameAs(Cultures.French);
        GC.KeepAlive(owner);
    }

    [Test]
    public async Task SetCultureAsync_When_TheTokenIsCancelledBefore_Then_NothingChangesAndTheTaskIsCancelled()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var notified = new List<string>();
        manager.LocalizationInvalidated.Subscribe((_, _, _) => Add(notified, "invalidated"), owner);
        manager.LanguageChanged.Subscribe((_, _, _) => Add(notified, "language"), owner);
        manager.PropertyChanged += (_, _) => notified.Add("property");
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var task = manager.SetCultureAsync(Cultures.French, cancellation.Token);

        task.IsCanceled.Should().BeTrue();
        (await Catch(task)).Should().BeAssignableTo<OperationCanceledException>().Which.CancellationToken.Should().Be(cancellation.Token);
        notified.Should().BeEmpty();
        manager.Culture.Should().BeSameAs(Cultures.Danish);
        GC.KeepAlive(owner);
    }

    [Test]
    public async Task SetCultureAsync_When_TheTokenIsCancelledDuringTheChange_Then_ItReachesEverySubscriberAndNothingIsSkippedOrSetBack()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        using var cancellation = new CancellationTokenSource();
        var tokens = new List<CancellationToken>();
        var notified = new List<string>();
        manager.LocalizationInvalidated.Subscribe(
            (_, _, token) =>
            {
                tokens.Add(token);
                cancellation.Cancel();
                return default;
            },
            owner);
        manager.LocalizationInvalidated.Subscribe((_, _, token) => Add(tokens, token), owner);
        manager.LanguageChanged.Subscribe(
            async (_, _, token) =>
            {
                tokens.Add(token);
                await Task.Yield();
                lock (notified)
                {
                    notified.Add("ignores the token");
                }
            },
            owner);
        manager.PropertyChanged += (_, _) => notified.Add("property");

        await manager.SetCultureAsync(Cultures.French, cancellation.Token).WaitAsync(Timeout);

        tokens.Should().Equal(cancellation.Token, cancellation.Token, cancellation.Token);
        notified.Should().BeEquivalentTo("property", "ignores the token");
        manager.Culture.Should().BeSameAs(Cultures.French);
        GC.KeepAlive(owner);
    }

    [Test]
    [Arguments(1)]
    [Arguments(2)]
    public async Task SetCultureAsync_When_SubscribersStopForTheToken_Then_TheTaskHasTheirExceptionsAndTheCultureStays(int subscribers)
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        using var cancellation = new CancellationTokenSource();
        for (var i = 0; i < subscribers; i++)
        {
            manager.LanguageChanged.Subscribe(async (_, _, token) => await Task.Delay(System.Threading.Timeout.Infinite, token), owner);
        }

        var task = manager.SetCultureAsync(Cultures.French, cancellation.Token);
        task.IsCompleted.Should().BeFalse();
        cancellation.Cancel();

        var exception = await Catch(task);
        var exceptions = subscribers == 1 ? new[] { exception! } : exception.Should().BeOfType<AggregateException>().Which.InnerExceptions.ToArray();
        exceptions.Should().HaveCount(subscribers).And.AllBeAssignableTo<OperationCanceledException>();
        manager.Culture.Should().BeSameAs(Cultures.French);
        GC.KeepAlive(owner);
    }

    [Test]
    public async Task SetCultureAsync_When_TheManagerHasTheCulture_Then_ItCompletesAtOnceAndRaisesNothing()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var gate = CreateGate();
        var notified = new List<string>();
        manager.LocalizationInvalidated.Subscribe((_, _, _) => Add(notified, "invalidated"), owner);
        manager.LanguageChanged.Subscribe(async (_, _, _) => await gate.Task, owner);
        manager.PropertyChanged += (_, _) => notified.Add("property");

        manager.SetCultureAsync(Cultures.Danish).IsCompletedSuccessfully.Should().BeTrue();
        notified.Should().BeEmpty();

        // Also while a subscriber of the change to that culture still runs.
        var first = manager.SetCultureAsync(Cultures.French);
        notified.Clear();
        manager.SetCultureAsync(Cultures.French).IsCompletedSuccessfully.Should().BeTrue();
        notified.Should().BeEmpty();
        first.IsCompleted.Should().BeFalse();
        gate.SetResult();
        await first.WaitAsync(Timeout);
        GC.KeepAlive(owner);
    }

    [Test]
    public void SetCultureAsync_When_TheCultureIsNull_Then_TheCallItselfThrows()
    {
        var manager = new LocalizationManager(Cultures.Danish);

        // Not awaited: the exception does not wait in a task. A cancelled token does not hide it.
        Action act = () => _ = manager.SetCultureAsync(null!);
        Action cancelled = () => _ = manager.SetCultureAsync(null!, new CancellationToken(true));

        act.Should().Throw<ArgumentNullException>().WithParameterName("culture");
        cancelled.Should().Throw<ArgumentNullException>().WithParameterName("culture");
        manager.Culture.Should().BeSameAs(Cultures.Danish);
    }

    [Test]
    public async Task SetCultureAsync_When_ASubscriberAwaitsANewerChange_Then_TheNewerIsDeliveredCompletelyAndBothTasksComplete()
    {
        using var ui = new SingleThreadSynchronizationContext();
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var order = new ConcurrentQueue<string>();
        manager.LocalizationInvalidated.Subscribe(
            async (e, _, token) =>
            {
                order.Enqueue("Invalidated " + e.Culture.Name);
                if (ReferenceEquals(e.Culture, Cultures.French))
                {
                    await manager.SetCultureAsync(Cultures.German, token);
                    order.Enqueue("newer change done");
                }
            },
            owner);
        manager.LanguageChanged.Subscribe(
            async (e, _, _) =>
            {
                order.Enqueue("Language " + e.Culture.Name);
                await Task.Yield();
                order.Enqueue("Language " + e.Culture.Name + " done");
            },
            owner);
        manager.PropertyChanged += (_, _) => order.Enqueue("Property " + manager.Culture.Name);

        await ui.Run(() => manager.SetCultureAsync(Cultures.French), "change the culture").WaitAsync(Timeout);

        manager.Culture.Should().BeSameAs(Cultures.German);
        order.Should().Equal("Invalidated fr", "Invalidated de", "Language de", "Property de", "Language de done", "newer change done");
        GC.KeepAlive(owner);
    }

    [Test]
    public async Task SetCultureAsync_When_ASubscriberSetsTheCulture_Then_TheSubscribersOfTheSetterAreNotWaitedFor()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var never = CreateGate();
        var languages = new List<string>();
        manager.LocalizationInvalidated.Subscribe(
            async (e, _, _) =>
            {
                if (ReferenceEquals(e.Culture, Cultures.French))
                {
                    manager.Culture = Cultures.German;
                    await Task.Yield();
                }
                else
                {
                    await never.Task;
                }
            },
            owner);
        manager.LanguageChanged.Subscribe((e, _, _) => Add(languages, e.Culture.Name), owner);

        await manager.SetCultureAsync(Cultures.French).WaitAsync(Timeout);

        manager.Culture.Should().BeSameAs(Cultures.German);
        languages.Should().Equal("de");
        GC.KeepAlive(owner);
    }

    [Test]
    public async Task SetCultureAsync_When_TwoCallsOverlap_Then_EachTaskWaitsForItsOwnSubscribers()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var gates = new Dictionary<string, TaskCompletionSource> { ["fr"] = CreateGate(), ["de"] = CreateGate() };
        var superseded = new ConcurrentQueue<string>();
        using var frenchCancellation = new CancellationTokenSource();
        manager.LanguageChanged.Subscribe(
            async (e, _, token) =>
            {
                await gates[e.Culture.Name].Task;
                token.IsCancellationRequested.Should().BeFalse("a newer change cancels nothing");
                if (!ReferenceEquals(e.Culture, e.Manager.Culture))
                {
                    superseded.Enqueue(e.Culture.Name);
                }
            },
            owner);

        var french = manager.SetCultureAsync(Cultures.French, frenchCancellation.Token);
        var german = manager.SetCultureAsync(Cultures.German);

        manager.Culture.Should().BeSameAs(Cultures.German);
        gates["de"].SetResult();
        await german.WaitAsync(Timeout);
        french.IsCompleted.Should().BeFalse();
        gates["fr"].SetResult();
        await french.WaitAsync(Timeout);
        superseded.Should().Equal("fr");
        GC.KeepAlive(owner);
    }

    [Test]
    public async Task SetCultureAsync_When_CalledOnManyThreads_Then_EveryTaskCompletesAfterItsOwnSubscribers()
    {
        const int Calls = 400;
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var started = 0;
        var done = 0;
        manager.LocalizationInvalidated.Subscribe(
            async (_, _, token) =>
            {
                Interlocked.Increment(ref started);
                await Task.Delay(1, CancellationToken.None);
                Interlocked.Increment(ref done);
            },
            owner);
        var cultures = new[] { Cultures.Danish, Cultures.French, Cultures.German, Cultures.Russian };

        var tasks = Enumerable.Range(0, Calls).Select(i => Task.Run(() => manager.SetCultureAsync(cultures[i % cultures.Length]))).ToArray();

        await Task.WhenAll(tasks).WaitAsync(Timeout);
        started.Should().BePositive();
        done.Should().Be(started);
        GC.KeepAlive(owner);
    }

    [Test]
    public async Task SetCultureAsync_When_CalledOnAnotherThread_Then_SubscribersStartThereAndUpdatesPostedToTheUiThreadAreNotWaitedFor()
    {
        using var ui = new SingleThreadSynchronizationContext();
        using var busy = new ManualResetEventSlim();
        var domain = CreateDomain();
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var notifiedOn = new ConcurrentQueue<int>();
        var text = ui.Run(
            () =>
            {
                var created = manager.Text(domain, "Open");
                created.PropertyChanged += (_, _) => notifiedOn.Enqueue(Environment.CurrentManagedThreadId);
                return created;
            },
            "create the text");
        var subscriberThread = 0;
        manager.LanguageChanged.Subscribe(
            async (_, _, _) =>
            {
                subscriberThread = Environment.CurrentManagedThreadId;
                await Task.Yield();
            },
            owner);
        ui.Post(_ => busy.Wait(Timeout), null);

        var callingThread = 0;
        await Task.Run(async () =>
        {
            callingThread = Environment.CurrentManagedThreadId;
            await manager.SetCultureAsync(Cultures.French);
        }).WaitAsync(Timeout);

        subscriberThread.Should().Be(callingThread);
        notifiedOn.Should().BeEmpty("the UI thread is busy");
        busy.Set();
        ui.Drain("the posted update");
        notifiedOn.Should().Equal(ui.ManagedThreadId);
        text.Text.Should().Be("Ouvrir");
        GC.KeepAlive(owner);
    }

    [Test]
    public async Task SetCultureAsync_When_AnotherManagerFollows_Then_TheTaskWaitsForTheSubscribersOfBoth()
    {
        var first = new LocalizationManager(Cultures.Danish);
        var second = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var gate = CreateGate();
        var cultures = new List<string>();

        // Each follows the other: the change that comes back finds the culture already set.
        first.LanguageChanged.Subscribe((e, _, token) => new ValueTask(second.SetCultureAsync(e.Culture, token)), owner);
        second.LanguageChanged.Subscribe((e, _, token) => new ValueTask(first.SetCultureAsync(e.Culture, token)), owner);
        second.LanguageChanged.Subscribe(
            async (e, _, _) =>
            {
                cultures.Add(e.Culture.Name);
                await gate.Task;
            },
            owner);

        var task = first.SetCultureAsync(Cultures.French);

        second.Culture.Should().BeSameAs(Cultures.French);
        task.IsCompleted.Should().BeFalse();
        gate.SetResult();
        await task.WaitAsync(Timeout);
        cultures.Should().Equal("fr");
        first.Culture.Should().BeSameAs(Cultures.French);
        GC.KeepAlive(owner);
    }

    [Test]
    public async Task SetCultureAsync_When_CalledInsideAScope_Then_TheScopeStaysCurrentAndOtherManagersKeepTheirCulture()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var outer = LocalizationManager.Current;
        var inSubscriber = new List<LocalizationManager>();
        manager.LanguageChanged.Subscribe(
            async (_, _, _) =>
            {
                inSubscriber.Add(LocalizationManager.Current);
                await Task.Yield();
                inSubscriber.Add(LocalizationManager.Current);
            },
            owner);

        using (manager.Use())
        {
            await LocalizationManager.Current.SetCultureAsync(Cultures.French);
            LocalizationManager.Current.Should().BeSameAs(manager);
            L("Open").Text.Should().Be("Ouvrir");
        }

        inSubscriber.Should().Equal(manager, manager);
        LocalizationManager.Current.Should().BeSameAs(outer);
        outer.Culture.Should().BeSameAs(Cultures.English);
        GC.KeepAlive(owner);
    }

    [Test]
    public async Task SetCultureAsync_When_SubscribersUnsubscribe_Then_AStartedOneIsWaitedForAndOneThatHasNotStartedIsNot()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        var gate = CreateGate();
        var notified = new List<string>();
        Subscription? later = null;
        manager.LanguageChanged.Subscribe(
            async (e, subscription, _) =>
            {
                subscription.Unsubscribe();
                later!.Unsubscribe();
                await gate.Task;
                notified.Add("started " + e.Culture.Name);
            },
            owner);
        later = manager.LanguageChanged.Subscribe((_, _, _) => Add(notified, "later"), owner);

        var task = manager.SetCultureAsync(Cultures.French);

        task.IsCompleted.Should().BeFalse();
        gate.SetResult();
        await task.WaitAsync(Timeout);
        manager.SetCultureAsync(Cultures.German).IsCompletedSuccessfully.Should().BeTrue();
        notified.Should().Equal("started fr");
        GC.KeepAlive(owner);
    }

    [Test]
    public void SetCultureAsync_When_TheSubscriberIsCollected_Then_ItIsNeitherCalledNorWaitedFor()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var calls = new StrongBox<int>();
        SubscribeWithUnreferencedOwner(manager, calls);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        var task = manager.SetCultureAsync(Cultures.French);

        task.IsCompletedSuccessfully.Should().BeTrue();
        calls.Value.Should().Be(0);
    }

    [Test]
    public async Task SetCultureAsync_When_SynchronizeUICultureIsOn_Then_TheCallerAndTheSubscribersHaveTheUICulture()
    {
        var uiCulture = CultureInfo.CurrentUICulture;
        var defaultUICulture = CultureInfo.DefaultThreadCurrentUICulture;
        try
        {
            // Set, so that the default for threads does not stand in for it.
            CultureInfo.CurrentUICulture = Cultures.Danish;
            var manager = new LocalizationManager(Cultures.Danish) { SynchronizeUICulture = true };
            var owner = new Owner();
            var inSubscriber = new List<CultureInfo>();
            manager.LanguageChanged.Subscribe(
                async (_, _, _) =>
                {
                    inSubscriber.Add(CultureInfo.CurrentUICulture);
                    await Task.Yield();
                    inSubscriber.Add(CultureInfo.CurrentUICulture);
                },
                owner);

            var task = manager.SetCultureAsync(Cultures.French);

            CultureInfo.CurrentUICulture.Should().BeSameAs(Cultures.French);
            CultureInfo.DefaultThreadCurrentUICulture.Should().BeSameAs(Cultures.French);
            await task.WaitAsync(Timeout);
            CultureInfo.CurrentUICulture.Should().BeSameAs(Cultures.French);
            inSubscriber.Should().Equal(Cultures.French, Cultures.French);
            GC.KeepAlive(owner);
        }
        finally
        {
            CultureInfo.CurrentUICulture = uiCulture;
            CultureInfo.DefaultThreadCurrentUICulture = defaultUICulture;
        }
    }

    [Test]
    public async Task SetCultureAsync_When_AnAsyncMethodAwaitsIt_Then_OnlyThatMethodHasTheUICultureButPassingTheTaskOnGivesItToTheCaller()
    {
        var uiCulture = CultureInfo.CurrentUICulture;
        var defaultUICulture = CultureInfo.DefaultThreadCurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = Cultures.Danish;
            var manager = new LocalizationManager(Cultures.Danish) { SynchronizeUICulture = true };
            var inMethod = new List<CultureInfo>();

            var task = SwitchAsync(Cultures.French);

            manager.Culture.Should().BeSameAs(Cultures.French);
            CultureInfo.CurrentUICulture.Should().BeSameAs(Cultures.Danish);
            CultureInfo.DefaultThreadCurrentUICulture.Should().BeSameAs(Cultures.French);
            await task.WaitAsync(Timeout);
            CultureInfo.CurrentUICulture.Should().BeSameAs(Cultures.Danish);

            // Not async itself, so what it calls changes the culture of the caller.
            var passedOn = Switch(Cultures.German);

            CultureInfo.CurrentUICulture.Should().BeSameAs(Cultures.German);
            await passedOn.WaitAsync(Timeout);
            CultureInfo.CurrentUICulture.Should().BeSameAs(Cultures.German);
            inMethod.Should().Equal(Cultures.French, Cultures.German);

            async Task SwitchAsync(CultureInfo culture)
            {
                await SaveAsync(manager.SetCultureAsync(culture));
            }

            Task Switch(CultureInfo culture)
            {
                return SaveAsync(manager.SetCultureAsync(culture));
            }

            async Task SaveAsync(Task change)
            {
                await change;
                inMethod.Add(CultureInfo.CurrentUICulture);
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = uiCulture;
            CultureInfo.DefaultThreadCurrentUICulture = defaultUICulture;
        }
    }

    private static TaskCompletionSource CreateGate()
    {
        return new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private static async Task<Exception?> Catch(Task task)
    {
        try
        {
            await task.WaitAsync(Timeout);
            return null;
        }
        catch (Exception exception) when (exception is not TimeoutException)
        {
            return exception;
        }
    }

    private static string CreateDomain()
    {
        var domain = "Test." + Guid.NewGuid().ToString("N");
        LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn").Add("fr", "Open", "Ouvrir"));
        return domain;
    }

    private static ValueTask Add<T>(List<T> list, T item)
    {
        list.Add(item);
        return default;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void SubscribeWithUnreferencedOwner(LocalizationManager manager, StrongBox<int> calls)
    {
        manager.LanguageChanged.Subscribe(
            async (_, _, _) =>
            {
                calls.Value++;
                await Task.Delay(System.Threading.Timeout.Infinite);
            },
            new Owner());
    }

    private sealed class Owner : INotificationOwner
    {
        public Subscriptions TargetSubscriptions { get; } = new();
    }
}
