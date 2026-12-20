// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LineBreakClasses.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Po;

using System.Globalization;

/// <summary>
/// The line break class and the display width of a code point, as the PO writer of GNU gettext (libunistring) sees them in UTF-8 text.
/// </summary>
/// <remarks>
/// <para>
/// .NET has no line break property data and nothing may be downloaded, so this is a table of what PO files hold: an exact table for
/// U+0000 to U+00FF, explicit ranges for general punctuation, CJK, Hangul and emoji, and the general category for the rest. A gap is a
/// one-line fix here; until then, a file with such a character is rewrapped once by the next msgmerge, which loses nothing.
/// </para>
/// <para>
/// Widths follow libunistring's <c>uc_width</c> for a UTF-8 locale: 2 for East Asian Wide and Fullwidth (CJK, Hangul, fullwidth forms,
/// emoji presentation), 0 for combining marks and format characters, -1 for control characters (not counted), 1 otherwise (ambiguous
/// characters count 1).
/// </para>
/// </remarks>
internal static class LineBreakClasses
{
    // U+0020 to U+007E.
    private static readonly LineBreakClass[] Ascii =
    {
        LineBreakClass.SP, LineBreakClass.EX, LineBreakClass.QU, LineBreakClass.AL, LineBreakClass.PR, LineBreakClass.PO, LineBreakClass.AL, LineBreakClass.QU, // space ! " # $ % & '
        LineBreakClass.OP, LineBreakClass.CP, LineBreakClass.AL, LineBreakClass.PR, LineBreakClass.IS, LineBreakClass.HY, LineBreakClass.IS, LineBreakClass.SY, // ( ) * + , - . /
        LineBreakClass.NU, LineBreakClass.NU, LineBreakClass.NU, LineBreakClass.NU, LineBreakClass.NU, LineBreakClass.NU, LineBreakClass.NU, LineBreakClass.NU, // 0 to 7
        LineBreakClass.NU, LineBreakClass.NU, LineBreakClass.IS, LineBreakClass.IS, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.EX, // 8 9 : ; < = > ?
        LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, // @ A to G
        LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, // H to O
        LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, // P to W
        LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.OP, LineBreakClass.PR, LineBreakClass.CP, LineBreakClass.AL, LineBreakClass.AL, // X Y Z [ \ ] ^ _
        LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, // ` a to g
        LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, // h to o
        LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, // p to w
        LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.OP, LineBreakClass.BA, LineBreakClass.CL, LineBreakClass.AL, // x y z { | } ~
    };

    // U+00A0 to U+00BF; U+00C0 to U+00FF are letters (AL), the ambiguous x and division signs too.
    private static readonly LineBreakClass[] Latin1 =
    {
        LineBreakClass.GL, LineBreakClass.OP, LineBreakClass.PO, LineBreakClass.PR, LineBreakClass.PR, LineBreakClass.PR, LineBreakClass.AL, LineBreakClass.AL, // NBSP ¡ ¢ £ ¤ ¥ ¦ §
        LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.QU, LineBreakClass.AL, LineBreakClass.BA, LineBreakClass.AL, LineBreakClass.AL, // ¨ © ª « ¬ SHY ® ¯
        LineBreakClass.PO, LineBreakClass.PR, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.BB, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, // ° ± ² ³ ´ µ ¶ ·
        LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.QU, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.AL, LineBreakClass.OP, // ¸ ¹ º » ¼ ½ ¾ ¿
    };

    /// <summary>
    /// Gets the line break class of a code point.
    /// </summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The class.</returns>
    public static LineBreakClass Get(int codePoint)
    {
        if (codePoint >= 0x20 && codePoint <= 0x7E)
        {
            return Ascii[codePoint - 0x20];
        }

        if (codePoint < 0xA0)
        {
            // Control characters other than the escaped ones are written raw and break like combining marks (CM); NEL is a line break.
            return codePoint == 0x09 ? LineBreakClass.BA : codePoint == 0x85 ? LineBreakClass.BK : LineBreakClass.CM;
        }

        if (codePoint <= 0xBF)
        {
            return Latin1[codePoint - 0xA0];
        }

        if (codePoint <= 0xFF)
        {
            return LineBreakClass.AL;
        }

        return GetOther(codePoint);
    }

