// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MessageShapeCacheTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Internal;

using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Internal;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The shapes of interpolated texts are cached by the identity of what the compiler passes, bounded, thread-safe, and correct for literals
/// joined at run time (named msgids at run time).
/// </summary>
// No key on purpose: these tests clear the process-wide cache or push more than MaxEntries shapes through it, which drops the shapes other
// tests are using, and with them the memory that a rejected translation was traced already (a CI run saw 11 traces instead of 8). A key
// only keeps apart the tests that share it, so it would not protect the unconstrained tests that use the C# shorthand. Unkeyed, TUnit
// runs these tests one at a time after all other tests, with nothing beside them; no other test in this assembly is unkeyed, so none
// runs after them on the cache they leave behind.
[NotInParallel]
public class MessageShapeCacheTest
{
    [Test]
    public void GetShape_When_TheSameCallSiteRunsAgain_Then_TheShapeIsTheCachedOne()
    {
        var first = Files(1, 2).GetShape();
        var second = Files(3, 4).GetShape();

        second.Should().BeSameAs(first);
        first!.Shape.MsgId.Should().Be("{done} of {total} files");
    }

    [Test]
    public void GetShape_When_TheLiteralsAreJoinedAtRunTime_Then_TheShapeIsCorrectButNotCached()
    {
        var done = 2;
        var total = 7;

        LocalizeFormat format = $"{done} of" + $" {total} files";
        var first = format.GetShape()!;
        var second = format.GetShape()!;

        format.IsJoined.Should().BeTrue();
        second.Should().NotBeSameAs(first);
        first.Shape.MsgId.Should().Be("{done} of {total} files");
        first.Shape.IndexedFormat.Should().Be("{0} of {1} files");
        new LocalizationManager(Cultures.UsEnglish).GetString(Texts.Domain, $"{done} of" + $" {total} files").Should().Be("2 of 7 files");
    }

    [Test]
    public void Add_When_MoreShapesThanTheBoundAreAdded_Then_TheCacheStaysBoundedAndCorrect()
    {
        for (var i = 0; i < (2 * MessageShapeCache.MaxEntries) + 10; i++)
        {
            CreateUnique(i).GetShape();
        }

        MessageShapeCache.Count.Should().BeLessThanOrEqualTo(MessageShapeCache.MaxEntries);
        Files(1, 2).GetShape()!.Shape.MsgId.Should().Be("{done} of {total} files");
        Files(1, 2).GetShape().Should().BeSameAs(Files(3, 4).GetShape());
    }

    [Test]
    public void Add_When_MoreShapesThanTheBoundAreAddedWhileOneIsInUse_Then_TheShapeInUseIsKept()
    {
        // The cache used to be cleared when it was full, so a hot call site lost its shape and every call site missed for a while.
        // Only up to KeptEntries shapes in use are kept; the rotation test leaves more than that marked as used, and when it ran first the
        // hot shape was dropped about one time in five depending on its hash. Start from an empty cache, so the test checks the contract.
        MessageShapeCache.Clear();
        var hot = Files(1, 2).GetShape();
        for (var i = 0; i < (2 * MessageShapeCache.MaxEntries) + 10; i++)
        {
            CreateUnique(i).GetShape();
            if (i % 1000 == 0)
            {
                Files(i, i).GetShape().Should().BeSameAs(hot);
            }
        }

        Files(3, 4).GetShape().Should().BeSameAs(hot);
    }

    [Test]
    public void GetShape_When_MoreCallSitesThanHalfTheBoundRunInRotation_Then_TheyStopMissing()
    {
        // 10,000 call sites in rotation used to miss on almost every call, because the cache was cleared whenever it was full.
        var literals = Enumerable.Range(0, MessageShapeCache.KeptEntries + 2000).Select(x => "Site " + x.ToString(CultureInfo.InvariantCulture) + ": ").ToArray();
        MessageShape?[] Rotate() => literals.Select(x => Site(x).GetShape()).ToArray();

        // Shapes left by earlier tests fill the cache, so the first rounds may still miss; then no call site misses again.
        var previous = Rotate();
        var misses = new List<int>();
        for (var round = 0; round < 6 && (misses.Count == 0 || misses[misses.Count - 1] > 0); round++)
        {
            var current = Rotate();
            misses.Add(current.Where((x, i) => !ReferenceEquals(x, previous[i])).Count());
            previous = current;
        }

        misses.Last().Should().Be(0, "every call site fits in the cache (call sites whose shape changed, per round: {0})", string.Join(", ", misses));
    }

    [Test]
    public async Task GetShape_When_CalledFromManyThreads_Then_EveryCallSiteHasOneShapeAndEveryTextIsRight()
    {
        var manager = new LocalizationManager(Cultures.Danish, new Dictionary<string, ICatalogSource>
        {
            [Texts.Domain] = new DictionaryCatalogSource()
                .Add("da", "{done} of {total} files", "{total} filer, {done} færdige")
                .Add("da", "{name} has {count} items", "{name} har {count} ting"),
        });
        var shapes = new ConcurrentDictionary<int, ConcurrentBag<MessageShape>>();
        var wrong = new ConcurrentBag<string>();

        await Task.Run(() => Parallel.For(0, 4000, i =>
        {
            var site = i % 3;
            LocalizeFormat format = site switch
            {
                0 => Files(i, i + 1),
                1 => Items("Kim", i),
                _ => Sizes(i),
            };
            shapes.GetOrAdd(site, _ => new ConcurrentBag<MessageShape>()).Add(format.GetShape()!);
            var value = site switch
            {
                0 => manager.Text(Texts.Domain, Files(i, i + 1)).Text,
                1 => manager.Text(Texts.Domain, Items("Kim", i)).Text,
                _ => manager.GetString(Texts.Domain, Sizes(i)),
            };
            var expected = site switch
            {
                0 => string.Format(Cultures.Danish, "{0} filer, {1} færdige", i + 1, i),
                1 => string.Format(Cultures.Danish, "Kim har {0} ting", i),
                _ => string.Format(Cultures.Danish, "{0,6:N1} MB", i / 10.0),
            };
            if (value != expected)
            {
                wrong.Add(value + " instead of " + expected);
            }
        }));

        wrong.Should().BeEmpty();
        shapes.Values.Select(x => x.Distinct().Count()).Should().AllBeEquivalentTo(1);
    }

    private static LocalizeFormat Files(int done, int total) => $"{done} of {total} files";

    private static LocalizeFormat Site(string literal)
    {
        var format = new LocalizeFormat(literal.Length, 1);
        format.AppendLiteral(literal);
        format.AppendFormatted(1, expression: "value");
        return format;
    }

    private static LocalizeFormat CreateUnique(int i)
    {
        var format = new LocalizeFormat(4, 1);
        format.AppendLiteral("Item " + i.ToString(CultureInfo.InvariantCulture) + ": ");
        format.AppendFormatted(i, expression: "value");
        return format;
    }

    private static LocalizeFormat Items(string name, int count) => $"{name} has {count} items";

    private static LocalizeFormat Sizes(int tenths) => $"{tenths / 10.0,6:N1} MB";
}
