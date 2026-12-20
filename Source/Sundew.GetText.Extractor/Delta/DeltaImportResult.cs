// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DeltaImportResult.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Delta;

using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The result of importing a delta into a .po.
/// </summary>
/// <param name="Refusal">Why the whole delta was refused (nothing applied), or <see langword="null"/>.</param>
/// <param name="Entries">The result per delta entry, in delta order.</param>
/// <param name="HeaderChanged">Whether header fields were taken from the delta.</param>
internal sealed record DeltaImportResult(string? Refusal, IReadOnlyList<ImportedEntry> Entries, bool HeaderChanged)
{
    /// <summary>
    /// Gets a value indicating whether the delta was refused.
    /// </summary>
    public bool IsRefused => this.Refusal != null;

    /// <summary>
    /// Gets a value indicating whether anything needs attention (exit 1).
    /// </summary>
    public bool HasProblems => this.Entries.Any(x => x.IsProblem);

    /// <summary>
    /// Gets the rejected entries.
    /// </summary>
    public IReadOnlyList<ImportedEntry> Rejects => this.Entries.Where(x => x.Rejected != null).ToList();

    /// <summary>
    /// Creates a refused result.
    /// </summary>
    /// <param name="reason">The reason.</param>
    /// <returns>The result.</returns>
    public static DeltaImportResult Refuse(string reason)
    {
        return new DeltaImportResult(reason, new List<ImportedEntry>(), false);
    }

    /// <summary>
    /// Counts the entries with an outcome.
    /// </summary>
    /// <param name="outcome">The outcome.</param>
    /// <returns>The count.</returns>
    public int Count(ImportOutcome outcome)
    {
        return this.Entries.Count(x => x.Outcome == outcome);
    }
}
