// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NamedFormat.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;

/// <summary>
/// A named or numbered msgid known only at run time, such as one written in XAML (<c>{Done} of {Total} files</c>): its argument names, its
/// indexed fallback formats and its translations converted to indexed formats, once per catalog entry.
/// </summary>
/// <remarks>
/// The specs written in the msgid act as the code's (<see cref="NamedHoles.GetSuffixes"/>), so <c>{Price:N2}</c> and <c>{0:N2}</c> format every
/// translation with N2, unless it writes a format of its own. A numbered plural is shown as written, so the source text that a count selects
/// also gives the formats (<see cref="ForCount"/>). Shared through <see cref="NamedFormatCache"/>.
/// </remarks>
internal sealed class NamedFormat : ICodeFormats
{
    private const int MaxNumberedArguments = 64;
    private readonly TranslationConversions conversions = new TranslationConversions();
    private readonly NumberedFormats? numberedFormats;
    private readonly NamedFormat? singular;
    private readonly bool isUsedAsWritten;

    private NamedFormat(string msgId, string? pluralMsgId, NamedLayout layout, string[] names, string[] suffixes, string indexedFormat, string? pluralIndexedFormat, NumberedFormats? numberedFormats = null, NamedFormat? singular = null)
    {
        this.MsgId = msgId;
        this.PluralMsgId = pluralMsgId;
        this.LookupMsgId = NamedHoles.GetCatalogMsgId(msgId, layout);
        this.Layout = layout;
        this.Names = names;
        this.ReadOnlyNames = new ReadOnlyCollection<string>(names);
        this.Suffixes = suffixes;
        this.isUsedAsWritten = layout != NamedLayout.Named && System.Array.TrueForAll(suffixes, static x => x.Length == 0);
        this.IndexedFormat = indexedFormat;
        this.PluralIndexedFormat = pluralIndexedFormat;
        this.numberedFormats = numberedFormats;
        this.singular = singular;
    }

    /// <summary>
    /// Gets the msgid.
    /// </summary>
    public string MsgId { get; }

    /// <summary>
    /// Gets the msgid_plural, or <see langword="null"/>.
    /// </summary>
    public string? PluralMsgId { get; }

    /// <summary>
    /// Gets the msgid the catalogs are searched for: a named msgid without its alignments and formats, which stay in code (a msgid never
    /// has them), so <c>{Price:N2} each</c> finds the entry <c>{Price} each</c> that C# and the extractor give; else the msgid.
    /// </summary>
    public string LookupMsgId { get; }

    /// <summary>
    /// Gets the layout of the holes.
    /// </summary>
    public NamedLayout Layout { get; }

    /// <summary>
    /// Gets the argument names in argument order; for a numbered msgid, the numbers from 0 up to the highest hole number.
    /// </summary>
    public string[] Names { get; }

    /// <summary>
    /// Gets <see cref="Names"/> as a list callers cannot change, for the public API: the format is shared by every caller of the msgid.
    /// </summary>
    public IReadOnlyList<string> ReadOnlyNames { get; }

    /// <summary>
    /// Gets the alignment and format the msgid gives each argument, or the msgid_plural does first; without a part that it has not, or that a
    /// numbered msgid writes in different ways (<see cref="NumberedFormats"/>).
    /// </summary>
    public string[] Suffixes { get; }

    /// <summary>
    /// Gets the indexed format of the msgid, the fallback of the singular.
    /// </summary>
    public string IndexedFormat { get; }

    /// <summary>
    /// Gets the indexed format of the msgid_plural, or <see langword="null"/>.
    /// </summary>
    public string? PluralIndexedFormat { get; }

