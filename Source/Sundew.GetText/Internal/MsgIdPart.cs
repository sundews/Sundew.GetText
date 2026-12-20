// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MsgIdPart.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

/// <summary>
/// One part of an interpolated string, as <see cref="MsgIdShape"/> reads it: a literal (its value, braces not doubled) or a hole (the
/// source text of its expression, its alignment and its format).
/// </summary>
internal readonly struct MsgIdPart
{
    private MsgIdPart(bool isHole, string? text, int alignment, string? format)
    {
        this.IsHole = isHole;
        this.Text = text;
        this.Alignment = alignment;
        this.Format = format;
    }

    /// <summary>
    /// Gets a value indicating whether the part is a hole.
    /// </summary>
    public bool IsHole { get; }

    /// <summary>
    /// Gets the value of a literal, or the source text of a hole's expression (<see langword="null"/> when it is not known).
    /// </summary>
    public string? Text { get; }

    /// <summary>
    /// Gets the alignment of a hole; 0 when it has none.
    /// </summary>
    public int Alignment { get; }

    /// <summary>
    /// Gets the format of a hole, or <see langword="null"/>.
    /// </summary>
    public string? Format { get; }

    /// <summary>
    /// Creates a literal part.
    /// </summary>
    /// <param name="value">The literal's value, braces not doubled.</param>
    /// <returns>The part.</returns>
    public static MsgIdPart Literal(string value)
    {
        return new MsgIdPart(false, value, 0, null);
    }

    /// <summary>
    /// Creates a hole part.
    /// </summary>
    /// <param name="expression">The source text of the hole's expression, or <see langword="null"/>.</param>
    /// <param name="alignment">The alignment; 0 for none.</param>
    /// <param name="format">The format, or <see langword="null"/>.</param>
    /// <returns>The part.</returns>
    public static MsgIdPart Hole(string? expression, int alignment, string? format)
    {
        return new MsgIdPart(true, expression, alignment, string.IsNullOrEmpty(format) ? null : format);
    }
}
