// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LineBreaker.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Po;

using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// Breaks the escaped text of a PO string into lines as GNU gettext's writer does: the line break opportunities of Unicode Standard Annex
/// #14 (as libunistring's <c>u8_possible_linebreaks</c> finds them), minus the places the writer forbids, laid out greedily by display
/// width (libunistring's <c>u8_width_linebreaks</c>).
/// </summary>
internal static class LineBreaker
{
    /// <summary>
    /// Finds where the lines of an escaped portion start.
    /// </summary>
    /// <param name="text">The escaped portion.</param>
    /// <param name="prohibited">For each character of <paramref name="text"/>, whether a break before it is forbidden (escapes).</param>
    /// <param name="width">The width of a line in columns.</param>
    /// <param name="startColumn">The columns the first line has used already.</param>
    /// <returns>The character indexes where a new line starts, in order.</returns>
    public static List<int> Layout(string text, bool[] prohibited, int width, int startColumn)
    {
        var points = ReadCodePoints(text);
        var possible = FindOpportunities(points);
        var breaks = new List<int>();
        var lastBreak = -1;
        var lastColumn = startColumn;
        var pieceWidth = 0;
        for (var index = 0; index < points.Count; index++)
        {
            var point = points[index];
            var isMandatory = LineBreakClasses.Get(point.Value) == LineBreakClass.BK;
            if ((possible[index] && !prohibited[point.Index]) || isMandatory)
            {
                if (lastBreak >= 0 && lastColumn + pieceWidth > width)
                {
                    breaks.Add(points[lastBreak].Index);
                    lastColumn = 0;
                }
            }

            if (isMandatory)
            {
                // libunistring's u8_width_linebreaks starts a new piece at column 0 after a line break character, and gettext's writer
                // does not break there: a string with NEL, LS or PS is measured from that character on.
                lastBreak = -1;
                lastColumn = 0;
                pieceWidth = 0;
                continue;
            }

            if (possible[index] && !prohibited[point.Index])
            {
                lastBreak = index;
                lastColumn += pieceWidth;
                pieceWidth = 0;
            }

            var characterWidth = LineBreakClasses.GetWidth(point.Value);
            if (characterWidth > 0)
            {
                pieceWidth += characterWidth;
            }
        }

        if (lastBreak >= 0 && lastColumn + pieceWidth > width)
        {
            breaks.Add(points[lastBreak].Index);
        }

        return breaks;
    }

    /// <summary>
    /// Determines whether a text has a line break opportunity that the writer does not forbid.
    /// </summary>
    /// <param name="text">The escaped portion.</param>
    /// <param name="prohibited">For each character, whether a break before it is forbidden.</param>
    /// <returns><see langword="true"/> when the text may be broken.</returns>
    public static bool HasOpportunity(string text, bool[] prohibited)
    {
        var points = ReadCodePoints(text);
        var possible = FindOpportunities(points);
        for (var index = 0; index < points.Count; index++)
        {
            if (possible[index] && !prohibited[points[index].Index])
            {
                return true;
            }
        }

        return false;
    }

    private static List<CodePoint> ReadCodePoints(string text)
    {
        var points = new List<CodePoint>(text.Length);
        for (var index = 0; index < text.Length; index++)
        {
            var value = (int)text[index];
            if (char.IsHighSurrogate(text[index]) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1]))
            {
                points.Add(new CodePoint(char.ConvertToUtf32(text[index], text[index + 1]), index));
                index++;
                continue;
            }