    /// <summary>
    /// Gets the display width of a code point.
    /// </summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The width: 0, 1 or 2, or -1 for a control character.</returns>
    public static int GetWidth(int codePoint)
    {
        if (codePoint < 0x20 || (codePoint >= 0x7F && codePoint < 0xA0))
        {
            return -1;
        }

        if (codePoint < 0x300)
        {
            // The soft hyphen has width 0 in libunistring (msgcat fits one more character on a line with one).
            return codePoint == 0xAD ? 0 : 1;
        }

        if ((codePoint >= 0x200B && codePoint <= 0x200F) || (codePoint >= 0x2060 && codePoint <= 0x2064) || codePoint == 0xFEFF || (codePoint >= 0x1160 && codePoint <= 0x11FF))
        {
            return 0;
        }

        var category = CharUnicodeInfo.GetUnicodeCategory(codePoint);
        if (category is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.Format)
        {
            return 0;
        }

        return IsWide(codePoint) ? 2 : 1;
    }

    /// <summary>
    /// Gets a value indicating whether a code point is East Asian in the sense of the line break rules LB19a and LB30 (East Asian Width
    /// F, W or H).
    /// </summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsEastAsian(int codePoint)
    {
        return IsWide(codePoint) || codePoint == 0x20A9 || (codePoint >= 0xFF61 && codePoint <= 0xFFDC) || (codePoint >= 0xFFE8 && codePoint <= 0xFFEE);
    }

    private static bool IsWide(int codePoint)
    {
        return (codePoint >= 0x1100 && codePoint <= 0x115F)
            || (codePoint >= 0x231A && codePoint <= 0x231B)
            || (codePoint >= 0x2329 && codePoint <= 0x232A)
            || (codePoint >= 0x23E9 && codePoint <= 0x23EC)
            || codePoint == 0x23F0
            || codePoint == 0x23F3
            || (codePoint >= 0x25FD && codePoint <= 0x25FE)
            || (codePoint >= 0x2614 && codePoint <= 0x2615)
            || (codePoint >= 0x2648 && codePoint <= 0x2653)
            || codePoint == 0x267F
            || codePoint == 0x2693
            || codePoint == 0x26A1
            || (codePoint >= 0x26AA && codePoint <= 0x26AB)
            || (codePoint >= 0x26BD && codePoint <= 0x26BE)
            || (codePoint >= 0x26C4 && codePoint <= 0x26C5)
            || codePoint == 0x26CE
            || codePoint == 0x26D4
            || codePoint == 0x26EA
            || (codePoint >= 0x26F2 && codePoint <= 0x26F3)
            || codePoint == 0x26F5
            || codePoint == 0x26FA
            || codePoint == 0x26FD
            || codePoint == 0x2705
            || (codePoint >= 0x270A && codePoint <= 0x270B)
            || codePoint == 0x2728
            || codePoint == 0x274C
            || codePoint == 0x274E
            || (codePoint >= 0x2753 && codePoint <= 0x2755)
            || codePoint == 0x2757
            || (codePoint >= 0x2795 && codePoint <= 0x2797)
            || codePoint == 0x27B0
            || codePoint == 0x27BF
            || (codePoint >= 0x2B1B && codePoint <= 0x2B1C)
            || codePoint == 0x2B50
            || codePoint == 0x2B55
            || (codePoint >= 0x2E80 && codePoint <= 0x303E)
            || (codePoint >= 0x3041 && codePoint <= 0x33FF)
            || (codePoint >= 0x3400 && codePoint <= 0x4DBF)
            || (codePoint >= 0x4E00 && codePoint <= 0x9FFF)
            || (codePoint >= 0xA000 && codePoint <= 0xA4CF)
            || (codePoint >= 0xA960 && codePoint <= 0xA97F)
            || (codePoint >= 0xAC00 && codePoint <= 0xD7A3)
            || (codePoint >= 0xF900 && codePoint <= 0xFAFF)
            || (codePoint >= 0xFE10 && codePoint <= 0xFE19)
            || (codePoint >= 0xFE30 && codePoint <= 0xFE6F)
            || (codePoint >= 0xFF00 && codePoint <= 0xFF60)
            || (codePoint >= 0xFFE0 && codePoint <= 0xFFE6)
            || (codePoint >= 0x16FE0 && codePoint <= 0x18AFF)
            || (codePoint >= 0x1B000 && codePoint <= 0x1B2FF)
            || codePoint == 0x1F004
            || codePoint == 0x1F0CF
            || codePoint == 0x1F18E
            || (codePoint >= 0x1F191 && codePoint <= 0x1F19A)
            || (codePoint >= 0x1F200 && codePoint <= 0x1F251)
            || (codePoint >= 0x1F300 && codePoint <= 0x1F64F && !IsTextPresentation(codePoint))
            || (codePoint >= 0x1F680 && codePoint <= 0x1F6FF && !IsTextPresentation(codePoint))
            || (codePoint >= 0x1F7E0 && codePoint <= 0x1F7EB)
            || (codePoint >= 0x1F90C && codePoint <= 0x1F9FF && !IsTextPresentation(codePoint))
            || (codePoint >= 0x1FA70 && codePoint <= 0x1FAFF)
            || (codePoint >= 0x20000 && codePoint <= 0x2FFFD)
            || (codePoint >= 0x30000 && codePoint <= 0x3FFFD);
    }

