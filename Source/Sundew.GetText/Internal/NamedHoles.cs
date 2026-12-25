// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NamedHoles.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>
/// Reads the holes of a named msgid and converts a translation (msgstr) to the indexed composite format that <c>string.Format</c> takes.
/// Shared with the generators; used for C# and XAML texts.
/// </summary>
/// <remarks>
/// <para>
/// Holes are read the way <c>string.Format</c> reads format items: <c>{{</c> and <c>}}</c> are literal braces, and a hole is
/// <c>{name[,alignment][:format]}</c> where the name is any text without <c>,</c>, <c>:</c>, <c>{</c> and <c>}</c>. Names are compared
/// ordinally.
/// </para>
/// <para>
/// The argument index of a name is the order in which the names first appear in the msgid; for a plural, the names of msgid_plural come
/// first, then the names that are only in msgid. When every hole of the msgid is numeric, the msgid is a legacy numbered one (old
/// GetText.NET catalogs, <c>{0} files</c>); in a named msgid, a numeric hole must sit at its own argument index.
/// </para>
/// <para>Uses string APIs only (netstandard2.0).</para>
/// </remarks>
internal static class NamedHoles
{
    private const int MaxIndexDigits = 6;

    /// <summary>
    /// Gets the argument names of a msgid, in argument order: the names of <paramref name="pluralMsgId"/> first, then the names only in
    /// <paramref name="msgId"/>.
    /// </summary>
    /// <param name="msgId">The msgid.</param>
    /// <param name="pluralMsgId">The msgid_plural, or <see langword="null"/>.</param>
    /// <param name="names">The list the names are added to.</param>
    /// <returns>The layout of the names.</returns>
    public static NamedLayout GetArgumentNames(string msgId, string? pluralMsgId, List<string> names)
    {
        if ((pluralMsgId != null && !TryAddNames(pluralMsgId, names)) || !TryAddNames(msgId, names))
        {
            return NamedLayout.Malformed;
        }

        if (IsNumbered(names))
        {
            return NamedLayout.Numbered;
        }

        return FindMisplaced(names) < 0 ? NamedLayout.Named : NamedLayout.Misplaced;
    }