    /// <summary>
    /// Reads a msgid.
    /// </summary>
    /// <param name="msgId">The msgid.</param>
    /// <param name="pluralMsgId">The msgid_plural, or <see langword="null"/>.</param>
    /// <returns>The named format.</returns>
    public static NamedFormat Create(string msgId, string? pluralMsgId)
    {
        var names = new List<string>();
        var layout = NamedHoles.GetArgumentNames(msgId, pluralMsgId, names);
        if (layout == NamedLayout.Named)
        {
            var nameArray = names.ToArray();
            var suffixes = NamedHoles.GetSuffixes(msgId, pluralMsgId, nameArray);
            var indexedFormat = NamedHoles.TryConvertWithCodeFormats(msgId, nameArray, suffixes, false) ?? msgId;
            var pluralIndexedFormat = pluralMsgId is null ? null : NamedHoles.TryConvertWithCodeFormats(pluralMsgId, nameArray, suffixes, false) ?? pluralMsgId;
            return new NamedFormat(msgId, pluralMsgId, layout, nameArray, suffixes, indexedFormat, pluralIndexedFormat);
        }

        if (layout != NamedLayout.Numbered)
        {
            return new NamedFormat(msgId, pluralMsgId, layout, System.Array.Empty<string>(), System.Array.Empty<string>(), msgId, pluralMsgId);
        }

        var numbers = Numbers(names);
        var formats = NumberedFormats.Create(msgId, pluralMsgId, numbers.Length);
        var singular = new NamedFormat(msgId, pluralMsgId, layout, numbers, formats.Suffixes, msgId, pluralMsgId, formats);
        if (pluralMsgId is null)
        {
            return singular;
        }

        formats = NumberedFormats.Create(pluralMsgId, msgId, numbers.Length);
        return new NamedFormat(msgId, pluralMsgId, layout, numbers, formats.Suffixes, msgId, pluralMsgId, formats, singular);
    }

    /// <summary>
    /// Gets the format for the translation of a plural: the source text that is shown for the count, msgid for 1, else msgid_plural, also gives
    /// a numbered translation its alignments and formats. A named plural has the same ones in both texts.
    /// </summary>
    /// <param name="count">The count.</param>
    /// <returns>The named format.</returns>
    public NamedFormat ForCount(long count)
    {
        return count == 1 ? this.singular ?? this : this;
    }

    /// <summary>
    /// Converts a translation to an indexed format, once per translation: the result is kept, keyed by the translation's reference, which is
    /// the catalog entry's. A translation of a numbered msgid without alignments and formats needs no conversion.
    /// </summary>
    /// <param name="translation">The translation.</param>
    /// <returns>The indexed format, or <see langword="null"/> when the translation is rejected (traced once), so the msgid is shown.</returns>
    public string? ConvertTranslation(string translation)
    {
        return this.isUsedAsWritten ? translation : this.conversions.GetOrConvert(translation, static (x, format) => format.Convert(x), this);
    }

    /// <inheritdoc/>
    public string? GetCodeFormat(string translation)
    {
        if (this.numberedFormats != null)
        {
            return this.numberedFormats.IsIrreplaceable(translation) ? null : NamedHoles.TryConvertNumbered(translation, this.Suffixes, true);
        }

        return this.Layout == NamedLayout.Named ? NamedHoles.TryConvertWithCodeFormats(translation, this.Names, this.Suffixes, false) : null;
    }

    private static string[] Numbers(List<string> names)
    {
        var count = 0;
        foreach (var name in names)
        {
            var value = int.Parse(name.TrimEnd(' '), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture);
            count = value + 1 > count ? value + 1 : count;
        }

        // A hole number far above the others gives no argument list; formatting then falls back to the text as written.
        count = count > MaxNumberedArguments ? MaxNumberedArguments : count;

        var numbers = new string[count];
        for (var index = 0; index < count; index++)
        {
            numbers[index] = index.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return numbers;
    }

    private string? Convert(string translation)
    {
        if (this.Layout == NamedLayout.Numbered)
        {
            // A malformed translation is used as written: formatting it fails, so the msgid is formatted.
            return NamedHoles.TryConvertNumbered(translation, this.Suffixes, false) ?? translation;
        }

        var format = NamedHoles.TryConvert(translation, this.Names, this.Suffixes, false);
        if (format is null && SafeFormat.IsFirstFailure(translation))
        {
            Trace.TraceWarning($"Sundew.GetText: the translation \"{translation}\" of \"{this.PluralMsgId ?? this.MsgId}\" has malformed braces or a hole that is not one of its arguments ({string.Join(", ", this.Names)}), so the msgid is shown instead.");
        }

        return format;
    }
}
