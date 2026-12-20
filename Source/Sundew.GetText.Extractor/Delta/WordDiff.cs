// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WordDiff.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Delta;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>
/// A word diff in the style of <c>git diff --word-diff=plain</c>: <c>Could not [-connect to-]{+reach+} the server.</c>. Words, whole
/// placeholders (<c>{name}</c>), line breaks, tabs and single other characters are compared; spaces only separate them. Line breaks,
/// tabs and carriage returns are written as <c>\n</c>, <c>\t</c> and <c>\r</c>, so a diff fits on one <c>#.</c> line.
/// </summary>
internal static class WordDiff
{
    /// <summary>
    /// Computes the diff of two texts.
    /// </summary>
    /// <param name="before">The old text.</param>
    /// <param name="after">The new text.</param>
    /// <returns>The diff.</returns>
    public static string Compute(string before, string after)
    {
        var a = Tokenize(before, out _);
        var b = Tokenize(after, out var leading);
        var lengths = new int[a.Count + 1, b.Count + 1];
        for (var i = a.Count - 1; i >= 0; i--)
        {
            for (var j = b.Count - 1; j >= 0; j--)
            {
                lengths[i, j] = string.Equals(a[i].Text, b[j].Text, StringComparison.Ordinal) ? lengths[i + 1, j + 1] + 1 : Math.Max(lengths[i + 1, j], lengths[i, j + 1]);
            }
        }

        var builder = new StringBuilder(leading);
        var hunk = new Hunk();
        var x = 0;
        var y = 0;
        while (x < a.Count || y < b.Count)
        {
            if (x < a.Count && y < b.Count && string.Equals(a[x].Text, b[y].Text, StringComparison.Ordinal))
            {
                hunk.Flush(builder);
                builder.Append(b[y].Text).Append(b[y].Space.Length > 0 ? b[y].Space : a[x].Space);
                x++;
                y++;
            }
            else if (y < b.Count && (x == a.Count || lengths[x, y + 1] >= lengths[x + 1, y]))
            {
                hunk.Added.Add(b[y++]);
            }
            else
            {
                hunk.Removed.Add(a[x++]);
            }
        }

        hunk.Flush(builder);
        return Escape(builder.ToString());
    }

    /// <summary>
    /// Counts the words of a text for quoting: runs of letters, digits and marks; placeholders (<c>{name}</c>) are not words.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The number of words.</returns>
    public static int CountWords(string text)
    {
        var count = 0;
        foreach (var token in Tokenize(text, out _))
        {
            if (token.Text[0] != '{' && IsWordCharacter(token.Text, 0))
            {
                count++;
            }
        }

        return count;
    }

    private static string Escape(string text)
    {
        return text.Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal).Replace("\t", "\\t", StringComparison.Ordinal);
    }

    private static List<Token> Tokenize(string text, out string leading)
    {
        var tokens = new List<Token>();
        var index = SkipSpaces(text, 0);
        leading = text.Substring(0, index);
        while (index < text.Length)
        {
            var start = index;
            var character = text[index];
            var end = character == '{' && index + 1 < text.Length && text[index + 1] != '{' ? text.IndexOfAny(new[] { '{', '}' }, index + 1) : -1;
            if (end > 0 && text[end] == '}')
            {
                index = end + 1;
            }
            else if ((character == '{' || character == '}') && index + 1 < text.Length && text[index + 1] == character)
            {
                index += 2;
            }
            else if (IsWordCharacter(text, index))
            {
                while (index < text.Length && IsWordCharacter(text, index))
                {
                    index += char.IsSurrogatePair(text, index) ? 2 : 1;
                }
            }
            else
            {
                index += char.IsSurrogatePair(text, index) ? 2 : 1;
            }

            var spaceEnd = SkipSpaces(text, index);
            tokens.Add(new Token(text.Substring(start, index - start), text.Substring(index, spaceEnd - index)));
            index = spaceEnd;
        }

        return tokens;
    }

    private static int SkipSpaces(string text, int index)
    {
        while (index < text.Length && text[index] != '\n' && text[index] != '\r' && text[index] != '\t' && char.IsWhiteSpace(text[index]))
        {
            index++;
        }

        return index;
    }

    private static bool IsWordCharacter(string text, int index)
    {
        var category = CharUnicodeInfo.GetUnicodeCategory(text, index);
        return category is UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter
            or UnicodeCategory.ModifierLetter or UnicodeCategory.OtherLetter or UnicodeCategory.DecimalDigitNumber
            or UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.ConnectorPunctuation;
    }

    private sealed record Token(string Text, string Space);

    private sealed class Hunk
    {
        public List<Token> Removed { get; } = new List<Token>();

        public List<Token> Added { get; } = new List<Token>();

        public void Flush(StringBuilder builder)
        {
            if (this.Removed.Count == 0 && this.Added.Count == 0)
            {
                return;
            }

            if (this.Removed.Count > 0)
            {
                builder.Append("[-").Append(Join(this.Removed)).Append("-]");
            }

            if (this.Added.Count > 0)
            {
                builder.Append("{+").Append(Join(this.Added)).Append("+}");
            }

            builder.Append(this.Added.Count > 0 ? this.Added[this.Added.Count - 1].Space : this.Removed[this.Removed.Count - 1].Space);
            this.Removed.Clear();
            this.Added.Clear();
        }

        private static string Join(List<Token> tokens)
        {
            var builder = new StringBuilder();
            for (var index = 0; index < tokens.Count; index++)
            {
                builder.Append(tokens[index].Text);
                if (index < tokens.Count - 1)
                {
                    builder.Append(tokens[index].Space);
                }
            }

            return builder.ToString();
        }
    }
}
