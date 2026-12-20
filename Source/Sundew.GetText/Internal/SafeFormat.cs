// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SafeFormat.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;

/// <summary>
/// Formats a translation without throwing: a broken translation must not take a screen down.
/// </summary>
internal static class SafeFormat
{
    // The formats that failed, by reference; empty until a format fails, so an application without broken translations never looks.
    private static readonly ConditionalWeakTable<string, Failure> Failures = new ConditionalWeakTable<string, Failure>();
    private static bool anyFailure;

    /// <summary>
    /// Formats the translation with the arguments; when the translation is not a valid composite format for them, formats the
    /// fallback (the msgid) instead, and when that fails too, returns the translation unformatted. Each failure is traced once: a format
    /// that failed is not tried again with as many arguments.
    /// </summary>
    /// <param name="culture">The culture to format with.</param>
    /// <param name="translation">The translated composite format.</param>
    /// <param name="fallback">The untranslated composite format.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The formatted text.</returns>
    public static string Format(CultureInfo culture, string translation, string fallback, object?[] arguments)
    {
        return Format(culture, translation, fallback, arguments, arguments.Length);
    }

    /// <summary>
    /// Formats the translation with the arguments, as <see cref="Format(CultureInfo, string, string, object?[])"/> does, with an array of
    /// arguments that may be longer than the arguments: the formats refer only to the first <paramref name="argumentCount"/>.
    /// </summary>
    /// <param name="culture">The culture to format with.</param>
    /// <param name="translation">The translated composite format.</param>
    /// <param name="fallback">The untranslated composite format.</param>
    /// <param name="arguments">The arguments, from index 0.</param>
    /// <param name="argumentCount">The number of arguments.</param>
    /// <returns>The formatted text.</returns>
    public static string Format(CultureInfo culture, string translation, string fallback, object?[] arguments, int argumentCount)
    {
        if (!HasFailed(translation, argumentCount))
        {
            try
            {
                return string.Format(culture, translation, arguments);
            }
            catch (FormatException exception)
            {
                Failures.AddOrUpdate(translation, new Failure(argumentCount));
                Volatile.Write(ref anyFailure, true);
                Trace.TraceWarning($"Sundew.GetText: the translation \"{translation}\" of \"{fallback}\" could not be formatted with {argumentCount} argument(s), so the msgid is formatted instead: {exception.Message}");
            }
        }

        if (!ReferenceEquals(translation, fallback) && !string.Equals(translation, fallback, StringComparison.Ordinal) && !HasFailed(fallback, argumentCount))
        {
            try
            {
                return string.Format(culture, fallback, arguments);
            }
            catch (FormatException exception)
            {
                Failures.AddOrUpdate(fallback, new Failure(argumentCount));
                Volatile.Write(ref anyFailure, true);
                Trace.TraceWarning($"Sundew.GetText: \"{fallback}\" could not be formatted with {argumentCount} argument(s), so it is shown unformatted: {exception.Message}");
            }
        }

        return translation;
    }

    /// <summary>
    /// Determines whether a format failed before with as many arguments, so it is neither formatted nor traced again: a translation is the
    /// catalog entry's string and a msgid the code's, so the same text comes back on every language switch and every change of a value.
    /// </summary>
    private static bool HasFailed(string format, int argumentCount)
    {
        return Volatile.Read(ref anyFailure) && Failures.TryGetValue(format, out var failure) && failure.ArgumentCount == argumentCount;
    }

    /// <summary>
    /// The number of arguments a format failed with.
    /// </summary>
    private sealed class Failure
    {
        public Failure(int argumentCount)
        {
            this.ArgumentCount = argumentCount;
        }

        public int ArgumentCount { get; }
    }
}
