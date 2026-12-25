// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PythonBraceSyntax.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Gettext;

/// <summary>
/// The syntax of a <c>python-brace-format</c> string as <c>msgfmt -c</c> of GNU gettext 1.0 reads it (found by probing it), so
/// <c>sgx import</c> does not take a translation that the next <c>sgx compile</c> rejects: a field name (<c>[A-Za-z0-9_]</c>, digits alone or
/// a name), then <c>.name</c> and <c>[key]</c> parts, then an optional format specifier: one nested <c>{name}</c>, or
/// <c>[[fill]align][sign][#][0][width][.precision][type]</c> with a type of <c>bcdoxXneEfFgG%</c>. No conversion (<c>!r</c>); <c>{{</c> and
/// <c>}}</c> are literal braces and a lone <c>}</c> is text. A .NET format such as <c>{count:N0}</c> is not valid, so the .NET formats are
/// removed before (<see cref="Sundew.GetText.Shared.TranslationFormats"/>).
/// </summary>
internal static class PythonBraceSyntax
{
    /// <summary>
    /// Determines whether a string is valid.
    /// </summary>
    /// <param name="text">The string.</param>
    /// <returns><see langword="true"/> when msgfmt reads it as a valid Python brace format string.</returns>
    public static bool IsValid(string text)
    {
        var index = 0;
        while (index < text.Length)
        {
            if (text[index] != '{')
            {
                index++;
                continue;
            }

            if (index + 1 < text.Length && text[index + 1] == '{')
            {
                index += 2;
                continue;
            }

            index++;
            if (!ReadField(text, ref index))
            {
                return false;
            }

            if (index < text.Length && text[index] == ':')
            {
                index++;
                if (!ReadSpecifier(text, ref index))
                {
                    return false;
                }
            }

            if (index >= text.Length || text[index] != '}')
            {
                return false;
            }

            index++;
        }

        return true;
    }

    private static bool ReadField(string text, ref int index)
    {
        if (index < text.Length && text[index] is '}' or ':')
        {
            // An empty field name is numbered automatically: {} is the next argument.
            return true;
        }

        if (index >= text.Length || !IsNameCharacter(text[index]))
        {
            return false;
        }

        if (char.IsAsciiDigit(text[index]))
        {
            while (index < text.Length && char.IsAsciiDigit(text[index]))
            {
                index++;
            }
        }
        else
        {
            while (index < text.Length && IsNameCharacter(text[index]))
            {
                index++;
            }
        }

        while (index < text.Length && text[index] is '.' or '[')
        {
            if (text[index] == '.')
            {
                index++;
                var start = index;
                while (index < text.Length && IsNameCharacter(text[index]))
                {
                    index++;
                }

                if (index == start)
                {
                    return false;
                }

                continue;
            }

            index++;
            var keyStart = index;
            while (index < text.Length && IsNameCharacter(text[index]))
            {
                index++;
            }

            if (index == keyStart || index >= text.Length || text[index] != ']')
            {
                return false;
            }

            index++;
        }

        return true;
    }

    private static bool ReadSpecifier(string text, ref int index)
    {
        if (index < text.Length && text[index] == '{')
        {
            // One nested directive, which has no specifier of its own and ends the specifier.
            index++;
            return ReadField(text, ref index) && index < text.Length && text[index++] == '}';
        }

        if (index + 1 < text.Length && IsAlign(text[index + 1]))
        {
            index += 2;
        }
        else if (index < text.Length && IsAlign(text[index]))
        {
            index++;
        }

        if (index < text.Length && text[index] is '+' or '-' or ' ')
        {
            index++;
        }

        if (index < text.Length && text[index] == '#')
        {
            index++;
        }

        if (index < text.Length && text[index] == '0')
        {
            index++;
        }

        while (index < text.Length && char.IsAsciiDigit(text[index]))
        {
            index++;
        }

        if (index < text.Length && text[index] == '.')
        {
            index++;
            if (index >= text.Length || !char.IsAsciiDigit(text[index]))
            {
                return false;
            }

            while (index < text.Length && char.IsAsciiDigit(text[index]))
            {
                index++;
            }
        }

        if (index < text.Length && text[index] is 'b' or 'c' or 'd' or 'o' or 'x' or 'X' or 'n' or 'e' or 'E' or 'f' or 'F' or 'g' or 'G' or '%')
        {
            index++;
        }

        return true;
    }

    private static bool IsAlign(char character)
    {
        return character is '<' or '>' or '=' or '^';
    }

    private static bool IsNameCharacter(char character)
    {
        return char.IsAsciiLetterOrDigit(character) || character == '_';
    }
}
