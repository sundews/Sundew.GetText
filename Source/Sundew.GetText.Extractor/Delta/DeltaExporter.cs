// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DeltaExporter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Delta;

using System;
using System.Collections.Generic;
using Sundew.GetText.Extractor.Po;
using Sundew.GetText.Extractor.Stats;

/// <summary>
/// <c>sgx export</c> (spec 9.1) [plan]: a delta is not a new format but the untranslated and fuzzy entries of a .po merged with the new
/// .pot, a normal .po that Poedit, Weblate and Lokalize read. Each entry gets <c>#. sgx-base: &lt;hash&gt;</c> and, for each previous field
/// that differs from the current one, <c>#. sgx-diff: &lt;field&gt; &lt;word diff&gt;</c>; the header gets <c>X-Sgx-Delta-Of</c> and
/// <c>X-Sgx-Delta-Base</c>; the manifest holds the same per entry.
/// </summary>
internal static class DeltaExporter
{
    /// <summary>The prefix of the base hash comment.</summary>
    public const string BaseMarker = "sgx-base:";

    /// <summary>The prefix of a word diff comment.</summary>
    public const string DiffMarker = "sgx-diff:";

    /// <summary>The header field naming the language of the .po the delta was cut from.</summary>
    public const string DeltaOfField = "X-Sgx-Delta-Of";

    /// <summary>The header field holding the POT-Creation-Date of the .po the delta was cut from.</summary>
    public const string DeltaBaseField = "X-Sgx-Delta-Base";

    /// <summary>The header field holding the identity of the export (<see cref="DeltaManifest.ComputeId"/>), also in the manifest.</summary>
    public const string DeltaIdField = "X-Sgx-Delta-Id";

    /// <summary>The header field a machine-translation step sets to <c>yes</c>, so import keeps every entry fuzzy.</summary>
    public const string MachineTranslatedField = "X-Sgx-Machine-Translated";

    /// <summary>
    /// Cuts the delta of a .po.
    /// </summary>
    /// <param name="po">The .po.</param>
    /// <param name="manifestPo">The .po path as the manifest names it: relative to the manifest, with <c>/</c>.</param>
    /// <returns>The delta, or <see langword="null"/> when the .po has nothing to translate.</returns>
    public static DeltaExport? Export(PoFile po, string manifestPo)
    {
        var header = po.HeaderFields;
        var pluralForms = header.Get("Plural-Forms");
        var pluralCount = CatalogStatistics.GetPluralCount(pluralForms);
        var delta = new PoFile(po.Header?.Clone() ?? new PoEntry(null, string.Empty, null));
        var entries = new List<DeltaManifestEntry>();
        var untranslated = 0;
        var fuzzy = 0;
        var newWords = 0;
        var fuzzyWords = 0;
        foreach (var entry in po.Entries)
        {
            if (entry.IsObsolete || !NeedsTranslation(entry, pluralCount))
            {
                continue;
            }

            var isFuzzy = DeltaHash.IsEffectivelyFuzzy(entry);
            var words = WordDiff.CountWords(entry.Id) + (entry.IdPlural is null ? 0 : WordDiff.CountWords(entry.IdPlural));
            if (isFuzzy)
            {
                fuzzy++;
                fuzzyWords += words;
            }
            else
            {
                untranslated++;
                newWords += words;
            }

            var hash = DeltaHash.Compute(entry);
            var copy = entry.Clone();
            copy.ExtractedComments.Add(BaseMarker + " " + hash);
            if (isFuzzy && entry.PreviousId != null)
            {
                AddDiff(copy, "msgctxt", entry.PreviousContext, entry.Context);
                AddDiff(copy, "msgid", entry.PreviousId, entry.Id);
                AddDiff(copy, "msgid_plural", entry.PreviousIdPlural, entry.IdPlural);
            }

            delta.Entries.Add(copy);
            entries.Add(new DeltaManifestEntry(entry.Context, entry.Id, entry.IdPlural, hash, entry.Translations.ToArray(), isFuzzy));
        }

        if (entries.Count == 0)
        {
            return null;
        }

        var deltaHeader = delta.HeaderFields;
        var language = header.Get("Language");
        var potCreationDate = header.Get("POT-Creation-Date");
        var id = DeltaManifest.ComputeId(language, pluralForms, potCreationDate, entries);
        deltaHeader.Set(DeltaOfField, language ?? string.Empty);
        deltaHeader.Set(DeltaBaseField, potCreationDate ?? string.Empty);
        deltaHeader.Set(DeltaIdField, id);
        var manifest = new DeltaManifest(manifestPo, language, pluralForms, pluralCount, potCreationDate, entries, id);
        return new DeltaExport(delta, manifest, untranslated, fuzzy, newWords, fuzzyWords);
    }

    /// <summary>
    /// Gets a value indicating whether an entry goes into a delta: fuzzy, a form empty, or a plural with another form count than
    /// nplurals.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <param name="pluralCount">nplurals of the .po.</param>
    /// <returns><see langword="true"/> when the entry needs a translator.</returns>
    public static bool NeedsTranslation(PoEntry entry, int pluralCount)
    {
        return DeltaHash.IsEffectivelyFuzzy(entry) || !entry.IsTranslated || (entry.IsPlural && entry.Translations.Count != pluralCount);
    }

    /// <summary>
    /// Gets the base hash an entry of a delta carries in its <c>#. sgx-base:</c> comment.
    /// </summary>
    /// <param name="entry">The delta entry.</param>
    /// <returns>The hash, or <see langword="null"/> when the comment is missing (a tool stripped it).</returns>
    public static string? GetBaseComment(PoEntry entry)
    {
        foreach (var comment in entry.ExtractedComments)
        {
            if (comment.StartsWith(BaseMarker, StringComparison.Ordinal))
            {
                return comment.Substring(BaseMarker.Length).Trim();
            }
        }

        return null;
    }

    private static void AddDiff(PoEntry copy, string field, string? before, string? after)
    {
        if (string.Equals(before, after, StringComparison.Ordinal))
        {
            return;
        }

        copy.ExtractedComments.Add(DiffMarker + " " + field + " " + WordDiff.Compute(before ?? string.Empty, after ?? string.Empty));
    }
}
