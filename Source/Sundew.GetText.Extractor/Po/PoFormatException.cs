// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoFormatException.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Po;

using System;

/// <summary>
/// A PO file that cannot be read, with the line of the problem.
/// </summary>
internal sealed class PoFormatException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PoFormatException"/> class.
    /// </summary>
    /// <param name="message">The problem.</param>
    /// <param name="line">The 1-based line.</param>
    public PoFormatException(string message, int line)
        : base(message)
    {
        this.LineNumber = line;
    }

    /// <summary>
    /// Gets the 1-based line of the problem.
    /// </summary>
    public int LineNumber { get; }
}
