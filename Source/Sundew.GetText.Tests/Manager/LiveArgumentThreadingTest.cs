// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveArgumentThreadingTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Live texts as arguments of live texts, changed and read on several threads.
/// </summary>
[NotInParallel("CatalogRefresh")]
public class LiveArgumentThreadingTest
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    [Test]
    public void Culture_When_ChangedOnAWorkerThread_Then_TheTextIsNotifiedOnceAndOnItsContext()
    {
        using var context = new SingleThreadSynchronizationContext();
        var manager = new LocalizationManager(Cultures.Danish);
        var other = new LocalizationManager(Cultures.Danish);

        // Created without a context, so it is notified on the thread that changes the language, before the text is.
        var files = Task.Run(() => manager.Plural(Texts.Domain, "{0} file", "{0} files", 2)).Result;
        var open = Task.Run(() => other.Text(Texts.Domain, "Open")).Result;
        var fileChanges = 0;
        files.PropertyChanged += (_, _) => fileChanges++;
        var notified = new List<(string Text, int ThreadId)>();
        var text = context.Run(
            () =>
            {
                var created = manager.Text(Texts.Domain, $"{files} {open}");
                created.PropertyChanged += (_, _) => notified.Add((created.Text, Environment.CurrentManagedThreadId));
                return created;
            },
            "create the text");

        Task.Run(() => manager.Culture = Cultures.French).Wait(Timeout).Should().BeTrue();
        context.Drain("the language of the text");
        Task.Run(() => other.Culture = Cultures.French).Wait(Timeout).Should().BeTrue();
        context.Drain("the language of the argument");

        fileChanges.Should().Be(1);
        notified.Should().Equal(("2 fichiers Åbn", context.ManagedThreadId), ("2 fichiers Ouvrir", context.ManagedThreadId));
        GC.KeepAlive(text);
    }

    [Test]
    public void Count_When_ChangedOnAWorkerThread_Then_TheTextIsNotifiedOnTheThreadThatChangedIt()
    {
        using var context = new SingleThreadSynchronizationContext();
        var manager = new LocalizationManager(Cultures.Danish);
        var notifiedOn = new List<int>();
        var (files, text) = context.Run(
            () =>
            {
                var argument = manager.Plural(Texts.Domain, "{0} file", "{0} files", 2);
                var created = manager.Text(Texts.Domain, $"Found {argument}");
                created.PropertyChanged += (_, _) => notifiedOn.Add(Environment.CurrentManagedThreadId);
                return (argument, created);
            },
            "create the texts");

        var changedOn = Task.Run(() =>
        {
            files.Count = 3;
            return Environment.CurrentManagedThreadId;
        }).Result;

        notifiedOn.Should().Equal(changedOn);
        text.Text.Should().Be("Found 3 filer");
    }

    [Test]
    public async Task Text_When_ArgumentsAndLanguagesChangeOnManyThreads_Then_EveryListenerEndsWithTheCurrentText()
    {
        const int changes = 3_000;
        var manager = new LocalizationManager(Cultures.Danish);
        var preview = new LocalizationManager(Cultures.Danish);
        var cultures = new[] { Cultures.Danish, Cultures.French, Cultures.German, Cultures.Russian };
        var files = manager.Plural(Texts.Domain, "{0} file", "{0} files", 1);
        var folders = preview.Plural(Texts.Domain, "{0} file", "{0} files", 1);
        var hello = manager.Format(Texts.Domain, "Hello {0}");
        var spare = manager.Format(Texts.Domain, "Hello {0}");
        var texts = Enumerable.Range(0, 4).Select(_ => manager.Text(Texts.Domain, $"{files}, {folders}, {hello}")).ToArray();
        var observed = new string?[texts.Length];
        var announced = new string?[texts.Length];
        for (var i = 0; i < texts.Length; i++)
        {
            var index = i;
            texts[i].Subscribe(new DelegateObserver(x => Volatile.Write(ref observed[index], x)));
            texts[i].PropertyChanged += (_, _) => Volatile.Write(ref announced[index], texts[index].Text);
        }

        Action<int>[] actions =
        {
            i => files.Count = i,
            i => files.Count = -i,
            i => folders.Count = i,
            i => hello[0] = i % 2 == 0 ? spare : files,
            i => spare[0] = i,
            i => SetCulture(manager, i),
            i => SetCulture(preview, i),
            i =>
            {
                using (texts[0].Subscribe(new DelegateObserver(_ => { })))
                {
                }
            },
        };
        var tasks = actions.Select(action => Task.Run(() =>
        {
            for (var i = 1; i <= changes; i++)
            {
                action(i);
            }
        }));
        var all = Task.WhenAll(tasks);
        (await Task.WhenAny(all, Task.Delay(Timeout * 3))).Should().BeSameAs(all, "no thread may wait for another one forever");
        await all;

        var expected = $"{files.Text}, {folders.Text}, {hello.Text}";
        texts.Select(x => x.Text).Should().AllBe(expected);
        observed.Should().AllBe(expected);
        announced.Should().AllBe(expected);

        void SetCulture(LocalizationManager target, int i)
        {
            // Fewer changes, so that the arguments still change after the last of them.
            if (i <= changes / 20)
            {
                target.Culture = cultures[i % cultures.Length];
            }
        }
    }

    [Test]
    public async Task Text_When_TextsWithEachOtherAsArgumentsAreUsedOnManyThreads_Then_NoThreadWaitsForAnother()
    {
        const int rounds = 5_000;
        var manager = new LocalizationManager(Cultures.Danish);
        var left = manager.Format(Texts.Domain, "left {0} {1}");
        var right = manager.Format(Texts.Domain, "right {0} {1}");
        left[0] = right;
        right[0] = left;
        var tasks = new[] { left, right, left, right }.Select((text, index) => Task.Run(() =>
        {
            for (var i = 0; i < rounds; i++)
            {
                using (text.Subscribe(new DelegateObserver(_ => { })))
                {
                    text[1] = i;
                    _ = text.Text;
                }

                if (index == 0 && i % 50 == 0)
                {
                    manager.Culture = i % 100 == 0 ? Cultures.French : Cultures.Danish;
                }
            }
        }));

        var all = Task.WhenAll(tasks);
        (await Task.WhenAny(all, Task.Delay(Timeout * 3))).Should().BeSameAs(all, "no thread may wait for another one forever");
        await all;

        left.Text.Should().Be($"left right left {{0}} {{1}} {rounds - 1} {rounds - 1}");
    }

    [Test]
    public async Task ForeignText_When_ListenersComeAndGoOnManyThreads_Then_NoHandlerIsLostOrLeft()
    {
        const int rounds = 3_000;
        var manager = new LocalizationManager(Cultures.Danish);
        var value = 0;
        var foreign = new ForeignText(manager, () => Volatile.Read(ref value).ToString(Cultures.English));
        var missed = 0;

        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() =>
        {
            for (var i = 0; i < rounds; i++)
            {
                var text = manager.Text(Texts.Domain, $"{foreign}");
                var last = 0;
                using (text.Subscribe(new DelegateObserver(x => Volatile.Write(ref last, int.Parse(x, Cultures.English)))))
                {
                    var changed = Interlocked.Increment(ref value);
                    foreign.Raise();

                    // Another thread may be the one that announces the value, or a later one.
                    if (!SpinWait.SpinUntil(() => Volatile.Read(ref last) >= changed, 1_000))
                    {
                        Interlocked.Increment(ref missed);
                    }
                }
            }
        })));

        missed.Should().Be(0);
        foreign.HandlerCount.Should().Be(0);
    }

    [Test]
    public void ForeignText_When_ItRaisesWhileATextIsFollowedAfterAnotherWasCollected_Then_TheNewOneKeepsAHandler()
    {
        // The raise finds that the only follower was collected and removes the handler, just when the new text needs it.
        const int rounds = 20_000;
        var manager = new LocalizationManager(Cultures.Danish);
        var texts = Enumerable.Range(0, rounds).Select(_ => new ForeignText(manager, () => "foreign")).ToArray();
        FollowAndForget(texts);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        texts[0].HandlerCount.Should().Be(1);
        var lost = 0;
        using var start = new Barrier(2);
        var raising = Task.Run(() =>
        {
            foreach (var foreign in texts)
            {
                start.SignalAndWait(Timeout);
                for (var i = 0; i < 6; i++)
                {
                    foreign.Raise();
                }

                start.SignalAndWait(Timeout);
            }
        });

        foreach (var foreign in texts)
        {
            var text = manager.Text(Texts.Domain, $"{foreign}");
            start.SignalAndWait(Timeout);
            text.PropertyChanged += OnChanged;
            start.SignalAndWait(Timeout);
            if (foreign.HandlerCount == 0)
            {
                lost++;
            }

            text.PropertyChanged -= OnChanged;
        }

        raising.Wait(Timeout).Should().BeTrue();
        lost.Should().Be(0);

        static void OnChanged(object? sender, PropertyChangedEventArgs e)
        {
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void FollowAndForget(ForeignText[] foreignTexts)
    {
        foreach (var foreign in foreignTexts)
        {
            foreign.Manager.Text(Texts.Domain, $"{foreign}").PropertyChanged += (_, _) => { };
        }
    }
}
