// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ImportOutcome.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Delta;

/// <summary>
/// What <c>sgx import</c> did with an entry of a delta.
/// </summary>
internal enum ImportOutcome
{
    /// <summary>The translator did not touch the entry; nothing to do.</summary>
    Skipped,

    /// <summary>The translation was imported and is not fuzzy.</summary>
    Imported,

    /// <summary>The translation was imported and kept fuzzy: a check failed, it was still fuzzy in the delta, or it is machine-translated.</summary>
    ImportedFuzzy,

    /// <summary>A plural was imported with msgstr[0] empty: gettext cannot keep it fuzzy, so it counts as untranslated.</summary>
    Partial,

    /// <summary>The translator emptied a suggestion: the target's guess was removed.</summary>
    Cleared,

    /// <summary>The target already holds what the delta has (a re-import, or the same edit by two translators).</summary>
    Same,

    /// <summary>The target changed since export; it was kept.</summary>
    Conflict,

    /// <summary>The entry cannot be matched to the target; its translation was written to the rejects file.</summary>
    Rejected,
}
