// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MessageShapeCache.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Runtime.CompilerServices;
using System.Threading;

/// <summary>
/// The shapes of interpolated texts and plurals, keyed by the identity of the texts the compiler passes to <see cref="LocalizeFormat"/>:
/// the literals, the source texts of the expressions and the formats are constants of the call, so every call of one call site (and of
/// every call site written alike) finds its shape without building a string.
/// </summary>
/// <remarks>
/// <para>
/// Lookups take no lock: the buckets are replaced, never changed in place, except that a new entry is published at the head of a chain and
/// a found entry is marked as used.
/// </para>
/// <para>
/// The cache is bounded, so texts built at run time cannot grow it without bound, but a full cache is not emptied: when it holds
/// <see cref="MaxEntries"/> shapes, it keeps the shapes found again since it was last full, up to <see cref="KeptEntries"/>, and drops
/// the others. So an app whose call sites fit in the cache stops missing after a round or two, whatever the order in which they run, and
/// up to <see cref="KeptEntries"/> shapes in use survive any number of shapes used only once. An app that runs more call sites than
/// <see cref="MaxEntries"/> in rotation misses on most calls; the texts stay correct.
/// </para>
/// <para>A handler whose literals were joined at run time (<c>$"a" + $"b"</c>) is never cached; its shape is computed on every call.</para>
/// </remarks>
internal static class MessageShapeCache
{
    /// <summary>The number of shapes at which the cache drops the shapes not found again since it was last full.</summary>
    internal const int MaxEntries = 16384;

    /// <summary>The number of shapes the cache keeps at most when it is full.</summary>
    internal const int KeptEntries = MaxEntries / 2;

    private const int InitialBuckets = 64;
    private const int TextKind = 0;
    private const int PluralKind = 1;
    private const int PlainSegment = -1;
    private static readonly object Gate = new object();
    private static Entry?[] buckets = new Entry?[InitialBuckets];
    private static int count;

    /// <summary>
    /// Gets the number of cached shapes.
    /// </summary>
    internal static int Count => Volatile.Read(ref count);

    /// <summary>
    /// Gets the shape of an interpolated text.
    /// </summary>
    /// <param name="text">The interpolated text.</param>
    /// <returns>The shape.</returns>
    public static MessageShape GetText(in LocalizeFormat text)
    {
        var plain = default(LocalizeFormat);
        var hash = HashSegment(TextKind, in text);
        var table = Volatile.Read(ref buckets);
        for (var entry = Volatile.Read(ref table[hash & (table.Length - 1)]); entry != null; entry = entry.Next)
        {
            if (entry.Hash == hash && Matches(entry, TextKind, in text, in plain))
            {
                return Use(entry);
            }
        }

        return Add(hash, TextKind, in text, in plain);
    }

    /// <summary>
    /// Gets the shape of a plural.
    /// </summary>
    /// <param name="pluralText">The interpolated plural text.</param>
    /// <param name="text">The singular text, interpolated or converted from a string.</param>
    /// <returns>The shape.</returns>
    public static MessageShape GetPlural(in LocalizeFormat pluralText, in LocalizeFormat text)
    {
        var hash = HashSegment(HashSegment(PluralKind, in pluralText), in text);
        var table = Volatile.Read(ref buckets);
        for (var entry = Volatile.Read(ref table[hash & (table.Length - 1)]); entry != null; entry = entry.Next)
        {
            if (entry.Hash == hash && Matches(entry, PluralKind, in pluralText, in text))
            {
                return Use(entry);
            }
        }

        return Add(hash, PluralKind, in pluralText, in text);
    }

    /// <summary>
    /// Empties the cache, for tests.
    /// </summary>
    internal static void Clear()
    {
        lock (Gate)
        {
            Volatile.Write(ref buckets, new Entry?[InitialBuckets]);
            Volatile.Write(ref count, 0);
        }
    }

    /// <summary>
    /// Marks an entry as used, writing only when it is not marked yet; a mark lost to a race only makes the shape less likely to be kept.
    /// </summary>
    private static MessageShape Use(Entry entry)
    {
        if (!entry.IsUsed)
        {
            entry.IsUsed = true;
        }

        return entry.Shape;
    }

