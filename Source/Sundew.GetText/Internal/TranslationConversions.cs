// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TranslationConversions.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Threading;

/// <summary>
/// The translations of one msgid converted to indexed formats, keyed by the translation's reference, which is the catalog entry's.
/// </summary>
/// <remarks>
/// A few slots, searched in turn and replaced in turn, so the translations of the languages an application switches between stay
/// converted: a rejected translation is converted, and traced, once, not again on every switch.
/// </remarks>
internal sealed class TranslationConversions
{
    private const int SlotCount = 4;
    private readonly Conversion?[] slots = new Conversion?[SlotCount];
    private int next;

    /// <summary>
    /// Gets the converted translation, converting it once.
    /// </summary>
    /// <param name="translation">The translation.</param>
    /// <param name="convert">Converts the translation; <see langword="null"/> rejects it.</param>
    /// <param name="state">The state the conversion takes.</param>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <returns>The indexed format, or <see langword="null"/> when the translation is rejected.</returns>
    public string? GetOrConvert<TState>(string translation, Func<string, TState, string?> convert, TState state)
    {
        for (var index = 0; index < SlotCount; index++)
        {
            var conversion = Volatile.Read(ref this.slots[index]);
            if (conversion != null && ReferenceEquals(conversion.Translation, translation))
            {
                return conversion.Format;
            }
        }

        var format = convert(translation, state);
        var slot = (Interlocked.Increment(ref this.next) - 1) & (SlotCount - 1);
        Volatile.Write(ref this.slots[slot], new Conversion(translation, format));
        return format;
    }

    /// <summary>
    /// A translation and its indexed format.
    /// </summary>
    private sealed class Conversion
    {
        public Conversion(string translation, string? format)
        {
            this.Translation = translation;
            this.Format = format;
        }

        public string Translation { get; }

        public string? Format { get; }
    }
}
