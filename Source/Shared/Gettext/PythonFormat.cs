// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PythonFormat.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Shared;

using System;

/// <summary>
/// Recognises a format that is written for Python (<c>.2f</c>, <c>&gt;10</c>, <c>%Y-%m-%d</c>), which .NET mostly shows as text. Shared by the
/// XAML generators, the build task and sgx.
/// </summary>
internal static class PythonFormat
{
    private const string Types = "bcdeEfFgGnosxX%";
    private const string FixedTypes = "eEfF";

    // The letters that may follow % in a .NET date format of one letter, such as %d.
    private const string DateLetters = "dfFghHKmMstyz";

    /// <summary>
    /// Determines whether a format looks like Python's.
    /// </summary>
    /// <remarks>
    /// It is a guess, so a format that .NET can mean is left alone: one that is made of <c>0</c>, <c>#</c> and <c>,</c>, with an optional
    /// decimal part of <c>0</c> and <c>#</c>, and at most one letter or <c>%</c>, such as <c>#,##0.0%</c> or <c>0.0s</c>. A digit from 1 to 9
    /// is a width or a precision in Python and plain text in such a .NET format, and <c>,</c> without a digit means thousands only in Python.
    /// </remarks>
    /// <param name="format">The format, without its colon.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool LooksLikePython(string format)
    {
        if (format.Length == 0)
        {
            return false;
        }

        if (IsAlignment(format[0]))
        {
            return format.Length == 1 || IsNumberFormat(format.Substring(1));
        }

        if (format.Length > 1 && IsAlignment(format[1]))
        {
            return format.Length == 2 || IsNumberFormat(format.Substring(2));
        }

        return IsDateFormat(format) || IsNumberFormat(format);
    }

    /// <summary>
    /// Reads <c>[sign][#][0][width][grouping][.precision][type]</c>, and what of it only Python means.
    /// </summary>
    private static bool IsNumberFormat(string format)
    {
        var position = format[0] == '+' || format[0] == '-' || format[0] == ' ' ? 1 : 0;
        var hasPlus = format[0] == '+';
        var hasPlaceholder = false;
        var hasCount = false;
        var hasGrouping = false;
        for (; position < format.Length && (IsDigit(format[position]) || format[position] == '#' || format[position] == ',' || format[position] == '_'); position++)
        {
            hasPlaceholder |= format[position] == '0' || format[position] == '#';
            hasCount |= format[position] >= '1' && format[position] <= '9';
            hasGrouping |= format[position] == ',' || format[position] == '_';
        }

        var hasPrecision = false;
        if (position < format.Length && format[position] == '.')
        {
            for (position++; position < format.Length && (IsDigit(format[position]) || format[position] == '#'); position++)
            {
                hasPrecision = true;
                hasCount |= format[position] >= '1' && format[position] <= '9';
            }

            if (!hasPrecision)
            {
                return false;
            }
        }

        var type = position < format.Length ? format[position++] : '\0';
        if (position < format.Length || (type != '\0' && Types.IndexOf(type) < 0))
        {
            return false;
        }

        if (hasCount)
        {
            return true;
        }

        if (hasPlaceholder)
        {
            return false;
        }

        // ,  ,d  ,.0f  _d  .0f  +d
        return hasGrouping || (hasPrecision ? FixedTypes.IndexOf(type) >= 0 : hasPlus && type != '\0' && type != '%');
    }

    /// <summary>
    /// Finds <c>%Y-%m-%d</c>: a <c>%</c> before two letters, or one letter that has no meaning in a .NET date format. .NET takes a <c>%</c>
    /// before several letters too, as in <c>%h'h '%m'm'</c>, but then the text between them is quoted or escaped, which it never is in Python.
    /// </summary>
    private static bool IsDateFormat(string format)
    {
        var count = 0;
        var hasDateLettersOnly = true;
        for (var index = 0; index + 1 < format.Length; index++)
        {
            var letter = format[index + 1];
            if (format[index] != '%' || !((letter >= 'a' && letter <= 'z') || (letter >= 'A' && letter <= 'Z')))
            {
                continue;
            }

            count++;
            hasDateLettersOnly &= DateLetters.IndexOf(letter) >= 0;
            if (index == 0 && !hasDateLettersOnly)
            {
                return true;
            }
        }

        return count > 1 && !(hasDateLettersOnly && HasLiteral(format));
    }

    /// <summary>
    /// Finds text that is quoted or escaped as in a .NET format: <c>'h '</c>, <c>"h "</c> or <c>\:</c>.
    /// </summary>
    private static bool HasLiteral(string format)
    {
        return format.IndexOf('\\') >= 0 || format.IndexOf('\'') != format.LastIndexOf('\'') || format.IndexOf('"') != format.LastIndexOf('"');
    }

    private static bool IsDigit(char character)
    {
        return character >= '0' && character <= '9';
    }

    private static bool IsAlignment(char character)
    {
        return character == '<' || character == '>' || character == '^';
    }
}
