// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoKey.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Po;

using System;

/// <summary>
/// The key of a catalog entry: msgctxt and msgid, compared ordinally. An entry without msgctxt differs from one with an empty msgctxt.
/// </summary>
/// <param name="Context">The msgctxt, or <see langword="null"/>.</param>
/// <param name="Id">The msgid.</param>
internal readonly record struct PoKey(string? Context, string Id) : IComparable<PoKey>
{
    /// <summary>
    /// Compares two keys in the order of a .pot: by msgctxt, an entry without one first (also before an empty one), then by msgid, both
    /// ordinally.
    /// </summary>
    /// <param name="other">The other key.</param>
    /// <returns>The order.</returns>
    public int CompareTo(PoKey other)
    {
        if (this.Context is null != other.Context is null)
        {
            return this.Context is null ? -1 : 1;
        }

        var context = string.CompareOrdinal(this.Context, other.Context);
        return context != 0 ? context : string.CompareOrdinal(this.Id, other.Id);
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return this.Context is null ? this.Id : this.Context + "|" + this.Id;
    }
}