    private static bool IsTextPresentation(int codePoint)
    {
        // Pictographs in the emoji blocks that default to text presentation (East Asian Width neutral).
        return (codePoint >= 0x1F321 && codePoint <= 0x1F32C)
            || codePoint == 0x1F336
            || codePoint == 0x1F37D
            || (codePoint >= 0x1F394 && codePoint <= 0x1F39F)
            || (codePoint >= 0x1F3CB && codePoint <= 0x1F3CE)
            || (codePoint >= 0x1F3D4 && codePoint <= 0x1F3DF)
            || (codePoint >= 0x1F3F1 && codePoint <= 0x1F3F3)
            || (codePoint >= 0x1F3F5 && codePoint <= 0x1F3F7)
            || codePoint == 0x1F43F
            || codePoint == 0x1F441
            || (codePoint >= 0x1F4FD && codePoint <= 0x1F4FE)
            || (codePoint >= 0x1F53E && codePoint <= 0x1F54A)
            || codePoint == 0x1F54F
            || (codePoint >= 0x1F568 && codePoint <= 0x1F579)
            || (codePoint >= 0x1F57B && codePoint <= 0x1F594)
            || (codePoint >= 0x1F597 && codePoint <= 0x1F5A3)
            || (codePoint >= 0x1F5A5 && codePoint <= 0x1F5FA)
            || (codePoint >= 0x1F6C6 && codePoint <= 0x1F6CB)
            || (codePoint >= 0x1F6CD && codePoint <= 0x1F6CF)
            || (codePoint >= 0x1F6D3 && codePoint <= 0x1F6D4)
            || (codePoint >= 0x1F6E0 && codePoint <= 0x1F6EA)
            || (codePoint >= 0x1F6F0 && codePoint <= 0x1F6F3);
    }

