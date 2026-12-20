// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FormatDirectives.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Po;

/// <summary>
/// The places GNU gettext 1.0's writer will not break a string because of its format directives, for the format language of the entry
/// (the first format flag in gettext's order).
/// </summary>
/// <remarks>
/// <para><c>csharp-format</c>: no break inside a directive, for the directives before the first error.</para>
/// <para><c>python-brace-format</c>: gettext 1.0 records the directives at offsets relative to each directive's own start, so no break
/// inside the directives themselves is prevented; instead no break is made before the bytes 1 to n - 1 of the whole string, n being the
/// length of the shortest directive before the first error, unless that error lies within those bytes. Found by probing msgcat
/// (b1/probe2 in the workflow scratchpad).</para>
/// <para>Other languages: not modelled; no break is prevented.</para>
/// </remarks>
internal static class FormatDirectives
{
    private const string PythonBrace = "python-brace";
    private const string CSharp = "csharp";

    /// <summary>
    /// Gets, for each character of a value, whether gettext's writer will not break before it because of format directives.
    /// </summary>
    /// <param name="value">The unescaped value.</param>
    /// <param name="language">The format language, such as <c>python-brace</c> or <c>csharp</c>, or <see langword="null"/>.</param>
    /// <returns>The prohibited positions, or <see langword="null"/> when there are none.</returns>
    public static bool[]? GetProhibitedBreaks(string value, string? language)
    {
        return language switch
        {
            PythonBrace => GetPythonBraceBreaks(value),
            CSharp => GetCSharpBreaks(value),
            _ => null,
        };
    }

    private static bool[]? GetCSharpBreaks(string value)
    {
        bool[]? prohibited = null;
        var position = 0;
        while (position < value.Length)
        {
            var character = value[position];
            if (character == '{' || character == '}')
            {
                if (At(value, position + 1) == character)
                {
                    position += 2;
                    continue;
                }

                if (character == '}' || !TryParseCSharpDirective(value, position, out var end))
                {
                    return prohibited;
                }

                prohibited ??= new bool[value.Length];
                for (var index = position + 1; index <= end; index++)
                {
                    prohibited[index] = true;
                }

                position = end + 1;
                continue;
            }

            position++;
        }

        return prohibited;
    }

    private static bool TryParseCSharpDirective(string value, int start, out int end)
    {
        // '{' number [',' ['-'] number] [':' format] '}', as gettext's format-csharp.c reads it: no spaces.
        end = start + 1;
        if (!SkipDigits(value, ref end))
        {
            return false;
        }

        if (At(value, end) == ',')
        {
            end++;
            if (At(value, end) == '-')
            {
                end++;
            }

            if (!SkipDigits(value, ref end))
            {
                return false;
            }
        }

        if (At(value, end) == ':')
        {
            end++;
            while (end < value.Length && value[end] != '}')
            {
                end++;
            }
        }

        return At(value, end) == '}';
    }

    private static bool[]? GetPythonBraceBreaks(string value)
    {
        var shortest = int.MaxValue;
        var error = -1;
        var position = 0;
        while (position < value.Length)
        {
            if (value[position] != '{')
            {
                position++;
                continue;
            }

            if (At(value, position + 1) == '{')
            {
                position += 2;
                continue;
            }

            if (!TryParsePythonBraceDirective(value, position, true, out var end, out error))
            {
                break;
            }

            if (end - position < shortest)
            {
                shortest = end - position;
            }

            position = end + 1;
        }

        if (shortest == int.MaxValue || (error >= 0 && error <= shortest))
        {
            return null;
        }

        var prohibited = new bool[value.Length];
        var offset = 0;
        for (var index = 0; index < value.Length && offset <= shortest; index++)
        {
            if (offset >= 1)
            {
                prohibited[index] = true;
            }

            var character = value[index];
            if (char.IsHighSurrogate(character) && index + 1 < value.Length && char.IsLowSurrogate(value[index + 1]))
            {
                offset += 4;
                index++;
                continue;
            }

            offset += character < 0x80 ? 1 : character < 0x800 ? 2 : 3;
        }

        return prohibited;
    }

