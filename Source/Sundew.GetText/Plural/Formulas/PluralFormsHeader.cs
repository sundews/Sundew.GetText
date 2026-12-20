// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralFormsHeader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural.Formulas;

using System;

/// <summary>
/// Reads <c>nplurals=</c> and <c>plural=</c> out of the value of a Plural-Forms header, such as <c>nplurals=2; plural=(n != 1);</c>, without a regular expression.
/// </summary>
/// <remarks>
/// <para>As GNU gettext, the two names are searched anywhere in the value (here ignoring case, as GetText.NET did), whitespace after
/// <c>nplurals=</c> is skipped and the formula ends at the first <c>;</c>, line break or the end of the value. The formula itself is not parsed.</para>
/// <para>Shared with Sundew.GetText.Generator (netstandard2.0): string APIs only.</para>
/// </remarks>
internal static class PluralFormsHeader
{
    private const string NPluralsName = "nplurals=";
    private const string PluralName = "plural=";

    /// <summary>
    /// Reads the number of plural forms and the formula.
    /// </summary>
    /// <param name="header">The value of the Plural-Forms header.</param>
    /// <param name="numPlurals">The number of plural forms; 0 when <c>nplurals=</c> is missing or not followed by a positive integer that fits an <see cref="int"/>.</param>
    /// <param name="formula">The trimmed text after <c>plural=</c>; <see langword="null"/> when <c>plural=</c> is missing or nothing follows it.</param>
    /// <returns><see langword="true"/> when both were found: a positive <paramref name="numPlurals"/> and a non-empty <paramref name="formula"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="header"/> is <see langword="null"/>.</exception>
    public static bool TryRead(string header, out int numPlurals, out string? formula)
    {
        if (header == null)
        {
            throw new ArgumentNullException(nameof(header));
        }

        numPlurals = ReadNumPlurals(header);
        formula = ReadFormula(header);
        return numPlurals > 0 && formula != null;
    }

    private static int ReadNumPlurals(string header)
    {
        int index = header.IndexOf(NPluralsName, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            return 0;
        }

        index += NPluralsName.Length;
        while (index < header.Length && (header[index] == ' ' || header[index] == '\t'))
        {
            index++;
        }

        long value = 0;
        int digits = 0;
        while (index < header.Length && header[index] >= '0' && header[index] <= '9')
        {
            value = (value * 10) + (header[index] - '0');
            if (value > int.MaxValue)
            {
                return 0;
            }

            digits++;
            index++;
        }

        return digits == 0 ? 0 : (int)value;
    }

    private static string? ReadFormula(string header)
    {
        int index = FindPlural(header);
        if (index < 0)
        {
            return null;
        }

        index += PluralName.Length;
        int end = index;
        while (end < header.Length && header[end] != ';' && header[end] != '\n' && header[end] != '\r')
        {
            end++;
        }

        string formula = header.Substring(index, end - index).Trim();
        return formula.Length == 0 ? null : formula;
    }

    private static int FindPlural(string header)
    {
        // "nplurals=" does not contain "plural=" ("plurals=" has an s before the '='), so the first match is the formula.
        return header.IndexOf(PluralName, StringComparison.OrdinalIgnoreCase);
    }
}
