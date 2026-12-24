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

    // The formats whose failure was traced, by reference: a translation is the catalog entry's string and a msgid the code's, so the same
    // text comes back on every language switch and every change of a value.
    private static readonly ConditionalWeakTable<string, object> TracedFormats = new ConditionalWeakTable<string, object>();

    /// <summary>
    /// Formats the translation with the arguments; when the translation is not a valid composite format for them, formats the
    /// fallback (the msgid) instead, and when that fails too, returns the translation unformatted. The first failure of each format is
    /// traced. A format that failed is tried again, because it may be valid for another argument or format provider: <c>{0:D3}</c> takes a
    /// whole number, but not a <see cref="double"/>.
    /// </summary>
    /// <param name="formatProvider">The culture (or another format provider) to format with.</param>
    /// <param name="translation">The translated composite format.</param>
    /// <param name="fallback">The untranslated composite format.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The formatted text.</returns>
    public static string Format(IFormatProvider formatProvider, string translation, string fallback, object?[] arguments)
    {
        return Format(formatProvider, translation, fallback, arguments, arguments.Length);
    }

    /// <summary>
    /// Formats the translation with the arguments, as <see cref="Format(IFormatProvider, string, string, object?[])"/> does, with an array of
    /// arguments that may be longer than the arguments: the formats refer only to the first <paramref name="argumentCount"/>.
    /// </summary>
    /// <param name="formatProvider">The culture (or another format provider) to format with.</param>
    /// <param name="translation">The translated composite format.</param>
    /// <param name="fallback">The untranslated composite format.</param>
    /// <param name="arguments">The arguments, from index 0.</param>
    /// <param name="argumentCount">The number of arguments.</param>
    /// <returns>The formatted text.</returns>
    public static string Format(IFormatProvider formatProvider, string translation, string fallback, object?[] arguments, int argumentCount)
    {
        try
        {
            return string.Format(formatProvider, translation, arguments);
        }
        catch (FormatException exception)
        {
            if (IsFirstFailure(translation))
            {
                Trace.TraceWarning($"Sundew.GetText: the translation \"{translation}\" of \"{fallback}\" could not be formatted with {argumentCount} argument(s), so the msgid is formatted instead: {exception.Message}");
            }
        }

        if (!ReferenceEquals(translation, fallback) && !string.Equals(translation, fallback, StringComparison.Ordinal))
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

        return translation;
    }

    private static bool IsFirstFailure(string format)
    {
        if (TracedFormats.TryGetValue(format, out _))
        {
            return false;
        }

        TracedFormats.AddOrUpdate(format, Traced);
        return true;
    }
}
