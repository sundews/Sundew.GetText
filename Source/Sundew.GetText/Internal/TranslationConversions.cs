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
/// A few slots, searched in turn: enough for every plural form of the languages an application switches between (Arabic has six), so a
/// translation is converted once, not again on every switch or every other count. More translations than that replace each other in turn.
/// </remarks>
internal sealed class TranslationConversions
{
    private const int InitialCount = 4;
    private const int MaximumCount = 16;
    private readonly object gate = new object();
    private Conversion?[] slots = Array.Empty<Conversion?>();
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
        var current = Volatile.Read(ref this.slots);
        for (var index = 0; index < current.Length; index++)
        {
            var conversion = Volatile.Read(ref current[index]);
            if (conversion != null && ReferenceEquals(conversion.Translation, translation))
            {
                return conversion.Format;
            }
        }

        var format = convert(translation, state);
        this.Keep(new Conversion(translation, format));
        return format;
    }

    private void Keep(Conversion conversion)
    {
        lock (this.gate)
        {
            var current = this.slots;
            if (this.next == current.Length)
            {
                Array.Resize(ref current, Math.Max(InitialCount, current.Length * 2));
            }

            Volatile.Write(ref current[this.next], conversion);
            Volatile.Write(ref this.slots, current);
            this.next = (this.next + 1) % MaximumCount;
        }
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