    /// <summary>
    /// Reads a directive as gettext's format-python-brace.c does, giving its end or the offset of the error from the directive's start.
    /// </summary>
    private static bool TryParsePythonBraceDirective(string value, int start, bool isTopLevel, out int end, out int error)
    {
        end = start + 1;
        error = -1;
        if (!SkipFieldName(value, ref end, true))
        {
            error = ErrorAt(value, start, end);
            return false;
        }

        while (true)
        {
            var character = At(value, end);
            if (character == '.')
            {
                end++;
                if (!SkipFieldName(value, ref end, false))
                {
                    error = ErrorAt(value, start, end);
                    return false;
                }
            }
            else if (character == '[')
            {
                end++;
                if (!SkipFieldName(value, ref end, true))
                {
                    error = ErrorAt(value, start, end);
                    return false;
                }

                if (At(value, end) != ']')
                {
                    error = end - 1 - start;
                    return false;
                }

                end++;
            }
            else
            {
                break;
            }
        }

        if (At(value, end) == ':')
        {
            if (!isTopLevel)
            {
                error = end - 1 - start;
                return false;
            }

            end++;
            if (At(value, end) == '{')
            {
                if (!TryParsePythonBraceDirective(value, end, false, out var nestedEnd, out _))
                {
                    error = end - 1 - start;
                    return false;
                }

                end = nestedEnd + 1;
            }
            else
            {
                SkipFormatSpec(value, ref end);
            }
        }

        if (At(value, end) != '}')
        {
            error = end - 1 - start;
            return false;
        }

        return true;
    }

    private static void SkipFormatSpec(string value, ref int end)
    {
        // [[fill]align][sign][#][0][width][.precision][type]; the fill is one byte in gettext, so an ASCII character.
        var first = At(value, end);
        if (first != '\0' && first < 0x80 && IsAlign(At(value, end + 1)))
        {
            end += 2;
        }
        else if (IsAlign(first))
        {
            end++;
        }

        if (At(value, end) is '+' or '-' or ' ')
        {
            end++;
        }

        if (At(value, end) == '#')
        {
            end++;
        }

        if (At(value, end) == '0')
        {
            end++;
        }

        SkipDigits(value, ref end);
        if (At(value, end) == '.' && IsDigit(At(value, end + 1)))
        {
            end++;
            SkipDigits(value, ref end);
        }

        if ("bcdoxXneEfFgG%".IndexOf(At(value, end)) >= 0 && At(value, end) != '\0')
        {
            end++;
        }
    }

    private static bool SkipFieldName(string value, ref int end, bool allowNumber)
    {
        var character = At(value, end);
        if (allowNumber && IsDigit(character))
        {
            return SkipDigits(value, ref end);
        }

        if (!IsIdentifierStart(character))
        {
            return false;
        }

        end++;
        while (IsIdentifierStart(At(value, end)) || IsDigit(At(value, end)))
        {
            end++;
        }

        return true;
    }

    private static int ErrorAt(string value, int start, int position)
    {
        // gettext marks the character that cannot start a name, or the last one when the string ends.
        return (position < value.Length ? position : position - 1) - start;
    }

    private static bool SkipDigits(string value, ref int end)
    {
        var start = end;
        while (IsDigit(At(value, end)))
        {
            end++;
        }

        return end > start;
    }

    private static char At(string value, int index)
    {
        return index < value.Length ? value[index] : '\0';
    }

    private static bool IsDigit(char character)
    {
        return character is >= '0' and <= '9';
    }

    private static bool IsIdentifierStart(char character)
    {
        return character is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or '_';
    }

    private static bool IsAlign(char character)
    {
        return character is '<' or '>' or '=' or '^';
    }
}
