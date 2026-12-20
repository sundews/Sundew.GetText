// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DeltaHash.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Delta;

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Sundew.GetText.Extractor.Po;

/// <summary>
/// The base hash of an entry (UNCONFIRMED U36): the state a translator starts from, so import can tell whether the source or the target
/// changed since export. SHA-256 of the UTF-8 of msgctxt, msgid, msgid_plural, every msgstr, the fuzzy flag and the previous fields,
/// joined with U+0000 (U+0001 for a missing field); lowercase hex, the first 16 characters. References and comments are not hashed, so
/// moving code is not a change.
/// </summary>
/// <remarks>
/// The entry is hashed as gettext would write it: <c>fuzzy</c> counts only with a msgstr (or msgstr[0]), and the previous fields only on
/// a fuzzy entry. So a file rewritten by msgmerge or by sgx's writer has the same hashes as before.
/// </remarks>
internal static class DeltaHash
{
    private const char Separator = '\u0000';
    private const string Missing = "\u0001";
    private const int Length = 16;

    /// <summary>
    /// Computes the hash of an entry.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <returns>16 lowercase hex characters.</returns>
    public static string Compute(PoEntry entry)
    {
        var isFuzzy = IsEffectivelyFuzzy(entry);
        var fields = new List<string>
        {
            entry.Context ?? Missing,
            entry.Id,
            entry.IdPlural ?? Missing,
        };
        fields.AddRange(entry.Translations);
        fields.Add(isFuzzy ? PoEntry.FuzzyFlag : string.Empty);
        fields.Add(isFuzzy ? entry.PreviousContext ?? Missing : Missing);
        fields.Add(isFuzzy ? entry.PreviousId ?? Missing : Missing);
        fields.Add(isFuzzy ? entry.PreviousIdPlural ?? Missing : Missing);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(string.Join(Separator, fields)));
        return Convert.ToHexStringLower(bytes).Substring(0, Length);
    }

    /// <summary>
    /// Gets a value indicating whether an entry is fuzzy as gettext keeps it: flagged and with a msgstr (or msgstr[0]).
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <returns><see langword="true"/> when the entry is fuzzy.</returns>
    public static bool IsEffectivelyFuzzy(PoEntry entry)
    {
        return entry.IsFuzzy && HasFirstTranslation(entry.Translations);
    }

    /// <summary>
    /// Gets a value indicating whether a list of translations has a msgstr (or msgstr[0]).
    /// </summary>
    /// <param name="translations">The translations.</param>
    /// <returns><see langword="true"/> when the first translation is filled.</returns>
    public static bool HasFirstTranslation(IReadOnlyList<string> translations)
    {
        return translations.Count > 0 && translations[0].Length > 0;
    }
}