    private static LineBreakClass GetOther(int codePoint)
    {
        if (IsEmojiBase(codePoint))
        {
            return LineBreakClass.EB;
        }

        switch (codePoint)
        {
            case 0x2028:
            case 0x2029:
                return LineBreakClass.BK;
            case 0x02C8:
            case 0x02CC:
            case 0x02DF:
            case 0x0F01:
            case 0x0F02:
            case 0x0F03:
            case 0x0F04:
            case 0x0F06:
            case 0x0F07:
            case 0x0F09:
            case 0x0F0A:
            case 0x0FD0:
            case 0x0FD1:
            case 0x0FD3:
            case 0x1806:
            case 0x1FFD:
            case 0xA874:
            case 0xA875:
                return LineBreakClass.BB;
            case 0x2116:
            case 0x2212:
            case 0x2213:
                return LineBreakClass.PR;
            case 0xFF08:
            case 0xFF3B:
            case 0xFF5B:
            case 0xFF5F:
            case 0xFF62:
            case 0x2E18:
                return LineBreakClass.OP;
            case 0xFF09:
            case 0xFF3D:
            case 0xFF5D:
            case 0xFF60:
            case 0xFF63:
                return LineBreakClass.CL;
            case 0xFFE0:
                return LineBreakClass.PO;
            case 0xFFE1:
            case 0xFFE5:
            case 0xFFE6:
                return LineBreakClass.PR;
            case 0x2E3A:
            case 0x2E3B:
                return LineBreakClass.B2;
            case 0x303D:
                return LineBreakClass.ID;
            case 0x2015:
                // The horizontal bar is ambiguous (AI), resolved to AL.
                return LineBreakClass.AL;
            case 0x2007:
            case 0x2011:
            case 0x202F:
            case 0x034F:
            case 0x180E:
                return LineBreakClass.GL;
            case 0x200B:
                return LineBreakClass.ZW;
            case 0x200D:
                return LineBreakClass.ZWJ;
            case 0x2014:
                return LineBreakClass.B2;
            case 0x2018:
            case 0x2019:
            case 0x201B:
            case 0x201C:
            case 0x201D:
            case 0x201F:
            case 0x2039:
            case 0x203A:
            case 0x2E00:
            case 0x2E01:
                return LineBreakClass.QU;
            case 0x201A:
            case 0x201E:
            case 0x2045:
            case 0x207D:
            case 0x208D:
                return LineBreakClass.OP;
            case 0x2046:
            case 0x207E:
            case 0x208E:
                return LineBreakClass.CL;
            case 0x2024:
            case 0x2025:
            case 0x2026:
            case 0xFE19:
                return LineBreakClass.IN;
            case 0x203C:
            case 0x203D:
            case 0x2047:
            case 0x2048:
            case 0x2049:
            case 0x3005:
            case 0x301C:
            case 0x303B:
            case 0x303C:
            case 0x309B:
            case 0x309C:
            case 0x309D:
            case 0x309E:
            case 0x30A0:
            case 0x30FB:
            case 0x30FC:
            case 0x30FD:
            case 0x30FE:
            case 0xFF1A:
            case 0xFF1B:
            case 0xFF65:
                return LineBreakClass.NS;
            case 0x2044:
                return LineBreakClass.IS;
            case 0x2060:
            case 0xFEFF:
                return LineBreakClass.WJ;
            case 0x3001:
            case 0x3002:
            case 0xFF0C:
            case 0xFF0E:
            case 0xFF61:
            case 0xFF64:
                return LineBreakClass.CL;
            case 0xFF01:
            case 0xFF1F:
                return LineBreakClass.EX;
            case 0xFF04:
                return LineBreakClass.PR;
            case 0xFF05:
                return LineBreakClass.PO;
            case 0x0F0B:
            case 0x1680:
            case 0x2027:
            case 0x205F:
            case 0x3000:
                return LineBreakClass.BA;
        }

        if (codePoint >= 0x2000 && codePoint <= 0x200A)
        {
            return LineBreakClass.BA;
        }

        if (codePoint == 0x2010 || codePoint == 0x2012 || codePoint == 0x2013)
        {
            return LineBreakClass.BA;
        }

        if ((codePoint >= 0x200C && codePoint <= 0x200F) || (codePoint >= 0x202A && codePoint <= 0x202E) || (codePoint >= 0x2066 && codePoint <= 0x206F))
        {
            return LineBreakClass.CM;
        }

        if (codePoint >= 0x2030 && codePoint <= 0x2037)
        {
            return LineBreakClass.PO;
        }

        if (codePoint >= 0x20A0 && codePoint <= 0x20CF)
        {
            return LineBreakClass.PR;
        }

        if (codePoint >= 0x05D0 && codePoint <= 0x05F2)
        {
            return LineBreakClass.HL;
        }

        if (codePoint >= 0x1100 && codePoint <= 0x115F)
        {
            return LineBreakClass.JL;
        }

        if (codePoint >= 0x1160 && codePoint <= 0x11A7)
        {
            return LineBreakClass.JV;
        }

        if (codePoint >= 0x11A8 && codePoint <= 0x11FF)
        {
            return LineBreakClass.JT;
        }

        if (codePoint >= 0xAC00 && codePoint <= 0xD7A3)
        {
            return (codePoint - 0xAC00) % 28 == 0 ? LineBreakClass.H2 : LineBreakClass.H3;
        }

        if (codePoint >= 0x3008 && codePoint <= 0x3011)
        {
            return (codePoint & 1) == 0 ? LineBreakClass.OP : LineBreakClass.CL;
        }

        if (codePoint >= 0x3014 && codePoint <= 0x301B)
        {
            return (codePoint & 1) == 0 ? LineBreakClass.OP : LineBreakClass.CL;
        }

        if (codePoint == 0x301D)
        {
            return LineBreakClass.OP;
        }

        if (codePoint == 0x301E || codePoint == 0x301F)
        {
            return LineBreakClass.CL;
        }

        if (codePoint >= 0x31F0 && codePoint <= 0x31FF)
        {
            // Small katakana for Ainu: CJ, resolved to NS.
            return LineBreakClass.NS;
        }

        if (codePoint >= 0x3041 && codePoint <= 0x30FF)
        {
            return IsSmallKana(codePoint) ? LineBreakClass.NS : LineBreakClass.ID;
        }

        if (codePoint >= 0xFF66 && codePoint <= 0xFF9F)
        {
            // Halfwidth katakana: ID (narrow, width 1), the small ones and the prolonged sound mark CJ (NS), the voiced sound marks NS.
            return codePoint == 0xFF66 || (codePoint >= 0xFF71 && codePoint <= 0xFF9D) ? LineBreakClass.ID : LineBreakClass.NS;
        }

        if (codePoint >= 0x1F1E6 && codePoint <= 0x1F1FF)
        {
            return LineBreakClass.RI;
        }

        if (codePoint >= 0x1F3FB && codePoint <= 0x1F3FF)
        {
            return LineBreakClass.EM;
        }

        if ((codePoint >= 0x2E80 && codePoint <= 0x2FFF)
            || codePoint == 0x3003
            || (codePoint >= 0x3006 && codePoint <= 0x3007)
            || (codePoint >= 0x3012 && codePoint <= 0x3013)
            || (codePoint >= 0x3020 && codePoint <= 0x3029)
            || (codePoint >= 0x3030 && codePoint <= 0x303A)
            || (codePoint >= 0x3100 && codePoint <= 0x33FF)
            || (codePoint >= 0x3400 && codePoint <= 0x4DBF)
            || (codePoint >= 0x4E00 && codePoint <= 0x9FFF)
            || (codePoint >= 0xA000 && codePoint <= 0xA4CF)
            || (codePoint >= 0xF900 && codePoint <= 0xFAFF)
            || (codePoint >= 0xFE30 && codePoint <= 0xFE4F)
            || (codePoint >= 0xFF00 && codePoint <= 0xFF60)
            || (codePoint >= 0xFFE0 && codePoint <= 0xFFE6)
            || (codePoint >= 0x1F000 && codePoint <= 0x1FAFF)
            || (codePoint >= 0x20000 && codePoint <= 0x3FFFD))
        {
            return LineBreakClass.ID;
        }

        switch (CharUnicodeInfo.GetUnicodeCategory(codePoint))
        {
            case UnicodeCategory.NonSpacingMark:
            case UnicodeCategory.EnclosingMark:
            case UnicodeCategory.SpacingCombiningMark:
            case UnicodeCategory.Control:
            case UnicodeCategory.Format:
                return LineBreakClass.CM;
            case UnicodeCategory.DecimalDigitNumber:
                return LineBreakClass.NU;
            case UnicodeCategory.OpenPunctuation:
                return LineBreakClass.OP;
            case UnicodeCategory.ClosePunctuation:
                return LineBreakClass.CL;
            case UnicodeCategory.InitialQuotePunctuation:
            case UnicodeCategory.FinalQuotePunctuation:
                return LineBreakClass.QU;
            case UnicodeCategory.SpaceSeparator:
                return LineBreakClass.BA;
            case UnicodeCategory.DashPunctuation:
                return LineBreakClass.BA;
            default:
                return LineBreakClass.AL;
        }
    }

