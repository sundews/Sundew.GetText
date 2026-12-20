// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HoleNames.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Globalization;
using System.Text;

/// <summary>
/// Names a hole of an interpolated msgid from the source text of its expression, as the compiler passes it through
/// [CallerArgumentExpression] at run time and as the generator and the extractor read it from the syntax. Shared with the generator, so
/// build time and run time name holes alike.
/// </summary>
/// <remarks>
/// <para>
/// A name path is identifiers joined by <c>.</c> or <c>?.</c>; its name is the identifiers joined by <c>.</c>. Before the path is read,
/// whitespace around the whole text, parentheses around the whole expression and a leading cast to a built-in integral type are removed,
/// repeatedly. Inside the path, whitespace and newlines around the dots, the <c>@</c> of verbatim identifiers, the null-forgiving
/// <c>!</c> and a leading <c>this.</c> or <c>base.</c> are removed: <c>done</c>, <c>files.Count</c>, <c>this.total</c> (total),
/// <c>maybe?.Count</c> (maybe.Count), <c>@event</c> (event) and <c>(int)count</c> (count). The compiler has already removed outer
/// parentheses, <c>checked(...)</c>, <c>unchecked(...)</c> and <c>!</c> from the texts it passes.
/// </para>
/// <para>
/// The name is the identity of a hole (<see cref="MsgIdShape"/>): holes with the same name, the same removed casts
/// (<see cref="Derive(string?, out string?)"/>), alignment and format are one argument, so <c>{this.total}</c> and <c>{total}</c> are one,
/// while <c>{(int)ratio}</c> and <c>{ratio}</c> are two, since the cast may give another value.
/// </para>
/// <para>
/// Anything else has no name and is named by its argument index: calls, operators, element access, literals (also <c>true</c>,
/// <c>false</c>, <c>null</c> and <c>default</c>), <c>this</c> and <c>base</c> alone, casts to other types, generic names, <c>global::</c> and texts with comments.
/// </para>
/// <para>Uses string APIs only (netstandard2.0); a text that already is its name is returned without allocating.</para>
/// </remarks>
internal static class HoleNames
{
    private static readonly string[] IntegralCasts = { "(int)", "(long)", "(uint)", "(ulong)", "(short)", "(ushort)", "(byte)", "(sbyte)", "(nint)", "(nuint)" };

    /// <summary>
    /// Derives the name of a hole from the source text of its expression.
    /// </summary>
    /// <param name="expression">The source text of the expression, or <see langword="null"/>.</param>
    /// <returns>The name, or <see langword="null"/> when the expression is not a name path.</returns>
    public static string? Derive(string? expression)
    {
        return Derive(expression, out _);
    }

    /// <summary>
    /// Derives the name of a hole from the source text of its expression, and the casts to built-in integral types removed to read it.
    /// </summary>
    /// <param name="expression">The source text of the expression, or <see langword="null"/>.</param>
    /// <param name="cast">
    /// The removed casts, outermost first, each written as <c>(keyword)</c> without whitespace and a cast repeated at once written once:
    /// <c>(int)</c> for <c>( int )ratio</c> and <c>(int)(int)ratio</c>, and <c>(long)(int)</c> for <c>(long)(int)ratio</c>;
    /// <see langword="null"/> when there is none or the expression is not a name path.
    /// </param>
    /// <returns>The name, or <see langword="null"/> when the expression is not a name path.</returns>
    public static string? Derive(string? expression, out string? cast)
    {
        cast = null;
        if (expression is null)
        {
            return null;
        }

        if (IsCanonical(expression))
        {
            return expression;
        }

        Reduce(expression, out var start, out var end, out var removedCast);
        var name = DerivePath(expression, start, end);
        cast = name is null ? null : removedCast;
        return name;
    }

