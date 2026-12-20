// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CollectionTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Live translations nobody references are collected, even while they listen to a long-lived manager (plan: collection of unreferenced translations).
/// </summary>
/// <remarks>
/// The tests count notifications, so they must not run alongside tests that register catalogs of looked-up domains, which invalidate
/// every manager.
/// </remarks>
[NotInParallel("CatalogRefresh")]
public class CollectionTest
{
    private const int UnreferencedCount = 10_000;
    private const int ReferencedCount = 1_000;

    [Test]
    public void Collect_When_TextsAreUnreferenced_Then_TheyAreCollectedAndALanguageChangeInvokesNoHandler()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var invocations = new StrongBox<int>();
        var references = CreateUnreferenced(manager, invocations);
        var referenced = CreateReferenced(manager, invocations);

        Collect();
        manager.Culture = Cultures.French;

        references.Count(x => x.TryGetTarget(out _)).Should().Be(0);
        invocations.Value.Should().Be(ReferencedCount / 2);
        referenced.Should().OnlyContain(x => x.Value == "Ouvrir");
        GC.KeepAlive(referenced);
    }

    [Test]
    public void Collect_When_PluralsFormatsAndEnumsAreUnreferenced_Then_TheyAreCollected()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var invocations = new StrongBox<int>();
        var references = CreateUnreferencedOfEveryKind(manager, invocations);

        Collect();
        manager.Culture = Cultures.French;

        references.Count(x => x.TryGetTarget(out _)).Should().Be(0);
        invocations.Value.Should().Be(0);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<ILocalized>[] CreateUnreferenced(LocalizationManager manager, StrongBox<int> invocations)
    {
        var references = new WeakReference<ILocalized>[UnreferencedCount];
        for (var i = 0; i < references.Length; i++)
        {
            var text = manager.Text(Texts.Domain, "Open");
            if (i % 2 == 0)
            {
                text.PropertyChanged += (_, _) => Interlocked.Increment(ref invocations.Value);
            }

            references[i] = new WeakReference<ILocalized>(text);
        }

        return references;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<ILocalized>[] CreateUnreferencedOfEveryKind(LocalizationManager manager, StrongBox<int> invocations)
    {
        var references = new WeakReference<ILocalized>[4];
        ILocalized[] texts =
        {
            manager.Plural(Texts.Domain, "{0} file", "{0} files", 2),
            manager.Format(Texts.Domain, null, "Signed in as {0}", 1),
            manager.EnumText(Status.InProgress),
            manager.Particular(Texts.Domain, "Menu", "Open"),
        };
        for (var i = 0; i < texts.Length; i++)
        {
            texts[i].PropertyChanged += (_, _) => Interlocked.Increment(ref invocations.Value);
            texts[i].Subscribe(new DelegateObserver(_ => { }));
            references[i] = new WeakReference<ILocalized>(texts[i]);
        }

        return references;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static LocalizedText[] CreateReferenced(LocalizationManager manager, StrongBox<int> invocations)
    {
        var texts = new LocalizedText[ReferencedCount];
        for (var i = 0; i < texts.Length; i++)
        {
            texts[i] = manager.Text(Texts.Domain, "Open");
            if (i % 2 == 0)
            {
                texts[i].PropertyChanged += (_, _) => Interlocked.Increment(ref invocations.Value);
            }
        }

        return texts;
    }

    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}