    private static MessageShape Add(int hash, int kind, in LocalizeFormat first, in LocalizeFormat second)
    {
        var shape = Create(kind, in first, in second);
        if (first.IsJoined || (kind == PluralKind && second.IsJoined))
        {
            return shape;
        }

        lock (Gate)
        {
            var table = buckets;
            for (var entry = table[hash & (table.Length - 1)]; entry != null; entry = entry.Next)
            {
                if (entry.Hash == hash && Matches(entry, kind, in first, in second))
                {
                    return Use(entry);
                }
            }

            if (count >= MaxEntries)
            {
                table = KeepUsed(table, out count);
            }
            else if ((count + 1) * 4 > table.Length * 3)
            {
                table = Grow(table);
            }

            var keyLength = SegmentLength(in first) + (kind == PluralKind ? SegmentLength(in second) : 0);
            var references = new object?[keyLength];
            var integers = new int[1 + IntegerLength(in first) + (kind == PluralKind ? IntegerLength(in second) : 0)];
            integers[0] = kind;
            var referenceIndex = 0;
            var integerIndex = 1;
            WriteSegment(references, ref referenceIndex, integers, ref integerIndex, in first);
            if (kind == PluralKind)
            {
                WriteSegment(references, ref referenceIndex, integers, ref integerIndex, in second);
            }

            var bucket = hash & (table.Length - 1);
            Volatile.Write(ref table[bucket], new Entry(hash, references, integers, shape, table[bucket]));
            Volatile.Write(ref count, count + 1);
            Volatile.Write(ref buckets, table);
        }

        return shape;
    }

    /// <summary>
    /// Builds a table of the shapes found again since the cache was last full, up to <see cref="KeptEntries"/>, marked as not used. The table is
    /// read in bucket order, which is the order of the hashes, so when not every used shape fits, the shapes kept do not depend on the order
    /// in which the call sites ran.
    /// </summary>
    private static Entry?[] KeepUsed(Entry?[] table, out int kept)
    {
        var size = InitialBuckets;
        while (size * 3 < KeptEntries * 4)
        {
            size *= 2;
        }

        var smaller = new Entry?[size];
        kept = 0;
        foreach (var head in table)
        {
            for (var entry = head; entry != null && kept < KeptEntries; entry = entry.Next)
            {
                if (entry.IsUsed)
                {
                    var bucket = entry.Hash & (smaller.Length - 1);
                    smaller[bucket] = new Entry(entry.Hash, entry.References, entry.Integers, entry.Shape, smaller[bucket]);
                    kept++;
                }
            }
        }

        return smaller;
    }

    private static MessageShape Create(int kind, in LocalizeFormat first, in LocalizeFormat second)
    {
        if (kind == TextKind)
        {
            return new MessageShape(MsgIdShape.Create(first.GetParts()), first.BuildNumberedFormat());
        }

        var plain = second.PlainText;
        var shape = plain is null ? MsgIdShape.CreatePlural(first.GetParts(), second.GetParts()) : MsgIdShape.CreatePlural(first.GetParts(), plain);
        return new MessageShape(shape, string.Empty);
    }

    private static Entry?[] Grow(Entry?[] table)
    {
        var bigger = new Entry?[table.Length * 2];
        foreach (var head in table)
        {
            for (var entry = head; entry != null; entry = entry.Next)
            {
                var bucket = entry.Hash & (bigger.Length - 1);
                bigger[bucket] = new Entry(entry.Hash, entry.References, entry.Integers, entry.Shape, bigger[bucket]) { IsUsed = entry.IsUsed };
            }
        }

        return bigger;
    }

