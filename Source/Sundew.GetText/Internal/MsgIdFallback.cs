// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MsgIdFallback.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

/// <summary>
/// A hole of a msgid that is named by its argument index, for the analyzer.
/// </summary>
internal readonly struct MsgIdFallback
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MsgIdFallback"/> struct.
    /// </summary>
    /// <param name="hole">The index of the hole among the holes of its text.</param>
    /// <param name="isInSingular">Whether the hole is in the singular text of a plural.</param>
    /// <param name="expression">The source text of the hole's expression.</param>
    /// <param name="argument">The argument index, which is the hole's name.</param>
    /// <param name="reason">Why the hole is named by its index.</param>
    public MsgIdFallback(int hole, bool isInSingular, string? expression, int argument, MsgIdFallbackReason reason)
    {
        this.Hole = hole;
        this.IsInSingular = isInSingular;
        this.Expression = expression;
        this.Argument = argument;
        this.Reason = reason;
    }

    /// <summary>
    /// Gets the index of the hole among the holes of its text.
    /// </summary>
    public int Hole { get; }

    /// <summary>
    /// Gets a value indicating whether the hole is in the singular text of a plural.
    /// </summary>
    public bool IsInSingular { get; }

    /// <summary>
    /// Gets the source text of the hole's expression.
    /// </summary>
    public string? Expression { get; }

    /// <summary>
    /// Gets the argument index, which is the hole's name.
    /// </summary>
    public int Argument { get; }

    /// <summary>
    /// Gets why the hole is named by its index.
    /// </summary>
    public MsgIdFallbackReason Reason { get; }
}
