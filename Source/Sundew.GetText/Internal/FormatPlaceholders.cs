// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FormatPlaceholders.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

/// <summary>
/// Scans a composite format string, as <c>string.Format</c> reads it: <c>{index[,alignment][:format]}</c> items, with <c>{{</c> and <c>}}</c> as literal braces.
/// </summary>
/// <remarks>Shared with the generator's analyzer, so it uses string APIs only (netstandard2.0).</remarks>
internal static class FormatPlaceholders
{
    private const int MaxIndex = 1000000;

    /// <summary>
    /// Finds the highest placeholder index.
    /// </summary>
    /// <param name="format">The format string.</param>
    /// <param name="highestIndex">The highest index; -1 when the format has no placeholders.</param>
    /// <returns><see langword="true"/> when the format is valid.</returns>
    public static bool TryGetHighestIndex(string format, out int highestIndex)
    {
        highestIndex = -1;
        var i = 0;
        while (i < format.Length)
        {
            var character = format[i];
            if (character == '}')
            {
                if (i + 1 < format.Length && format[i + 1] == '}')
                {
                    i += 2;
                    continue;
                }

                return false;
            }

            if (character != '{')
            {
                i++;
                continue;
            }

            if (i + 1 < format.Length && format[i + 1] == '{')
            {
                i += 2;
                continue;
            }

            i++;
            if (!TryReadNumber(format, ref i, out var index))
            {
                return false;
            }

            SkipSpaces(format, ref i);
            if (i < format.Length && format[i] == ',')
            {
                i++;
                SkipSpaces(format, ref i);
                if (i < format.Length && format[i] == '-')
                {
                    i++;
                }

                if (!TryReadNumber(format, ref i, out _))
                {
                    return false;
                }

                SkipSpaces(format, ref i);
            }

            if (i < format.Length && format[i] == ':')
            {
                i++;
                while (i < format.Length && format[i] != '}')
                {
                    if (format[i] == '{')
                    {
                        return false;
                    }

                    i++;
                }
            }

            if (i >= format.Length || format[i] != '}')
            {
                return false;
            }

            i++;
            if (index > highestIndex)
            {
                highestIndex = index;
            }
        }

        return true;
    }

    private static bool TryReadNumber(string format, ref int i, out int number)
    {
        number = 0;
        var start = i;
        while (i < format.Length && format[i] >= '0' && format[i] <= '9')
        {
            number = (number * 10) + (format[i] - '0');
            if (number > MaxIndex)
            {
                return false;
            }

            i++;
        }

        return i > start;
    }

    private static void SkipSpaces(string format, ref int i)
    {
        while (i < format.Length && format[i] == ' ')
        {
            i++;
        }
    }
}
