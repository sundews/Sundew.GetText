// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SafeFormat.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

/// <summary>
/// Formats a translation without throwing: a broken translation must not take a screen down.
/// </summary>
internal static class SafeFormat
{
    private static readonly object Traced = new object();

    // The texts whose failure was traced, by reference: a translation is the catalog entry's string and a msgid the code's, so the same
    // text comes back on every language switch and every change of a value. Also the lock for finding and adding one.
    private static readonly ConditionalWeakTable<string, object> TracedFormats = new ConditionalWeakTable<string, object>();

    /// <summary>
    /// Formats the translation with the arguments, as written.
    /// </summary>
    /// <param name="formatProvider">The culture (or another format provider) to format with.</param>
    /// <param name="translation">The translated composite format.</param>
    /// <param name="fallback">The untranslated composite format.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The formatted text.</returns>
    public static string Format(IFormatProvider formatProvider, string translation, string fallback, object?[] arguments)
    {
        return Format(formatProvider, translation, fallback, arguments, arguments.Length, null, null);
    }

    /// <summary>
    /// Formats the indexed format of a translation with the arguments. When that fails because of an alignment or a format the translation
    /// writes itself, whatever the type of the exception, it is formatted once more with the code's; when that fails too, or the translation
    /// writes none and is not a valid composite format for the arguments, the fallback (the msgid) is formatted instead, and when that is
    /// not valid either, the format is returned unformatted.
    /// </summary>
    /// <remarks>
    /// The first failure of each translation is traced. A format that failed is tried again, because it may be valid for another argument
    /// or format provider: <c>{0:D3}</c> takes a whole number, but not a <see cref="double"/>.
    /// </remarks>
    /// <param name="formatProvider">The culture (or another format provider) to format with.</param>
    /// <param name="format">The indexed composite format.</param>
    /// <param name="fallback">The indexed composite format of the msgid.</param>
    /// <param name="arguments">The arguments, from index 0; the array may be longer, the formats refer only to the first <paramref name="argumentCount"/>.</param>
    /// <param name="argumentCount">The number of arguments.</param>
    /// <param name="translation">The translation <paramref name="format"/> was converted from, or <see langword="null"/> when it is the fallback.</param>
    /// <param name="codeFormats">The code's alignments and formats, or <see langword="null"/>.</param>
    /// <returns>The formatted text.</returns>
    public static string Format(IFormatProvider formatProvider, string format, string fallback, object?[] arguments, int argumentCount, string? translation, ICodeFormats? codeFormats)
    {
        try
        {
            return string.Format(formatProvider, format, arguments);
        }
        catch (Exception exception) when (TryGetCodeFormat(translation, codeFormats, format, out var codeFormat) || exception is FormatException)
        {
            var formatted = codeFormat is null ? null : TryFormat(formatProvider, codeFormat, arguments);
            if (IsFirstFailure(translation ?? format))
            {
                Trace.TraceWarning(formatted is null
                    ? $"Sundew.GetText: the translation \"{translation ?? format}\" of \"{fallback}\" could not be formatted with {argumentCount} argument(s), so the msgid is formatted instead: {exception.Message}"
                    : $"Sundew.GetText: an alignment or format in the translation \"{translation}\" of \"{fallback}\" could not be used, so the translation is formatted with the code's: {exception.GetType().Name}: {exception.Message}");
            }

            if (formatted != null)
            {
                return formatted;
            }
        }

        if (!ReferenceEquals(format, fallback) && !string.Equals(format, fallback, StringComparison.Ordinal))
        {
            try
            {
                return string.Format(formatProvider, fallback, arguments);
            }
            catch (FormatException exception)
            {
                if (IsFirstFailure(fallback))
                {
                    Trace.TraceWarning($"Sundew.GetText: \"{fallback}\" could not be formatted with {argumentCount} argument(s), so it is shown unformatted: {exception.Message}");
                }
            }
        }

        return format;
    }

    /// <summary>
    /// Determines whether this is the first failure of a text, which is the one to trace; only once for each text, also when several threads
    /// format it at the same time.
    /// </summary>
    /// <param name="text">The translation or the msgid, found by its reference.</param>
    /// <returns><see langword="true"/> the first time.</returns>
    public static bool IsFirstFailure(string text)
    {
        lock (TracedFormats)
        {
            if (TracedFormats.TryGetValue(text, out _))
            {
                return false;
            }

            TracedFormats.Add(text, Traced);
            return true;
        }
    }

    /// <summary>
    /// Determines whether a translation writes alignments or formats of its own, and gets its format with the code's; <see langword="null"/>
    /// when the code has none to use instead, so the msgid is formatted.
    /// </summary>
    private static bool TryGetCodeFormat(string? translation, ICodeFormats? codeFormats, string format, out string? codeFormat)
    {
        codeFormat = null;
        if (translation is null || codeFormats is null)
        {
            return false;
        }

        codeFormat = codeFormats.GetCodeFormat(translation);
        if (string.Equals(codeFormat, format, StringComparison.Ordinal))
        {
            codeFormat = null;
            return false;
        }

        return true;
    }

    private static string? TryFormat(IFormatProvider formatProvider, string format, object?[] arguments)
    {
        try
        {
            return string.Format(formatProvider, format, arguments);
        }
        catch (Exception)
        {
            // Not the fault of the translation's own format, then: the msgid is formatted, which throws what an argument itself throws.
            return null;
        }
    }
}
