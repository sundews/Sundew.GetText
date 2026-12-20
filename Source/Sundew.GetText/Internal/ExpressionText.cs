// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExpressionText.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

/// <summary>
/// Compares the source texts of two expressions as the compiler passes them through [CallerArgumentExpression]. <see cref="Matches(string?, string?)"/> is
/// the rule that decides which holes of a plural hold its count (decision 3); <see cref="IsSameValue"/> decides which holes of a plural's
/// singular text that are not name paths share a hole of its plural text (<see cref="MsgIdShape"/>, which joins name paths by their names).
/// Shared with the analyzer (SGT0004, SGT0005, SGT0008 and SGT0009), so build time and run time agree.
/// </summary>
/// <remarks>Uses string APIs only (netstandard2.0); only deriving a name that is not its text, in <see cref="Matches(string?, string?)"/>, allocates.</remarks>
internal static class ExpressionText
{
    /// <summary>
    /// Determines whether two expressions are written alike for the count of a plural: both are name paths with the same name
    /// (<see cref="HoleNames.Derive(string?)"/>, so <c>this.</c> and <c>base.</c>, <c>!</c>, <c>?.</c> against <c>.</c> and a cast to a
    /// built-in integral type do not matter), or the texts are equal after trimming, removing parentheses around the whole expression and a
    /// leading cast to a built-in integral type of a name or member access, removing the <c>@</c> of verbatim identifiers, and ignoring
    /// whitespace that does not separate two words or two operator characters.
    /// </summary>
    /// <remarks>
    /// The text comparison is case-sensitive and keeps comments as written. Inside string and character literals (regular, verbatim and raw)
    /// every character counts. Whitespace between two word characters (letters, digits, <c>_</c> and <c>@</c>) or two operator characters
    /// must be present in both texts, so <c>a b</c> does not match <c>ab</c>, and <c>- -a</c> does not match <c>--a</c>. The texts cannot
    /// tell whether <c>this.n</c> and <c>n</c> are the same value (a local or parameter may shadow the field); the analyzer checks the
    /// symbols (SGT0004).
    /// </remarks>
    /// <param name="left">One expression text, such as a hole's.</param>
    /// <param name="right">The other, such as the count's.</param>
    /// <returns><see langword="true"/> when both are written alike; <see langword="false"/> when either is <see langword="null"/>.</returns>
    public static bool Matches(string? left, string? right)
    {
        if (Compare(left, right, true))
        {
            return true;
        }

        var name = HoleNames.Derive(left);
        return name != null && string.Equals(name, HoleNames.Derive(right), System.StringComparison.Ordinal);
    }

    /// <summary>
    /// Determines whether two expressions are written alike for the count of a plural, as <see cref="Matches(string?, string?)"/> does, with
    /// their names derived already, so that a caller comparing one text with many derives each name once.
    /// </summary>
    /// <param name="left">One expression text, such as a hole's.</param>
    /// <param name="leftName">The name of <paramref name="left"/> by <see cref="HoleNames.Derive(string?)"/>.</param>
    /// <param name="right">The other, such as the count's.</param>
    /// <param name="rightName">The name of <paramref name="right"/> by <see cref="HoleNames.Derive(string?)"/>.</param>
    /// <returns><see langword="true"/> when both are written alike; <see langword="false"/> when either is <see langword="null"/>.</returns>
    public static bool Matches(string? left, string? leftName, string? right, string? rightName)
    {
        return (leftName != null && string.Equals(leftName, rightName, System.StringComparison.Ordinal)) || Compare(left, right, true);
    }

    /// <summary>
    /// Determines whether two expressions are written alike and so have the same value: equal texts after trimming, removing parentheses
    /// around the whole expression and the <c>@</c> of verbatim identifiers, and ignoring whitespace that does not separate two words or
    /// two operator characters. A cast counts: <c>(int)ratio</c> and <c>ratio</c> may differ, so they are not the same value.
    /// </summary>
    /// <param name="left">One expression text, such as a hole's.</param>
    /// <param name="right">The other, such as an earlier hole's.</param>
    /// <returns><see langword="true"/> when both are written alike; <see langword="false"/> when either is <see langword="null"/>.</returns>
    public static bool IsSameValue(string? left, string? right)
    {
        return Compare(left, right, false);
    }

    private static bool Compare(string? left, string? right, bool skipIntegralCast)
    {
        if (left is null || right is null || IsBlank(left) || IsBlank(right))
        {
            return false;
        }

        if (string.Equals(left, right, System.StringComparison.Ordinal))
        {
            return true;
        }

        if (IsPlain(left) && IsPlain(right))
        {
            return false;
        }

        Reduce(left, skipIntegralCast, out var leftStart, out var leftEnd);
        Reduce(right, skipIntegralCast, out var rightStart, out var rightEnd);
        if (leftStart == leftEnd || rightStart == rightEnd)
        {
            return false;
        }

        return AreEqual(left, leftStart, leftEnd, right, rightStart, rightEnd);
    }