    /// <summary>
    /// Finds the first numeric name that is not at its own argument index, which makes a named msgid <see cref="NamedLayout.Misplaced"/>.
    /// </summary>
    /// <param name="names">The argument names, in argument order.</param>
    /// <returns>The index of the name, or -1 when every numeric name is at its own.</returns>
    public static int FindMisplaced(IReadOnlyList<string> names)
    {
        for (var index = 0; index < names.Count; index++)
        {
            if (TryParseIndex(names[index], out var value) && value != index)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>
    /// Reads the argument index of a numeric name, as <c>string.Format</c> does: spaces after the digits are allowed.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="index">The argument index.</param>
    /// <returns><see langword="true"/> when the name is numeric.</returns>
    public static bool TryParseIndex(string name, out int index)
    {
        return TryParseIndex(name, 0, name.Length, out index);
    }

    /// <summary>
    /// Determines whether every name is numeric, which makes the msgid a legacy numbered one. A msgid without holes is numbered too.
    /// </summary>
    /// <param name="names">The argument names.</param>
    /// <returns><see langword="true"/> when every name is numeric.</returns>
    public static bool IsNumbered(IReadOnlyList<string> names)
    {
        for (var index = 0; index < names.Count; index++)
        {
            if (!TryParseIndex(names[index], out _))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Converts a translation to an indexed composite format for the argument names. An alignment or a format the translation writes wins,
    /// else the code's applies, each by itself.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Each hole becomes its argument index, followed by an alignment and a format: with the code's <c>,10:N2</c>, <c>{price}</c> gives
    /// <c>{0,10:N2}</c>, <c>{price:N0}</c> gives <c>{0,10:N0}</c> and <c>{price,0}</c>, which removes the width, gives <c>{0,0:N2}</c>. An
    /// empty format, <c>{price:}</c>, is written too: it gives the plain value.
    /// </para>
    /// <para>
    /// In a translation of a named msgid, a numeric hole below the argument count is taken as that index, so a translation that was
    /// converted to indices already still works.
    /// </para>
    /// <para>
    /// An unknown name, a numeric hole that is not below the argument count and malformed braces reject the text; an alignment or a format
    /// that cannot be used does not (<see cref="TryConvertWithCodeFormats"/>). <c>{{</c> and <c>}}</c> are kept. A text that needs no change is
    /// returned as it is.
    /// </para>
    /// </remarks>
    /// <param name="text">The translation.</param>
    /// <param name="names">The argument names, in argument order.</param>
    /// <param name="suffixes">The code's alignment and format of each argument, such as <c>,10:N1</c>, or <see langword="null"/> for none.</param>
    /// <param name="numbered">Whether the msgid is a legacy numbered one (<see cref="IsNumbered(IReadOnlyList{string})"/>).</param>
    /// <returns>The indexed composite format, or <see langword="null"/> when the text is rejected.</returns>
    public static string? TryConvert(string text, IReadOnlyList<string> names, IReadOnlyList<string>? suffixes, bool numbered)
    {
        return Convert(text, names, names.Count, suffixes, numbered, false);
    }

    /// <summary>
    /// Converts a text as <see cref="TryConvert"/> does, but with the code's alignments and formats only: the source text, and a
    /// translation whose own could not be used.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="names">The argument names, in argument order.</param>
    /// <param name="suffixes">The code's alignment and format of each argument.</param>
    /// <param name="numbered">Whether the msgid is a legacy numbered one.</param>
    /// <returns>The indexed composite format, or <see langword="null"/> when the text is rejected.</returns>
    public static string? TryConvertWithCodeFormats(string text, IReadOnlyList<string> names, IReadOnlyList<string> suffixes, bool numbered)
    {
        return Convert(text, names, names.Count, suffixes, numbered, true);
    }

    /// <summary>
    /// Converts a translation of a numbered text known only at run time, as <see cref="TryConvert"/> does. A number that the text does not have
    /// is kept, because the arguments decide whether it can be formatted: it is an argument without an alignment or a format of the code's.
    /// </summary>
    /// <param name="text">The translation.</param>
    /// <param name="suffixes">The code's alignment and format of each argument.</param>
    /// <param name="useCodeFormatsOnly">Whether to use the code's alignments and formats only (<see cref="TryConvertWithCodeFormats"/>).</param>
    /// <returns>The composite format, or <see langword="null"/> when a placeholder is not a number or a brace is malformed.</returns>
    public static string? TryConvertNumbered(string text, IReadOnlyList<string> suffixes, bool useCodeFormatsOnly)
    {
        return Convert(text, System.Array.Empty<string>(), int.MaxValue, suffixes, true, useCodeFormatsOnly);
    }

    /// <summary>
    /// Removes the alignment and format of every hole of a named text written by hand, such as a XAML msgid: <c>{Price:N2} each</c> gives
    /// <c>{Price} each</c>, the msgid the catalog has, because formats and alignments stay in code, as in a C# msgid.
    /// </summary>
    /// <param name="text">The text, whose holes are well formed.</param>
    /// <returns>The text without specs; the text itself when it has none.</returns>
    public static string RemoveSuffixes(string text)
    {
        StringBuilder? builder = null;
        var copiedUntil = 0;
        var position = 0;
        while (NextHole(text, ref position, out _, out var nameEnd) == HoleResult.Hole)
        {
            var itemEnd = position - 1;
            if (nameEnd == itemEnd)
            {
                continue;
            }

            builder ??= new StringBuilder(text.Length);
            builder.Append(text, copiedUntil, nameEnd - copiedUntil);
            copiedUntil = itemEnd;
        }

        return builder is null ? text : builder.Append(text, copiedUntil, text.Length - copiedUntil).ToString();
    }

    /// <summary>
    /// Gets the msgid a catalog holds for a text written by hand, such as a XAML text: a named text without its alignments and formats, which
    /// stay in code (<see cref="RemoveSuffixes"/>), so <c>{Price:N2} each</c> is the entry <c>{Price} each</c>; any other text as written, so a
    /// numbered <c>Balance: {0:N2}</c> keeps its spec. The run time looks texts up by it and sgx extracts it, so both agree.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="layout">The layout of the text's holes (<see cref="GetArgumentNames"/>).</param>
    /// <returns>The catalog msgid.</returns>
    public static string GetCatalogMsgId(string text, NamedLayout layout)
    {
        return layout == NamedLayout.Named ? RemoveSuffixes(text) : text;
    }

    /// <summary>
    /// Gets the alignment and format that a text written by hand, such as a XAML msgid, gives each argument: the <c>,alignment:format</c>
    /// of the first hole of the argument's name, in msgid_plural first, then in msgid; empty when that hole has none.
    /// </summary>
    /// <remarks>
    /// A msgid written in code has no specs (they stay in code); a msgid written in XAML has nowhere else to put them, so its specs act as
    /// the code's: they apply to every hole of the name in the source text, and in a translation where it writes none of its own.
    /// </remarks>
    /// <param name="msgId">The msgid.</param>
    /// <param name="pluralMsgId">The msgid_plural, or <see langword="null"/>.</param>
    /// <param name="names">The argument names, as <see cref="GetArgumentNames"/> returns them.</param>
    /// <returns>The suffix of each argument.</returns>
    public static string[] GetSuffixes(string msgId, string? pluralMsgId, IReadOnlyList<string> names)
    {
        var suffixes = new string?[names.Count];
        if (pluralMsgId != null)
        {
            AddSuffixes(pluralMsgId, names, suffixes);
        }

        AddSuffixes(msgId, names, suffixes);
        var result = new string[suffixes.Length];
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = suffixes[index] ?? string.Empty;
        }

        return result;
    }

    /// <summary>
    /// Adds every hole of a format with its <c>,alignment:format</c>, in order of appearance, so a check can see a name written twice with
    /// different specs, which <see cref="GetSuffixes"/> reduces to the first.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <param name="holes">The holes: the name and its suffix, empty when it has none.</param>
    /// <returns><see langword="false"/> when the format is malformed.</returns>
    public static bool TryAddHoles(string format, List<KeyValuePair<string, string>> holes)
    {
        var position = 0;
        while (true)
        {
            var result = NextHole(format, ref position, out var nameStart, out var nameEnd);
            if (result != HoleResult.Hole)
            {
                return result == HoleResult.End;
            }

            holes.Add(new KeyValuePair<string, string>(format.Substring(nameStart, nameEnd - nameStart), format.Substring(nameEnd, position - 1 - nameEnd)));
        }
    }

    /// <summary>
    /// Adds the names of a format that are not in the list yet, in order of appearance.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <param name="names">The names.</param>
    /// <returns><see langword="false"/> when the format is malformed.</returns>
    public static bool TryAddNames(string format, List<string> names)
    {
        var position = 0;
        while (true)
        {
            var result = NextHole(format, ref position, out var nameStart, out var nameEnd);
            if (result != HoleResult.Hole)
            {
                return result == HoleResult.End;
            }

            if (IndexOf(names, format, nameStart, nameEnd) < 0)
            {
                names.Add(format.Substring(nameStart, nameEnd - nameStart));
            }
        }
    }

    /// <summary>
    /// Finds the next hole from <paramref name="position"/>, which is set just past its closing brace.
    /// </summary>
    private static HoleResult NextHole(string text, ref int position, out int nameStart, out int nameEnd)
    {
        nameStart = 0;
        nameEnd = 0;
        var length = text.Length;
        var i = position;
        while (i < length)
        {
            var character = text[i];
            if (character != '{' && character != '}')
            {
                i++;
                continue;
            }

            if (i + 1 < length && text[i + 1] == character)
            {
                i += 2;
                continue;
            }

            if (character == '}')
            {
                return HoleResult.Malformed;
            }

            nameStart = ++i;
            while (i < length && text[i] != ',' && text[i] != ':' && text[i] != '{' && text[i] != '}')
            {
                i++;
            }

            nameEnd = i;
            while (i < length && text[i] != '{' && text[i] != '}')
            {
                i++;
            }

            if (nameEnd == nameStart || i == length || text[i] == '{')
            {
                return HoleResult.Malformed;
            }

            position = i + 1;
            return HoleResult.Hole;
        }

        position = length;
        return HoleResult.End;
    }

    private static string? Convert(string text, IReadOnlyList<string> names, int argumentCount, IReadOnlyList<string>? suffixes, bool numbered, bool useCodeFormatsOnly)
    {
        StringBuilder? builder = null;
        var copiedUntil = 0;
        var position = 0;
        while (true)
        {
            var result = NextHole(text, ref position, out var nameStart, out var nameEnd);
            if (result == HoleResult.End)
            {
                break;
            }

            if (result == HoleResult.Malformed)
            {
                return null;
            }

            var itemEnd = position - 1;
            int index;
            if (numbered)
            {
                if (!TryParseIndex(text, nameStart, nameEnd, out index) || index >= argumentCount)
                {
                    return null;
                }
            }
            else
            {
                index = IndexOf(names, text, nameStart, nameEnd);
                if (index < 0 && (!TryParseIndex(text, nameStart, nameEnd, out index) || index >= argumentCount))
                {
                    return null;
                }
            }

            var suffix = suffixes is null || index >= suffixes.Count ? string.Empty : suffixes[index];
            if (nameEnd != itemEnd && !useCodeFormatsOnly)
            {
                suffix = MergeSuffixes(text.Substring(nameEnd, itemEnd - nameEnd), suffix);
            }

            var indexText = index.ToString(CultureInfo.InvariantCulture);
            if (itemEnd - nameStart == indexText.Length + suffix.Length
                && string.CompareOrdinal(text, nameStart, indexText, 0, indexText.Length) == 0
                && string.CompareOrdinal(text, nameStart + indexText.Length, suffix, 0, suffix.Length) == 0)
            {
                continue;
            }

            builder ??= new StringBuilder(text.Length + 8);
            builder.Append(text, copiedUntil, nameStart - copiedUntil).Append(indexText).Append(suffix);
            copiedUntil = itemEnd;
        }

        return builder is null ? text : builder.Append(text, copiedUntil, text.Length - copiedUntil).ToString();
    }

    private static void AddSuffixes(string format, IReadOnlyList<string> names, string?[] suffixes)
    {
        var position = 0;
        while (NextHole(format, ref position, out var nameStart, out var nameEnd) == HoleResult.Hole)
        {
            var index = IndexOf(names, format, nameStart, nameEnd);
            if (index >= 0 && suffixes[index] == null)
            {
                suffixes[index] = format.Substring(nameEnd, position - 1 - nameEnd);
            }
        }
    }

    /// <summary>
    /// Merges the alignment and format a translation writes with the code's: each part is the translation's when it writes one.
    /// </summary>
    private static string MergeSuffixes(string suffix, string codeSuffix)
    {
        var hasAlignment = suffix[0] == ',';
        var hasFormat = suffix.IndexOf(':') >= 0;
        var codeColon = codeSuffix.IndexOf(':');
        if (hasAlignment)
        {
            return hasFormat || codeColon < 0 ? suffix : suffix + codeSuffix.Substring(codeColon);
        }

        return (codeColon < 0 ? codeSuffix : codeSuffix.Substring(0, codeColon)) + suffix;
    }

    private static int IndexOf(IReadOnlyList<string> names, string text, int start, int end)
    {
        var length = end - start;
        for (var index = 0; index < names.Count; index++)
        {
            var name = names[index];
            if (name.Length == length && string.CompareOrdinal(name, 0, text, start, length) == 0)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>
    /// Reads a numeric name, allowing spaces after the digits as <c>string.Format</c> does.
    /// </summary>
    private static bool TryParseIndex(string text, int start, int end, out int value)
    {
        value = 0;
        while (end > start && text[end - 1] == ' ')
        {
            end--;
        }

        if (end == start || end - start > MaxIndexDigits)
        {
            return false;
        }

        for (var i = start; i < end; i++)
        {
            var character = text[i];
            if (character < '0' || character > '9')
            {
                value = 0;
                return false;
            }

            value = (value * 10) + (character - '0');
        }

        return true;
    }

    private enum HoleResult
    {
        End,
        Hole,
        Malformed,
    }
}
