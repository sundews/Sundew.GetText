// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NamedFormatCache.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading;

/// <summary>
/// The <see cref="NamedFormat"/>s of the msgids known only at run time, keyed by the msgid and msgid_plural.
/// </summary>
/// <remarks>
/// Bounded: once it holds <see cref="MaxEntries"/> formats, a new msgid is read on every call instead of cached, so texts built at run
/// time cannot grow it without bound. XAML texts are a fixed set, so an app stays far below the bound. The formats found last are also
/// found by the reference of the msgid, which for a constant is the same on every call, without reading the text.
/// </remarks>
internal static class NamedFormatCache
{
    /// <summary>The number of formats the cache keeps at most.</summary>
    internal const int MaxEntries = 4096;

    private const int RecentCount = 256;
    private static readonly NamedFormat?[] Recent = new NamedFormat?[RecentCount];
    private static readonly ConcurrentDictionary<(string MsgId, string? PluralMsgId), NamedFormat> Formats = new ConcurrentDictionary<(string MsgId, string? PluralMsgId), NamedFormat>();

    /// <summary>
    /// Gets the named format of a msgid.
    /// </summary>
    /// <param name="msgId">The msgid.</param>
    /// <param name="pluralMsgId">The msgid_plural, or <see langword="null"/>.</param>
    /// <returns>The named format.</returns>
    public static NamedFormat Get(string msgId, string? pluralMsgId)
    {
        ref var recent = ref Recent[RuntimeHelpers.GetHashCode(msgId) & (RecentCount - 1)];
        var format = Volatile.Read(ref recent);
        if (format != null && ReferenceEquals(format.MsgId, msgId) && ReferenceEquals(format.PluralMsgId, pluralMsgId))
        {
            return format;
        }

        var key = (msgId, pluralMsgId);
        if (!Formats.TryGetValue(key, out format))
        {
            format = NamedFormat.Create(msgId, pluralMsgId);
            if (Formats.Count >= MaxEntries)
            {
                return format;
            }

            format = Formats.GetOrAdd(key, format);
        }

        if (ReferenceEquals(format.MsgId, msgId))
        {
            Volatile.Write(ref recent, format);
        }

        return format;
    }
}
