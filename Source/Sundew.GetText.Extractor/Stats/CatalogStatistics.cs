// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogStatistics.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Stats;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Sundew.GetText.Extractor.Po;

/// <summary>
/// The counts of a .po, from sgx's own reader (section 10).
/// </summary>
/// <param name="Language">The <c>Language</c> header, or <see langword="null"/>.</param>
/// <param name="PluralCount">The nplurals of the <c>Plural-Forms</c> header; 2, gettext's default, when it has none.</param>
/// <param name="Total">The active entries (the header not counted).</param>
/// <param name="Translated">The entries that are not fuzzy and have every form filled (nplurals forms for a plural).</param>
/// <param name="Fuzzy">The fuzzy entries with a translation.</param>
/// <param name="Untranslated">The other active entries: empty, or plurals with some forms empty.</param>
/// <param name="Obsolete">The obsolete (<c>#~</c>) entries.</param>
/// <param name="Problems">The plural entries whose form count differs from nplurals, or whose forms are partly filled.</param>
internal sealed record CatalogStatistics(string? Language, int PluralCount, int Total, int Translated, int Fuzzy, int Untranslated, int Obsolete, IReadOnlyList<string> Problems)
{
    private static readonly Regex NPlurals = new Regex("nplurals\\s*=\\s*(?<count>[0-9]+)", RegexOptions.CultureInvariant);

    /// <summary>
    /// Gets the translated share in whole percent, rounded down so that 100 means complete; 100 for an empty catalog.
    /// </summary>
    public int Percent => this.Total == 0 ? 100 : (int)Math.Floor(this.Translated * 100.0 / this.Total);

    /// <summary>
    /// Counts a .po.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <returns>The counts.</returns>
    public static CatalogStatistics Compute(PoFile file)
    {
        var header = file.HeaderFields;
        var pluralCount = GetPluralCount(header.Get("Plural-Forms"));
        var total = 0;
        var translated = 0;
        var fuzzy = 0;
        var obsolete = 0;
        var problems = new List<string>();
        foreach (var entry in file.Entries)
        {
            if (entry.IsObsolete)
            {
                obsolete++;
                continue;
            }

            total++;
            var hasFirst = entry.Translations.Count > 0 && entry.Translations[0].Length > 0;
            if (entry.IsPlural)
            {
                var filled = entry.Translations.FindAll(x => x.Length > 0).Count;
                if (entry.Translations.Count != pluralCount && filled > 0)
                {
                    problems.Add(Describe(entry) + ": " + entry.Translations.Count.ToString(CultureInfo.InvariantCulture) + " plural forms, nplurals is " + pluralCount.ToString(CultureInfo.InvariantCulture));
                }
                else if (filled > 0 && filled < entry.Translations.Count)
                {
                    problems.Add(Describe(entry) + ": " + (entry.Translations.Count - filled).ToString(CultureInfo.InvariantCulture) + " of " + entry.Translations.Count.ToString(CultureInfo.InvariantCulture) + " plural forms are empty");
                }
            }

            if (entry.IsFuzzy && hasFirst)
            {
                fuzzy++;
            }
            else if (entry.IsTranslated && (!entry.IsPlural || entry.Translations.Count == pluralCount))
            {
                translated++;
            }
        }

        return new CatalogStatistics(header.Get("Language"), pluralCount, total, translated, fuzzy, total - translated - fuzzy, obsolete, problems);
    }

    /// <summary>
    /// Reads nplurals from a <c>Plural-Forms</c> header.
    /// </summary>
    /// <param name="pluralForms">The header value, or <see langword="null"/>.</param>
    /// <returns>nplurals; 2 when the header is missing or has none.</returns>
    public static int GetPluralCount(string? pluralForms)
    {
        var match = pluralForms is null ? Match.Empty : NPlurals.Match(pluralForms);
        return match.Success && int.TryParse(match.Groups["count"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var count) && count > 0 ? count : 2;
    }

    /// <summary>
    /// Describes an entry for a message: its line and key.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The description.</returns>
    public static string Describe(PoEntry entry)
    {
        return "line " + entry.Line.ToString(CultureInfo.InvariantCulture) + " '" + entry.Key + "'";
    }
}