            points.Add(new CodePoint(value, index));
        }

        return points;
    }

    private static bool[] FindOpportunities(List<CodePoint> points)
    {
        var possible = new bool[points.Count];
        var classes = new LineBreakClass[points.Count];
        for (var index = 0; index < points.Count; index++)
        {
            classes[index] = LineBreakClasses.Get(points[index].Value);
        }

        var context = default(BreakContext);
        LineBreakClass? previous = null;
        var spaces = false;
        var regionalIndicators = 0;
        for (var index = 0; index < points.Count; index++)
        {
            var current = classes[index];
            if (current == LineBreakClass.BK)
            {
                // LB6: no break before a line break character; after it a new line starts, which is not broken at its beginning.
                context = default;
                spaces = false;
                previous = null;
                regionalIndicators = 0;
                continue;
            }

            if (current == LineBreakClass.SP)
            {
                // LB7: no break before a space.
                spaces = true;
                previous = current;
                context = context with { InNumber = false, ClosedNumber = false };
                continue;
            }

            if (current == LineBreakClass.ZW)
            {
                // LB7: no break before a zero width space, also after another one.
                context = new BreakContext(current, null, false, false, false, false, false, false, false, false);
                spaces = false;
                previous = current;
                continue;
            }

            if (current == LineBreakClass.CM || current == LineBreakClass.ZWJ)
            {
                if (context.Before != null && context.Before != LineBreakClass.ZW && previous != LineBreakClass.SP)
                {
                    // LB9: a combining mark takes the class of the character before it.
                    previous = current;
                    continue;
                }

                // LB10: otherwise it is alphabetic.
                current = LineBreakClass.AL;
            }

            var next = index + 1 < classes.Length ? classes[index + 1] : (LineBreakClass?)null;
            var nextNext = index + 2 < classes.Length ? classes[index + 2] : (LineBreakClass?)null;
            var isEastAsian = LineBreakClasses.IsEastAsian(points[index].Value);
            bool? nextIsEastAsian = index + 1 < points.Count ? LineBreakClasses.IsEastAsian(points[index + 1].Value) : null;
            var isInitialQuote = current == LineBreakClass.QU && CharUnicodeInfo.GetUnicodeCategory(points[index].Value) == UnicodeCategory.InitialQuotePunctuation;

            // LB15b: no break before a final quote (Pf) that ends a quotation: before a space, a closing or other quote, or the end.
            var closesQuotation = current == LineBreakClass.QU
                && CharUnicodeInfo.GetUnicodeCategory(points[index].Value) == UnicodeCategory.FinalQuotePunctuation
                && next is null or LineBreakClass.SP or LineBreakClass.GL or LineBreakClass.WJ or LineBreakClass.CL or LineBreakClass.QU or LineBreakClass.CP
                    or LineBreakClass.EX or LineBreakClass.IS or LineBreakClass.SY or LineBreakClass.BK or LineBreakClass.ZW;
            var after = new After(current, isEastAsian, isInitialQuote, nextIsEastAsian, next, nextNext);
            possible[index] = context.Before != null && (!closesQuotation || context.Before == LineBreakClass.ZW) && IsAllowed(context, after, spaces, previous, regionalIndicators);
            regionalIndicators = current == LineBreakClass.RI && !spaces ? regionalIndicators + 1 : (current == LineBreakClass.RI ? 1 : 0);
            context = Advance(context, current, points[index].Value, isEastAsian, spaces);
            previous = current;
            spaces = false;
        }

        return possible;
    }

    private static BreakContext Advance(BreakContext context, LineBreakClass current, int codePoint, bool isEastAsian, bool spaces)
    {
        // LB25 (Unicode 15.1, as libunistring and so msgcat apply it): a number is NU (SY|IS)*, optionally closed by one CL or CP.
        var inNumber = current == LineBreakClass.NU || (!spaces && context.InNumber && current is LineBreakClass.SY or LineBreakClass.IS);
        var closedNumber = !spaces && context.InNumber && current is LineBreakClass.CL or LineBreakClass.CP;

        // LB20a (Unicode 15.1): a hyphen at the start of a word (after the start, spaces, ZW, CB or GL) is not broken after: " -Why".
        var wordInitialHyphen = (current == LineBreakClass.HY || IsUnambiguousHyphen(codePoint)) && (spaces || context.Before is null or LineBreakClass.ZW or LineBreakClass.CB or LineBreakClass.GL);

        // LB15a (Unicode 15.1): an initial quote (Pi) that opens a quotation (after the start, spaces, OP, QU, GL or ZW) is not broken
        // after, nor after the spaces that follow it: "« zzz" stays together.
        var opensQuotation = current == LineBreakClass.QU
            && CharUnicodeInfo.GetUnicodeCategory(codePoint) == UnicodeCategory.InitialQuotePunctuation
            && (spaces || context.Before is null or LineBreakClass.OP or LineBreakClass.QU or LineBreakClass.GL or LineBreakClass.ZW);
        var isFinalQuote = current == LineBreakClass.QU && CharUnicodeInfo.GetUnicodeCategory(codePoint) == UnicodeCategory.FinalQuotePunctuation;
        var quoteAfterEastAsian = current == LineBreakClass.QU && !spaces && context.Before != null && context.BeforeIsEastAsian;
        var hyphen = current == LineBreakClass.HY || IsUnambiguousHyphen(codePoint);
        return new BreakContext(current, spaces ? null : context.Before, inNumber, closedNumber, isEastAsian, wordInitialHyphen, opensQuotation, isFinalQuote, quoteAfterEastAsian, hyphen);
    }

    private static bool IsUnambiguousHyphen(int codePoint)
    {
        // HH of Unicode 16: the hyphen, the figure dash and the en dash (otherwise BA).
        return codePoint is 0x2010 or 0x2012 or 0x2013;
    }

    private static bool IsAllowed(BreakContext context, After next, bool spaces, LineBreakClass? previous, int regionalIndicators)
    {
        var before = context.Before!.Value;
        var after = next.Class;
        if (after == LineBreakClass.WJ)
        {
            return false;
        }

        if (before == LineBreakClass.ZW)
        {
            return true;
        }

        if (context.OpensQuotation)
        {
            return false;
        }

        if (!spaces && (previous == LineBreakClass.ZWJ || before == LineBreakClass.WJ || before == LineBreakClass.GL))
        {
            return false;
        }

        if (after == LineBreakClass.GL && !spaces && before != LineBreakClass.BA && before != LineBreakClass.HY)
        {
            return false;
        }

        switch (after)
        {
            case LineBreakClass.CL:
            case LineBreakClass.CP:
            case LineBreakClass.EX:
            case LineBreakClass.SY:
                return false;
            case LineBreakClass.IS:
                // LB15c (Unicode 15.1): SP ÷ IS NU, a number such as " .5" may start a line; else LB15d: × IS.
                if (!spaces || next.Next != LineBreakClass.NU)
                {
                    return false;
                }

                break;
        }

        // LB14, LB16, LB17 (the LB15 of Unicode 15.0, QU SP* × OP, is gone since 15.1: msgcat breaks "' (" after the space).
        if (before == LineBreakClass.OP
            || ((before == LineBreakClass.CL || before == LineBreakClass.CP) && after == LineBreakClass.NS)
            || (before == LineBreakClass.B2 && after == LineBreakClass.B2))
        {
            return false;
        }

        if (spaces)
        {
            return true;
        }

        return IsAllowedWithoutSpaces(context, next, regionalIndicators);
    }

    private static bool IsAllowedWithoutSpaces(BreakContext context, After next, int regionalIndicators)
    {
        var before = context.Before!.Value;
        var after = next.Class;

        // LB19 and LB19a (Unicode 16): no break around a quote, except before an initial quote and after a final quote that stand
        // between East Asian characters: "漢“字”漢" breaks before “ and after ”.
        if (after == LineBreakClass.QU && (!next.IsInitialQuote || !context.BeforeIsEastAsian || next.NextIsEastAsian != true))
        {
            return false;
        }

        if (before == LineBreakClass.QU && (!context.BeforeIsFinalQuote || !next.IsEastAsian || !context.QuoteAfterEastAsian))
        {
            return false;
        }

        if (before == LineBreakClass.CB || after == LineBreakClass.CB)
        {
            return true;
        }

        if (context.WordInitialHyphen && after is LineBreakClass.AL or LineBreakClass.HL)
        {
            return false;
        }

        if (after == LineBreakClass.BA || after == LineBreakClass.HY || after == LineBreakClass.NS || before == LineBreakClass.BB)
        {
            return false;
        }

        // LB21a (Unicode 16): HL (HY | HH) × [^HL].
        if (context.BeforeBefore == LineBreakClass.HL && context.BeforeIsHyphen && after != LineBreakClass.HL)
        {
            return false;
        }

        if ((before == LineBreakClass.SY && after == LineBreakClass.HL) || after == LineBreakClass.IN)
        {
            return false;
        }

        var beforeIsLetter = before == LineBreakClass.AL || before == LineBreakClass.HL;
        var afterIsLetter = after == LineBreakClass.AL || after == LineBreakClass.HL;
        if ((beforeIsLetter && after == LineBreakClass.NU) || (before == LineBreakClass.NU && afterIsLetter))
        {
            return false;
        }

        var beforeIsIdeographic = before == LineBreakClass.ID || before == LineBreakClass.EB || before == LineBreakClass.EM;
        var afterIsIdeographic = after == LineBreakClass.ID || after == LineBreakClass.EB || after == LineBreakClass.EM;
        if ((before == LineBreakClass.PR && afterIsIdeographic) || (beforeIsIdeographic && after == LineBreakClass.PO))
        {
            return false;
        }

        var beforeIsAffix = before == LineBreakClass.PR || before == LineBreakClass.PO;
        var afterIsAffix = after == LineBreakClass.PR || after == LineBreakClass.PO;
        if ((beforeIsAffix && afterIsLetter) || (beforeIsLetter && afterIsAffix))
        {
            return false;
        }

        if (IsNumericPair(context, after, next.Next, next.NextNext))
        {
            return false;
        }

        var afterIsHangul = after is LineBreakClass.JL or LineBreakClass.JV or LineBreakClass.JT or LineBreakClass.H2 or LineBreakClass.H3;
        var beforeIsHangul = before is LineBreakClass.JL or LineBreakClass.JV or LineBreakClass.JT or LineBreakClass.H2 or LineBreakClass.H3;
        if ((before == LineBreakClass.JL && after is LineBreakClass.JL or LineBreakClass.JV or LineBreakClass.H2 or LineBreakClass.H3)
            || (before is LineBreakClass.JV or LineBreakClass.H2 && after is LineBreakClass.JV or LineBreakClass.JT)
            || (before is LineBreakClass.JT or LineBreakClass.H3 && after == LineBreakClass.JT)
            || (beforeIsHangul && after == LineBreakClass.PO)
            || (before == LineBreakClass.PR && afterIsHangul))
        {
            return false;
        }

        if ((beforeIsLetter && afterIsLetter) || (before == LineBreakClass.IS && afterIsLetter))
        {
            return false;
        }

        // LB30 leaves out East Asian wide brackets: msgcat breaks "nbsp「引用」" before the bracket.
        if (((beforeIsLetter || before == LineBreakClass.NU) && after == LineBreakClass.OP && !next.IsEastAsian) || (before == LineBreakClass.CP && !context.BeforeIsEastAsian && (afterIsLetter || after == LineBreakClass.NU)))
        {
            return false;
        }

        if (before == LineBreakClass.RI && after == LineBreakClass.RI && regionalIndicators % 2 == 1)
        {
            return false;
        }

        return !(before == LineBreakClass.EB && after == LineBreakClass.EM);
    }

    private static bool IsNumericPair(BreakContext context, LineBreakClass after, LineBreakClass? next, LineBreakClass? nextNext)
    {
        // LB25 of Unicode 15.1: NU (SY|IS)* (CL|CP)? × (PO|PR); (PO|PR) × OP NU and OP IS NU; (PO|PR|HY|IS) × NU; NU (SY|IS)* × NU.
        // Without the number, ")$" and "%(" may break: msgcat breaks "(group)$5" after ")".
        var before = context.Before!.Value;
        switch (after)
        {
            case LineBreakClass.PO:
            case LineBreakClass.PR:
                return context.InNumber || context.ClosedNumber;
            case LineBreakClass.OP:
                return before is LineBreakClass.PO or LineBreakClass.PR && (next == LineBreakClass.NU || (next == LineBreakClass.IS && nextNext == LineBreakClass.NU));
            case LineBreakClass.NU:
                return before is LineBreakClass.PO or LineBreakClass.PR or LineBreakClass.HY or LineBreakClass.IS or LineBreakClass.NU || (before == LineBreakClass.SY && context.InNumber);
            default:
                return false;
        }
    }

    /// <summary>
    /// What the rules look back at: the class before a position, the one before it, and whether they end a number.
    /// </summary>
    /// <param name="Before">The class before the position, or <see langword="null"/> at the start.</param>
    /// <param name="BeforeBefore">The class before that, or <see langword="null"/> when spaces or the start intervene.</param>
    /// <param name="InNumber">Whether the text before the position ends with NU (SY|IS)*.</param>
    /// <param name="ClosedNumber">Whether the text before the position ends with NU (SY|IS)* (CL|CP).</param>
    /// <param name="BeforeIsEastAsian">Whether the character before the position is East Asian (fullwidth, wide or halfwidth).</param>
    /// <param name="WordInitialHyphen">Whether the character before the position is a hyphen that starts a word.</param>
    /// <param name="OpensQuotation">Whether the text before the position ends with an initial quote that opens a quotation, and spaces.</param>
    /// <param name="BeforeIsFinalQuote">Whether the character before the position is a final quote (Pf).</param>
    /// <param name="QuoteAfterEastAsian">Whether the character before the position is a quote that follows an East Asian character.</param>
    /// <param name="BeforeIsHyphen">Whether the character before the position is HY or HH.</param>
    private readonly record struct BreakContext(LineBreakClass? Before, LineBreakClass? BeforeBefore, bool InNumber, bool ClosedNumber, bool BeforeIsEastAsian, bool WordInitialHyphen, bool OpensQuotation, bool BeforeIsFinalQuote, bool QuoteAfterEastAsian, bool BeforeIsHyphen);

    /// <summary>
    /// The character after a position, as the rules look at it.
    /// </summary>
    /// <param name="Class">Its class.</param>
    /// <param name="IsEastAsian">Whether it is East Asian (fullwidth, wide or halfwidth).</param>
    /// <param name="IsInitialQuote">Whether it is an initial quote (Pi).</param>
    /// <param name="NextIsEastAsian">Whether the character after it is East Asian, or <see langword="null"/> at the end.</param>
    /// <param name="Next">The class of the character after it, or <see langword="null"/> at the end.</param>
    /// <param name="NextNext">The class of the character after that, or <see langword="null"/>.</param>
    private readonly record struct After(LineBreakClass Class, bool IsEastAsian, bool IsInitialQuote, bool? NextIsEastAsian, LineBreakClass? Next, LineBreakClass? NextNext);

    /// <summary>
    /// A code point and the index of its first character.
    /// </summary>
    private readonly record struct CodePoint(int Value, int Index);
}
