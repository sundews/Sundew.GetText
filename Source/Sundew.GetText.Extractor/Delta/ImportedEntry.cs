// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ImportedEntry.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Delta;

using System.Collections.Generic;
using Sundew.GetText.Extractor.Po;

/// <summary>
/// The result of importing one entry of a delta.
/// </summary>
/// <param name="Key">The key of the delta entry.</param>
/// <param name="Outcome">What was done.</param>
/// <param name="Problems">The problems that kept the entry fuzzy, or made it partial.</param>
/// <param name="Note">Why: the reason of a reject, both texts of a conflict, or why an entry stayed fuzzy without a problem.</param>
/// <param name="Rejected">The entry as written to the rejects file, or <see langword="null"/>.</param>
/// <param name="IsChange">Whether the entry changed the target.</param>
internal sealed record ImportedEntry(PoKey Key, ImportOutcome Outcome, IReadOnlyList<string> Problems, string? Note, PoEntry? Rejected, bool IsChange = false)
{
    /// <summary>
    /// Gets a value indicating whether the entry needs attention: a conflict, a reject, a partial plural or a failed check (exit 1).
    /// </summary>
    public bool IsProblem => this.Outcome is ImportOutcome.Conflict or ImportOutcome.Rejected or ImportOutcome.Partial || this.Problems.Count > 0;
}