    /// <summary>
    /// Determines whether a character can start a C# identifier: a letter (also a letter number, such as a Roman numeral) or <c>_</c>.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it can start an identifier.</returns>
    internal static bool IsIdentifierStart(char character)
    {
        if (character < 128)
        {
            return (character >= 'a' && character <= 'z') || (character >= 'A' && character <= 'Z') || character == '_';
        }

        switch (CharUnicodeInfo.GetUnicodeCategory(character))
        {
            case UnicodeCategory.UppercaseLetter:
            case UnicodeCategory.LowercaseLetter:
            case UnicodeCategory.TitlecaseLetter:
            case UnicodeCategory.ModifierLetter:
            case UnicodeCategory.OtherLetter:
            case UnicodeCategory.LetterNumber:
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Determines whether a character can be part of a C# identifier after its first character: a letter, a letter number, a decimal digit,
    /// a combining mark (such as the vowel signs of Devanagari), a connector such as <c>_</c>, or a formatting character.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it can be part of an identifier.</returns>
    internal static bool IsIdentifierPart(char character)
    {
        if (character < 128)
        {
            return (character >= 'a' && character <= 'z') || (character >= 'A' && character <= 'Z') || (character >= '0' && character <= '9') || character == '_';
        }

        switch (CharUnicodeInfo.GetUnicodeCategory(character))
        {
            case UnicodeCategory.UppercaseLetter:
            case UnicodeCategory.LowercaseLetter:
            case UnicodeCategory.TitlecaseLetter:
            case UnicodeCategory.ModifierLetter:
            case UnicodeCategory.OtherLetter:
            case UnicodeCategory.LetterNumber:
            case UnicodeCategory.DecimalDigitNumber:
            case UnicodeCategory.NonSpacingMark:
            case UnicodeCategory.SpacingCombiningMark:
            case UnicodeCategory.ConnectorPunctuation:
            case UnicodeCategory.Format:
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Reads the name path from <paramref name="start"/> to <paramref name="end"/>, the range left after <see cref="Reduce"/>.
    /// </summary>
    private static string? DerivePath(string expression, int start, int end)
    {
        StringBuilder? builder = null;
        var i = start;
        var segments = 0;
        while (true)
        {
            i = SkipWhitespace(expression, i, end);
            var verbatim = i < end && expression[i] == '@';
            if (verbatim)
            {
                i++;
            }

            var segmentStart = i;
            if (i >= end || !IsIdentifierStart(expression[i]))
            {
                return null;
            }

            while (i < end && IsIdentifierPart(expression[i]))
            {
                i++;
            }

            var segmentLength = i - segmentStart;
            i = SkipWhitespace(expression, i, end);
            while (i < end && expression[i] == '!')
            {
                i = SkipWhitespace(expression, i + 1, end);
            }

            var last = i == end;
            if (!verbatim && segments == 0 && !last && (IsWord(expression, segmentStart, segmentLength, "this") || IsWord(expression, segmentStart, segmentLength, "base")))
            {
                // this.total is named total.
            }
            else
            {
                if (!verbatim && segments == 0 && last && IsKeywordExpression(expression, segmentStart, segmentLength))
                {
                    return null;
                }

                builder ??= new StringBuilder(end - start);
                if (builder.Length > 0)
                {
                    builder.Append('.');
                }

                builder.Append(expression, segmentStart, segmentLength);
            }

            segments++;
            if (last)
            {
                return builder?.ToString();
            }

            if (expression[i] == '?')
            {
                i = SkipWhitespace(expression, i + 1, end);
                if (i >= end || expression[i] != '.')
                {
                    return null;
                }
            }
            else if (expression[i] != '.')
            {
                return null;
            }

            i++;
        }
    }

    /// <summary>
    /// Determines whether the text is a name already: identifiers joined by single dots, not starting with <c>this.</c> or <c>base.</c>
    /// and not one of the keywords that are no names on their own (true, false, null, default, this, base).
    /// </summary>
    private static bool IsCanonical(string text)
    {
        if (text.Length == 0 || !IsIdentifierStart(text[0]))
        {
            return false;
        }

        var segmentStart = 0;
        for (var i = 1; i < text.Length; i++)
        {
            var character = text[i];
            if (character == '.')
            {
                if (segmentStart == 0 && (IsWord(text, 0, i, "this") || IsWord(text, 0, i, "base")))
                {
                    return false;
                }

                if (i + 1 >= text.Length || !IsIdentifierStart(text[i + 1]))
                {
                    return false;
                }

                segmentStart = i + 1;
                i++;
                continue;
            }

            if (!IsIdentifierPart(character))
            {
                return false;
            }
        }

        return segmentStart != 0 || !IsKeywordExpression(text, 0, text.Length);
    }

    /// <summary>
    /// Determines whether a lone identifier is a keyword that is an expression of its own: a literal, <c>default</c>, <c>this</c> or <c>base</c>.
    /// </summary>
    private static bool IsKeywordExpression(string text, int start, int length)
    {
        return IsWord(text, start, length, "true")
            || IsWord(text, start, length, "false")
            || IsWord(text, start, length, "null")
            || IsWord(text, start, length, "default")
            || IsWord(text, start, length, "this")
            || IsWord(text, start, length, "base");
    }

    private static bool IsWord(string text, int start, int length, string word)
    {
        return length == word.Length && string.CompareOrdinal(text, start, word, 0, length) == 0;
    }

    private static int SkipWhitespace(string text, int index, int end)
    {
        while (index < end && char.IsWhiteSpace(text[index]))
        {
            index++;
        }

        return index;
    }

    /// <summary>
    /// Narrows the text to the range left after trimming, removing parentheses around the whole expression and a leading cast to a built-in
    /// integral type, repeated until nothing changes, and collects the removed casts. A name path has no literals, so parentheses are
    /// matched without reading literals.
    /// </summary>
    private static void Reduce(string text, out int start, out int end, out string? cast)
    {
        start = 0;
        end = text.Length;
        cast = null;
        while (true)
        {
            start = SkipWhitespace(text, start, end);
            while (end > start && char.IsWhiteSpace(text[end - 1]))
            {
                end--;
            }

            if (end - start < 2 || text[start] != '(')
            {
                return;
            }

            var depth = 0;
            var close = -1;
            for (var i = start; i < end; i++)
            {
                if (text[i] == '(')
                {
                    depth++;
                }
                else if (text[i] == ')' && --depth == 0)
                {
                    close = i;
                    break;
                }
            }

            if (close < 0)
            {
                return;
            }

            if (close == end - 1)
            {
                start++;
                end--;
                continue;
            }

            var keywordStart = SkipWhitespace(text, start + 1, close);
            var keywordEnd = keywordStart;
            while (keywordEnd < close && char.IsLetter(text[keywordEnd]))
            {
                keywordEnd++;
            }

            var keywordCast = SkipWhitespace(text, keywordEnd, close) == close ? GetIntegralCast(text, keywordStart, keywordEnd - keywordStart) : null;
            if (keywordCast is null)
            {
                return;
            }

            // A cast repeated at once changes nothing, so (int)(int)x has the cast of (int)x.
            cast = cast is null ? keywordCast : cast.EndsWith(keywordCast, System.StringComparison.Ordinal) ? cast : cast + keywordCast;
            start = close + 1;
        }
    }

    /// <summary>
    /// Gets the cast to a built-in integral type written as <c>(keyword)</c>, such as <c>(int)</c>, when the word is such a keyword.
    /// </summary>
    private static string? GetIntegralCast(string text, int start, int length)
    {
        foreach (var cast in IntegralCasts)
        {
            if (length == cast.Length - 2 && string.CompareOrdinal(text, start, cast, 1, length) == 0)
            {
                return cast;
            }
        }

        return null;
    }
}