    private static bool IsEmojiBase(int codePoint)
    {
        // Emoji_Modifier_Base of Unicode's emoji data, which is EB (LB30b: EB × EM keeps a skin tone with its emoji).
        return codePoint == 0x261D
            || codePoint == 0x26F9
            || (codePoint >= 0x270A && codePoint <= 0x270D)
            || codePoint == 0x1F385
            || (codePoint >= 0x1F3C2 && codePoint <= 0x1F3C4)
            || codePoint == 0x1F3C7
            || (codePoint >= 0x1F3CA && codePoint <= 0x1F3CC)
            || (codePoint >= 0x1F442 && codePoint <= 0x1F443)
            || (codePoint >= 0x1F446 && codePoint <= 0x1F450)
            || (codePoint >= 0x1F466 && codePoint <= 0x1F478)
            || codePoint == 0x1F47C
            || (codePoint >= 0x1F481 && codePoint <= 0x1F483)
            || (codePoint >= 0x1F485 && codePoint <= 0x1F487)
            || codePoint == 0x1F48F
            || codePoint == 0x1F491
            || codePoint == 0x1F4AA
            || (codePoint >= 0x1F574 && codePoint <= 0x1F575)
            || codePoint == 0x1F57A
            || codePoint == 0x1F590
            || (codePoint >= 0x1F595 && codePoint <= 0x1F596)
            || (codePoint >= 0x1F645 && codePoint <= 0x1F647)
            || (codePoint >= 0x1F64B && codePoint <= 0x1F64F)
            || codePoint == 0x1F6A3
            || (codePoint >= 0x1F6B4 && codePoint <= 0x1F6B6)
            || codePoint == 0x1F6C0
            || codePoint == 0x1F6CC
            || codePoint == 0x1F90C
            || codePoint == 0x1F90F
            || (codePoint >= 0x1F918 && codePoint <= 0x1F91F)
            || codePoint == 0x1F926
            || (codePoint >= 0x1F930 && codePoint <= 0x1F939)
            || (codePoint >= 0x1F93C && codePoint <= 0x1F93E)
            || codePoint == 0x1F977
            || (codePoint >= 0x1F9B5 && codePoint <= 0x1F9B6)
            || (codePoint >= 0x1F9B8 && codePoint <= 0x1F9B9)
            || codePoint == 0x1F9BB
            || (codePoint >= 0x1F9CD && codePoint <= 0x1F9CF)
            || (codePoint >= 0x1F9D1 && codePoint <= 0x1F9DD)
            || (codePoint >= 0x1FAC3 && codePoint <= 0x1FAC5)
            || (codePoint >= 0x1FAF0 && codePoint <= 0x1FAF8);
    }

    private static bool IsSmallKana(int codePoint)
    {
        switch (codePoint)
        {
            case 0x3041:
            case 0x3043:
            case 0x3045:
            case 0x3047:
            case 0x3049:
            case 0x3063:
            case 0x3083:
            case 0x3085:
            case 0x3087:
            case 0x308E:
            case 0x3095:
            case 0x3096:
            case 0x30A1:
            case 0x30A3:
            case 0x30A5:
            case 0x30A7:
            case 0x30A9:
            case 0x30C3:
            case 0x30E3:
            case 0x30E5:
            case 0x30E7:
            case 0x30EE:
            case 0x30F5:
            case 0x30F6:
                return true;
            default:
                return false;
        }
    }
}