    private static int HashSegment(int hash, in LocalizeFormat text)
    {
        var plain = text.PlainText;
        if (plain != null)
        {
            return Combine(Combine(hash, PlainSegment), RuntimeHelpers.GetHashCode(plain));
        }

        var slots = text.Slots!;
        var capacity = text.Capacity;
        var holes = text.HoleCount;
        hash = Combine(hash, holes);
        for (var gap = 0; gap <= holes; gap++)
        {
            hash = Combine(hash, RuntimeHelpers.GetHashCode(slots[(3 * capacity) + gap]!));
        }

        for (var hole = 0; hole < holes; hole++)
        {
            hash = Combine(hash, RuntimeHelpers.GetHashCode(slots[capacity + hole]!));
            hash = Combine(hash, RuntimeHelpers.GetHashCode(slots[(2 * capacity) + hole]!));
            hash = Combine(hash, text.GetAlignment(hole));
        }

        return hash & int.MaxValue;
    }

    private static int Combine(int hash, int value)
    {
        return unchecked((hash * -1521134295) + value);
    }

    private static int SegmentLength(in LocalizeFormat text)
    {
        return text.PlainText != null ? 1 : (3 * text.HoleCount) + 1;
    }

    private static int IntegerLength(in LocalizeFormat text)
    {
        return text.PlainText != null ? 1 : 1 + text.HoleCount;
    }

    private static void WriteSegment(object?[] references, ref int referenceIndex, int[] integers, ref int integerIndex, in LocalizeFormat text)
    {
        var plain = text.PlainText;
        if (plain != null)
        {
            integers[integerIndex++] = PlainSegment;
            references[referenceIndex++] = plain;
            return;
        }

        var slots = text.Slots!;
        var capacity = text.Capacity;
        var holes = text.HoleCount;
        integers[integerIndex++] = holes;
        for (var gap = 0; gap <= holes; gap++)
        {
            references[referenceIndex++] = slots[(3 * capacity) + gap];
        }

        for (var hole = 0; hole < holes; hole++)
        {
            references[referenceIndex++] = slots[capacity + hole];
            references[referenceIndex++] = slots[(2 * capacity) + hole];
            integers[integerIndex++] = text.GetAlignment(hole);
        }
    }

    private static bool Matches(Entry entry, int kind, in LocalizeFormat first, in LocalizeFormat second)
    {
        if (entry.Integers[0] != kind)
        {
            return false;
        }

        var referenceIndex = 0;
        var integerIndex = 1;
        return MatchesSegment(entry, ref referenceIndex, ref integerIndex, in first)
            && (kind == TextKind || MatchesSegment(entry, ref referenceIndex, ref integerIndex, in second));
    }

    private static bool MatchesSegment(Entry entry, ref int referenceIndex, ref int integerIndex, in LocalizeFormat text)
    {
        var references = entry.References;
        var integers = entry.Integers;
        var plain = text.PlainText;
        if (plain != null)
        {
            return integers[integerIndex++] == PlainSegment && ReferenceEquals(references[referenceIndex++], plain);
        }

        var holes = text.HoleCount;
        if (integers[integerIndex++] != holes)
        {
            return false;
        }

        var slots = text.Slots!;
        var capacity = text.Capacity;
        for (var gap = 0; gap <= holes; gap++)
        {
            if (!ReferenceEquals(references[referenceIndex++], slots[(3 * capacity) + gap]))
            {
                return false;
            }
        }

        for (var hole = 0; hole < holes; hole++)
        {
            if (!ReferenceEquals(references[referenceIndex++], slots[capacity + hole])
                || !ReferenceEquals(references[referenceIndex++], slots[(2 * capacity) + hole])
                || integers[integerIndex++] != text.GetAlignment(hole))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// A cached shape and its key: the references and the integers (kind, then per text the number of holes or -1 for a constant text, and
    /// the alignments) of the texts it was computed from.
    /// </summary>
    private sealed class Entry
    {
        public Entry(int hash, object?[] references, int[] integers, MessageShape shape, Entry? next)
        {
            this.Hash = hash;
            this.References = references;
            this.Integers = integers;
            this.Shape = shape;
            this.Next = next;
        }

        public int Hash { get; }

        public object?[] References { get; }

        public int[] Integers { get; }

        public MessageShape Shape { get; }

        public Entry? Next { get; }

        /// <summary>
        /// Gets or sets a value indicating whether the shape was found again since it was added or since the cache was last full.
        /// </summary>
        public bool IsUsed { get; set; }
    }
}
