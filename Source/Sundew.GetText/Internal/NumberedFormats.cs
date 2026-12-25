// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NumberedFormats.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Collections.Generic;

/// <summary>
/// The alignment and the format that a numbered source text, such as <c>{0,10:N2} of {1}</c>, gives each argument.
/// </summary>
/// <remarks>
/// The alignment and the format are read each by itself. One that the text writes differently for the same number, as in
/// <c>{0:d} at {0:t}</c>, has no single value: a translation then has only what it writes itself, so a copy of the text shows the same.
/// </remarks>
internal sealed class NumberedFormats
{
    private readonly bool[] hasSeveralAlignments;
    private readonly bool[] hasSeveralFormats;

    private NumberedFormats(string[] suffixes, bool[] hasSeveralAlignments, bool[] hasSeveralFormats)
    {
        this.Suffixes = suffixes;
        this.hasSeveralAlignments = hasSeveralAlignments;
        this.hasSeveralFormats = hasSeveralFormats;
    }

    /// <summary>
    /// Gets the alignment and format of each argument, such as <c>,10:N2</c>, without a part that has no single value.
    /// </summary>
    public string[] Suffixes { get; }

    /// <summary>
    /// Reads the alignments and formats of a source text.
    /// </summary>
    /// <param name="text">The source text.</param>
    /// <param name="otherText">The other source text of a plural, read for the numbers that are only in it, or <see langword="null"/>.</param>
    /// <param name="count">The number of arguments.</param>
    /// <returns>The formats.</returns>
    public static NumberedFormats Create(string text, string? otherText, int count)
    {
        var suffixes = new string?[count];
        var hasSeveralAlignments = new bool[count];
        var hasSeveralFormats = new bool[count];
        foreach (var source in otherText is null ? new[] { text } : new[] { text, otherText })
        {
            var alignments = new string?[count];
            var formats = new string?[count];
            var holes = new List<KeyValuePair<string, string>>();
            _ = NamedHoles.TryAddHoles(source, holes);
            foreach (var hole in holes)
            {
                if (!NamedHoles.TryParseIndex(hole.Key, out var index) || index >= count || suffixes[index] != null)
                {
                    continue;
                }

                var formatStart = GetFormatStart(hole.Value);
                var alignment = hole.Value.Substring(0, formatStart);
                var format = hole.Value.Substring(formatStart);
                hasSeveralAlignments[index] |= alignments[index] != null && alignments[index] != alignment;
                hasSeveralFormats[index] |= formats[index] != null && formats[index] != format;
                alignments[index] = alignment;
                formats[index] = format;
            }

            for (var index = 0; index < count; index++)
            {
                if (alignments[index] != null)
                {
                    suffixes[index] = (hasSeveralAlignments[index] ? string.Empty : alignments[index]) + (hasSeveralFormats[index] ? string.Empty : formats[index]);
                }
            }
        }

        return new NumberedFormats(System.Array.ConvertAll(suffixes, static x => x ?? string.Empty), hasSeveralAlignments, hasSeveralFormats);
    }

    /// <summary>
    /// Determines whether a translation writes an alignment or a format for a number whose own has no single value, so there is none to use
    /// instead of it.
    /// </summary>
    /// <param name="translation">The translation.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public bool IsIrreplaceable(string translation)
    {
        var holes = new List<KeyValuePair<string, string>>();
        _ = NamedHoles.TryAddHoles(translation, holes);
        foreach (var hole in holes)
        {
            if (hole.Value.Length > 0 && NamedHoles.TryParseIndex(hole.Key, out var index) && index < this.Suffixes.Length)
            {
                var formatStart = GetFormatStart(hole.Value);
                if ((this.hasSeveralAlignments[index] && formatStart > 0) || (this.hasSeveralFormats[index] && formatStart < hole.Value.Length))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static int GetFormatStart(string suffix)
    {
        var colon = suffix.IndexOf(':');
        return colon < 0 ? suffix.Length : colon;
    }
}
