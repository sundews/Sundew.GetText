// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MergePostProcessor.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Gettext;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Sundew.GetText.Extractor.Po;

/// <summary>
/// What <c>sgx update</c> does to msgmerge's output, only to the fuzzy guesses msgmerge made in this run (entries whose key the
/// .po did not have, active or obsolete, before the merge), so fuzzy entries a translator already saw are never touched:
/// <list type="bullet">
/// <item>the length-ratio guard: a guess whose old and new msgids differ too much in length loses its guessed translation (no
/// msgstr, no fuzzy flag, no <c>#|</c>), and the old entry it was guessed from is kept as <c>#~</c> as msgmerge keeps removed entries;</item>
/// <item>a placeholder-only rename (<c>{user} was removed</c> to <c>{file} was removed</c>) rewrites the names in the msgstr and stays
/// fuzzy.</item>
/// </list>
/// Both results are fixed points of msgmerge, so the next update changes nothing.
/// </summary>
internal static class MergePostProcessor
{
    /// <summary>
    /// The smallest length ratio (shorter / longer msgid, in text elements) a fuzzy guess keeps its translation with.
    /// </summary>
    public const double MinimumLengthRatio = 0.5;

    /// <summary>
    /// Post-processes a merged .po in place.
    /// </summary>
    /// <param name="before">The .po before the merge.</param>
    /// <param name="merged">msgmerge's output, changed in place.</param>
    /// <returns>What was changed.</returns>
    public static MergeChanges Process(PoFile before, PoFile merged)
    {
        var beforeKeys = new HashSet<PoKey>(before.Entries.Select(x => x.Key));
        var guarded = 0;
        var renamed = 0;
        var sources = new List<PoKey>();
        foreach (var entry in merged.Entries)
        {
            if (entry.IsObsolete || !entry.IsFuzzy || entry.PreviousId is null || beforeKeys.Contains(entry.Key))
            {
                continue;
            }

            if (GetLengthRatio(entry) < MinimumLengthRatio)
            {
                sources.Add(new PoKey(entry.PreviousContext, entry.PreviousId));
                ClearGuess(entry);
                guarded++;
                continue;
            }

            if (TryRenamePlaceholders(entry))
            {
                renamed++;
            }
        }

        var restored = RestoreSources(before, merged, sources);
        return new MergeChanges(guarded, renamed, restored);
    }

    /// <summary>
    /// Gets the length ratio of a fuzzy guess: shorter / longer of the previous and the new msgid in text elements, and the smaller of that
    /// and the msgid_plural ratio when both have one.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The ratio, 1 for equal lengths.</returns>
    public static double GetLengthRatio(PoEntry entry)
    {
        var ratio = GetLengthRatio(entry.PreviousId ?? string.Empty, entry.Id);
        if (entry.PreviousIdPlural != null && entry.IdPlural != null)
        {
            ratio = Math.Min(ratio, GetLengthRatio(entry.PreviousIdPlural, entry.IdPlural));
        }

        return ratio;
    }

    /// <summary>
    /// Rewrites the placeholder names of a fuzzy guess's msgstr when its previous msgid differs from the new one only by renamed holes:
    /// the names that disappeared map, in order of first appearance, to the names that appeared, and the previous texts with the map
    /// applied must equal the new ones (both texts of a plural). Swaps, a changed hole count and other text changes are not renamed.
    /// </summary>
    /// <param name="entry">The entry, which stays fuzzy and keeps <c>#|</c>.</param>
    /// <returns><see langword="true"/> when a msgstr was rewritten.</returns>
    public static bool TryRenamePlaceholders(PoEntry entry)
    {
        if (entry.PreviousId is null || !entry.Flags.Contains(PoFlags.PythonBraceFormat) || (entry.PreviousIdPlural is null) != (entry.IdPlural is null))
        {
            return false;
        }

        var oldNames = GetNames(entry.PreviousId, entry.PreviousIdPlural);
        var newNames = GetNames(entry.Id, entry.IdPlural);
        if (oldNames is null || newNames is null)
        {
            return false;
        }

        var disappeared = oldNames.Where(x => !newNames.Contains(x, StringComparer.Ordinal)).ToList();
        var appeared = newNames.Where(x => !oldNames.Contains(x, StringComparer.Ordinal)).ToList();
        if (disappeared.Count == 0 || disappeared.Count != appeared.Count)
        {
            return false;
        }

        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < disappeared.Count; index++)
        {
            map.Add(disappeared[index], appeared[index]);
        }

