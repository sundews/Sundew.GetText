// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TemplateComparison.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Stats;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Sundew.GetText.Extractor.Po;

/// <summary>
/// Whether a .po is out of step with its .pot, that is, whether <c>sgx update</c> would change it (UNCONFIRMED U43): the active keys and
/// their order, msgid_plural, the flags msgmerge takes from the template (all but <c>fuzzy</c>), <c>#.</c>, <c>#:</c> and
/// POT-Creation-Date.
/// </summary>
internal static class TemplateComparison
{
    private const int MaximumExamples = 3;

    /// <summary>
    /// Compares a .po with its template.
    /// </summary>
    /// <param name="po">The .po.</param>
    /// <param name="pot">The template.</param>
    /// <returns>The reasons the .po is out of step; empty when it is in step.</returns>
    public static List<string> GetDifferences(PoFile po, PoFile pot)
    {
        var reasons = new List<string>();
        var potDate = pot.HeaderFields.Get("POT-Creation-Date");
        var poDate = po.HeaderFields.Get("POT-Creation-Date");
        if (!string.Equals(potDate, poDate, StringComparison.Ordinal))
        {
            reasons.Add("POT-Creation-Date is " + (poDate ?? "missing") + ", the template's is " + (potDate ?? "missing"));
        }

        var potEntries = pot.Entries.Where(x => !x.IsObsolete).ToList();
        var poEntries = new Dictionary<PoKey, PoEntry>();
        foreach (var entry in po.Entries.Where(x => !x.IsObsolete))
        {
            poEntries.TryAdd(entry.Key, entry);
        }

        var potKeys = new HashSet<PoKey>(potEntries.Select(x => x.Key));
        AddReason(reasons, "missing", potEntries.Where(x => !poEntries.ContainsKey(x.Key)).Select(x => x.Key));
        AddReason(reasons, "not in the template", poEntries.Keys.Where(x => !potKeys.Contains(x)));
        var common = potEntries.Where(x => poEntries.ContainsKey(x.Key)).ToList();
        var poOrder = po.Entries.Where(x => !x.IsObsolete && potKeys.Contains(x.Key)).Select(x => x.Key).ToList();
        if (!poOrder.SequenceEqual(common.Select(x => x.Key)))
        {
            reasons.Add("the entries are not in the template's order");
        }

        AddReason(reasons, "msgid_plural differs", common.Where(x => !string.Equals(x.IdPlural, poEntries[x.Key].IdPlural, StringComparison.Ordinal)).Select(x => x.Key));
        AddReason(reasons, "flags differ", common.Where(x => !GetTemplateFlags(x).SequenceEqual(GetTemplateFlags(poEntries[x.Key]), StringComparer.Ordinal)).Select(x => x.Key));
        AddReason(reasons, "#. comments differ", common.Where(x => !x.ExtractedComments.SequenceEqual(poEntries[x.Key].ExtractedComments, StringComparer.Ordinal)).Select(x => x.Key));
        AddReason(reasons, "#: references differ", common.Where(x => !x.References.SequenceEqual(poEntries[x.Key].References, StringComparer.Ordinal)).Select(x => x.Key));
        return reasons;
    }

    private static List<string> GetTemplateFlags(PoEntry entry)
    {
        var flags = PoFlags.Normalize(entry.Flags, true);
        flags.Remove(PoEntry.FuzzyFlag);
        return flags;
    }

    private static void AddReason(List<string> reasons, string what, IEnumerable<PoKey> keys)
    {
        var list = keys.ToList();
        if (list.Count == 0)
        {
            return;
        }

        var examples = string.Join(", ", list.Take(MaximumExamples).Select(x => "'" + x + "'"));
        reasons.Add(list.Count.ToString(CultureInfo.InvariantCulture) + " " + what + " (" + examples + (list.Count > MaximumExamples ? ", ..." : string.Empty) + ")");
    }
}