    private static bool IsBlank(string text)
    {
        foreach (var character in text)
        {
            if (!char.IsWhiteSpace(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Determines whether the text has nothing that the reduction or the comparison would remove: no whitespace and no parenthesis.
    /// </summary>
    private static bool IsPlain(string text)
    {
        foreach (var character in text)
        {
            if (character == '(' || character == '@' || char.IsWhiteSpace(character))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsWordCharacter(char character)
    {
        return HoleNames.IsIdentifierPart(character) || character == '@';
    }

    /// <summary>
    /// Determines whether a character can be part of an operator token that whitespace would split, such as <c>--</c>, <c>&lt;=</c> or <c>?.</c>.
    /// </summary>
    private static bool IsOperatorCharacter(char character)
    {
        switch (character)
        {
            case '+':
            case '-':
            case '*':
            case '/':
            case '%':
            case '&':
            case '|':
            case '^':
            case '!':
            case '~':
            case '<':
            case '>':
            case '=':
            case '?':
            case ':':
            case '.':
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Determines whether whitespace between two characters separates tokens that would otherwise merge, so it must be in both texts.
    /// </summary>
    private static bool IsSignificantSpace(char previous, char next)
    {
        return (IsWordCharacter(previous) && IsWordCharacter(next)) || (IsOperatorCharacter(previous) && IsOperatorCharacter(next));
    }

    /// <summary>
    /// Skips the <c>@</c> of a verbatim identifier, such as <c>@total</c>, which names the same thing as <c>total</c>; the <c>@</c> of a
    /// verbatim string stays.
    /// </summary>
    private static int SkipVerbatimIdentifierPrefix(string text, int index, int end)
    {
        if (index + 1 < end && text[index] == '@' && HoleNames.IsIdentifierStart(text[index + 1]))
        {
            return index + 1;
        }

        return index;
    }

    /// <summary>
    /// Narrows the text to the range left after trimming, removing parentheses around the whole expression and, with
    /// <paramref name="skipIntegralCast"/>, removing a leading integral cast of a name chain, repeated until nothing changes.
    /// </summary>
    private static void Reduce(string text, bool skipIntegralCast, out int start, out int end)
    {
        start = 0;
        end = text.Length;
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

            var close = FindClosingParenthesis(text, start, end);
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

            if (skipIntegralCast && TrySkipIntegralCast(text, start, close, end, out var rest))
            {
                start = rest;
                continue;
            }

            return;
        }
    }

    /// <summary>
    /// Finds the parenthesis that closes the one at <paramref name="start"/>, skipping parentheses inside string and character literals.
    /// </summary>
    private static int FindClosingParenthesis(string text, int start, int end)
    {
        var depth = 0;
        var literal = default(LiteralState);
        for (var i = start; i < end; i++)
        {
            var character = text[i];
            if (!literal.IsInLiteral)
            {
                if (character == '(')
                {
                    depth++;
                }
                else if (character == ')')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return i;
                    }
                }
            }

            literal.Next(character);
        }

        return -1;
    }

    /// <summary>
    /// Determines whether <c>(keyword)</c> from <paramref name="start"/> to <paramref name="close"/> casts the rest of the text to a built-in
    /// integral type, and the rest is a name chain.
    /// </summary>
    private static bool TrySkipIntegralCast(string text, int start, int close, int end, out int rest)
    {
        rest = start;
        var keywordStart = SkipWhitespace(text, start + 1, close);
        var keywordEnd = keywordStart;
        while (keywordEnd < close && char.IsLetter(text[keywordEnd]))
        {
            keywordEnd++;
        }

        if (SkipWhitespace(text, keywordEnd, close) != close || !IsIntegralKeyword(text, keywordStart, keywordEnd - keywordStart))
        {
            return false;
        }

        var restStart = SkipWhitespace(text, close + 1, end);
        if (restStart >= end)
        {
            return false;
        }

        var first = text[restStart];
        if (!(HoleNames.IsIdentifierStart(first) || first == '@'))
        {
            return false;
        }

        for (var i = restStart + 1; i < end; i++)
        {
            var character = text[i];
            if (!(IsWordCharacter(character) || character == '.' || char.IsWhiteSpace(character)))
            {
                return false;
            }
        }

        rest = restStart;
        return true;
    }

    private static bool IsIntegralKeyword(string text, int index, int length)
    {
        return IsKeyword(text, index, length, "sbyte")
            || IsKeyword(text, index, length, "byte")
            || IsKeyword(text, index, length, "short")
            || IsKeyword(text, index, length, "ushort")
            || IsKeyword(text, index, length, "int")
            || IsKeyword(text, index, length, "uint")
            || IsKeyword(text, index, length, "long")
            || IsKeyword(text, index, length, "ulong")
            || IsKeyword(text, index, length, "nint")
            || IsKeyword(text, index, length, "nuint");
    }

    private static bool IsKeyword(string text, int index, int length, string keyword)
    {
        return length == keyword.Length && string.CompareOrdinal(text, index, keyword, 0, length) == 0;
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
    /// Compares two ranges character by character, skipping whitespace outside literals unless it separates two word characters or two
    /// operator characters, in which case both texts must have whitespace there, and skipping the <c>@</c> of verbatim identifiers.
    /// </summary>
    private static bool AreEqual(string left, int leftStart, int leftEnd, string right, int rightStart, int rightEnd)
    {
        var i = leftStart;
        var j = rightStart;
        var previous = '\0';
        var literal = default(LiteralState);
        while (true)
        {
            var leftSpace = false;
            var rightSpace = false;
            if (!literal.IsInLiteral)
            {
                var skipped = SkipWhitespace(left, i, leftEnd);
                leftSpace = skipped != i;
                i = SkipVerbatimIdentifierPrefix(left, skipped, leftEnd);
                skipped = SkipWhitespace(right, j, rightEnd);
                rightSpace = skipped != j;
                j = SkipVerbatimIdentifierPrefix(right, skipped, rightEnd);
            }

            if (i == leftEnd || j == rightEnd)
            {
                return i == leftEnd && j == rightEnd;
            }

            var character = left[i];
            if (character != right[j])
            {
                return false;
            }

            if (leftSpace != rightSpace && IsSignificantSpace(previous, character))
            {
                return false;
            }

            literal.Next(character);
            previous = character;
            i++;
            j++;
        }
    }

    /// <summary>
    /// Tracks whether a scan is inside a string or character literal: <c>"..."</c> and <c>'...'</c> with backslash escapes,
    /// <c>@"..."</c> (also <c>$@"..."</c> and <c>@$"..."</c>) with doubled quotes, and raw strings delimited by three or more quotes.
    /// Interpolated strings are scanned as literals, holes included.
    /// </summary>
    private struct LiteralState
    {
        private char quote;
        private bool verbatim;
        private bool escaped;
        private bool verbatimJustClosed;
        private int openingQuotes;
        private int rawQuotes;
        private int closingQuotes;
        private char previous;
        private char beforePrevious;

        /// <summary>
        /// Gets a value indicating whether the next character is inside a literal. After <c>""</c> it is not: that is an empty string,
        /// unless a third quote follows and opens a raw string.
        /// </summary>
        public readonly bool IsInLiteral => this.quote != '\0' && this.openingQuotes != 2;

        public void Next(char character)
        {
            if (this.openingQuotes > 0 && this.Open(character))
            {
                this.Remember(character);
                return;
            }

            var reopenVerbatim = this.verbatimJustClosed;
            this.verbatimJustClosed = false;
            if (this.quote == '\0')
            {
                if (character == '"' && reopenVerbatim)
                {
                    // "" inside @"...": the quote closed a moment ago was the first half of an escaped quote.
                    this.quote = '"';
                    this.verbatim = true;
                }
                else if (character == '"' && (this.previous == '@' || (this.previous == '$' && this.beforePrevious == '@')))
                {
                    this.quote = '"';
                    this.verbatim = true;
                    this.escaped = false;
                }
                else if (character == '"')
                {
                    // A regular or a raw string: the number of quotes in a row decides.
                    this.quote = '"';
                    this.openingQuotes = 1;
                    this.escaped = false;
                }
                else if (character == '\'')
                {
                    this.quote = character;
                    this.escaped = false;
                }
            }
            else if (this.rawQuotes > 0)
            {
                this.closingQuotes = character == '"' ? this.closingQuotes + 1 : 0;
                if (this.closingQuotes == this.rawQuotes)
                {
                    this.quote = '\0';
                    this.rawQuotes = 0;
                    this.closingQuotes = 0;
                }
            }
            else if (this.escaped)
            {
                this.escaped = false;
            }
            else if (character == '\\' && !this.verbatim)
            {
                this.escaped = true;
            }
            else if (character == this.quote)
            {
                this.verbatimJustClosed = this.verbatim;
                this.quote = '\0';
                this.verbatim = false;
            }

            this.Remember(character);
        }

        /// <summary>
        /// Handles a character after the opening quotes of a string that is not verbatim.
        /// </summary>
        /// <returns><see langword="true"/> when the character is consumed; <see langword="false"/> when it is to be scanned as usual.</returns>
        private bool Open(char character)
        {
            if (character == '"')
            {
                this.openingQuotes++;
                return true;
            }

            var quotes = this.openingQuotes;
            this.openingQuotes = 0;
            if (quotes == 2)
            {
                // "" was an empty string, so the character is outside any literal.
                this.quote = '\0';
            }
            else if (quotes >= 3)
            {
                this.rawQuotes = quotes;
                this.closingQuotes = 0;
                return true;
            }

            return false;
        }

        private void Remember(char character)
        {
            this.beforePrevious = this.previous;
            this.previous = character;
        }
    }
}
