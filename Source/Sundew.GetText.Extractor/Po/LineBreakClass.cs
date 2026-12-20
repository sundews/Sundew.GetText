// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LineBreakClass.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Po;

/// <summary>
/// The line break classes of Unicode Standard Annex #14 that the PO writer distinguishes; SA, AI, CJ and XX are resolved when classes are
/// assigned (to AL, AL, NS and AL), as libunistring does for text that is not East Asian.
/// </summary>
internal enum LineBreakClass
{
    /// <summary>Alphabetic.</summary>
    AL,

    /// <summary>Hebrew letter.</summary>
    HL,

    /// <summary>Numeric.</summary>
    NU,

    /// <summary>Open punctuation.</summary>
    OP,

    /// <summary>Close punctuation.</summary>
    CL,

    /// <summary>Close parenthesis.</summary>
    CP,

    /// <summary>Quotation.</summary>
    QU,

    /// <summary>Non-breaking ("glue").</summary>
    GL,

    /// <summary>Nonstarter.</summary>
    NS,

    /// <summary>Exclamation or interrogation.</summary>
    EX,

    /// <summary>Symbols allowing break after.</summary>
    SY,

    /// <summary>Infix numeric separator.</summary>
    IS,

    /// <summary>Prefix numeric.</summary>
    PR,

    /// <summary>Postfix numeric.</summary>
    PO,

    /// <summary>Ideographic.</summary>
    ID,

    /// <summary>Inseparable.</summary>
    IN,

    /// <summary>Hyphen.</summary>
    HY,

    /// <summary>Break after.</summary>
    BA,

    /// <summary>Break before.</summary>
    BB,

    /// <summary>Break opportunity before and after.</summary>
    B2,

    /// <summary>Zero width space.</summary>
    ZW,

    /// <summary>Combining mark.</summary>
    CM,

    /// <summary>Word joiner.</summary>
    WJ,

    /// <summary>Hangul LV syllable.</summary>
    H2,

    /// <summary>Hangul LVT syllable.</summary>
    H3,

    /// <summary>Hangul L jamo.</summary>
    JL,

    /// <summary>Hangul V jamo.</summary>
    JV,

    /// <summary>Hangul T jamo.</summary>
    JT,

    /// <summary>Regional indicator.</summary>
    RI,

    /// <summary>Emoji base.</summary>
    EB,

    /// <summary>Emoji modifier.</summary>
    EM,

    /// <summary>Zero width joiner.</summary>
    ZWJ,

    /// <summary>Space.</summary>
    SP,

    /// <summary>Contingent break opportunity.</summary>
    CB,

    /// <summary>Mandatory break (NEL, LS and PS: the escaped text of a PO string holds no CR or LF).</summary>
    BK,
}