        if (BraceNames.Rename(entry.PreviousId, map) != entry.Id
            || (entry.PreviousIdPlural != null && BraceNames.Rename(entry.PreviousIdPlural, map) != entry.IdPlural))
        {
            return false;
        }

        var translations = new List<string>();
        foreach (var translation in entry.Translations)
        {
            var renamedTranslation = BraceNames.Rename(translation, map);
            if (renamedTranslation is null)
            {
                return false;
            }

            translations.Add(renamedTranslation);
        }

        if (translations.SequenceEqual(entry.Translations, StringComparer.Ordinal))
        {
            return false;
        }

        entry.Translations.Clear();
        entry.Translations.AddRange(translations);
        return true;
    }

    private static double GetLengthRatio(string previous, string current)
    {
        var previousLength = new StringInfo(previous).LengthInTextElements;
        var currentLength = new StringInfo(current).LengthInTextElements;
        var longer = Math.Max(previousLength, currentLength);
        return longer == 0 ? 1 : (double)Math.Min(previousLength, currentLength) / longer;
    }

    private static List<string>? GetNames(string text, string? plural)
    {
        var names = BraceNames.GetNames(text);
        if (names is null || plural is null)
        {
            return names;
        }

        var pluralNames = BraceNames.GetNames(plural);
        if (pluralNames is null)
        {
            return null;
        }

        foreach (var name in pluralNames)
        {
            if (!names.Contains(name, StringComparer.Ordinal))
            {
                names.Add(name);
            }
        }

        return names;
    }

    private static void ClearGuess(PoEntry entry)
    {
        for (var index = 0; index < entry.Translations.Count; index++)
        {
            entry.Translations[index] = string.Empty;
        }

        entry.SetFuzzy(false);
        entry.PreviousContext = null;
        entry.PreviousId = null;
        entry.PreviousIdPlural = null;
    }

    /// <summary>
    /// msgmerge drops an entry it used for a fuzzy guess instead of keeping it as <c>#~</c>; when the guard removed the guess, the entry is
    /// put back as msgmerge writes removed entries (translator comments, flags and translations kept, <c>#.</c> and <c>#:</c> dropped), in
    /// the order of the .po before the merge, so the removed translation is not lost.
    /// </summary>
    private static int RestoreSources(PoFile before, PoFile merged, List<PoKey> sources)
    {
        var restored = 0;
        var beforeOrder = new Dictionary<PoKey, int>();
        for (var index = 0; index < before.Entries.Count; index++)
        {
            beforeOrder.TryAdd(before.Entries[index].Key, index);
        }

        var mergedKeys = new HashSet<PoKey>(merged.Entries.Select(x => x.Key));
        foreach (var key in sources.Distinct())
        {
            // The guess may also come from an entry that was obsolete already.
            var source = before.Find(key) ?? before.Entries.FirstOrDefault(x => x.Key == key);
            if (source is null || mergedKeys.Contains(key) || source.Translations.Count == 0 || source.Translations[0].Length == 0)
            {
                continue;
            }

            var obsolete = source.Clone();
            obsolete.IsObsolete = true;
            obsolete.ExtractedComments.Clear();
            obsolete.References.Clear();
            obsolete.Line = 0;
            var order = beforeOrder[key];
            var position = merged.Entries.FindIndex(x => x.IsObsolete && beforeOrder.TryGetValue(x.Key, out var other) && other > order);
            if (position < 0)
            {
                merged.Entries.Add(obsolete);
            }
            else
            {
                merged.Entries.Insert(position, obsolete);
            }

            mergedKeys.Add(key);
            restored++;
        }

        return restored;
    }
}
