// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogResources.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;

/// <summary>
/// The names of embedded catalogs and how they are matched with a domain and a culture.
/// </summary>
internal static class CatalogResources
{
    /// <summary>
    /// The prefix of the resource names of embedded catalogs; the rest is the path of the catalog.
    /// </summary>
    public const string Prefix = "Sundew.GetText.Catalogs/";

    /// <summary>
    /// The name of the resource that says where the .po files of the embedded catalogs lie on the machine that built the assembly
    /// (see <see cref="CatalogLocations"/>).
    /// </summary>
    public const string LocationsName = "Sundew.GetText.CatalogSources";

    /// <summary>The extension of a compiled catalog.</summary>
    public const string MoExtension = ".mo";

    /// <summary>The extension of a catalog source.</summary>
    public const string PoExtension = ".po";

    /// <summary>The folder between culture and domain in the GNU layout.</summary>
    public const string MessagesFolder = "LC_MESSAGES";

    /// <summary>
    /// Determines whether a resource name or path is that of a .po file.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns><see langword="true"/> for a .po file; otherwise, <see langword="false"/>.</returns>
    public static bool IsPo(string name)
    {
        return name.EndsWith(PoExtension, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gets the spellings of a culture name in paths: fr-CA, then fr_CA.
    /// </summary>
    /// <param name="cultureName">The culture name.</param>
    /// <returns>The spellings.</returns>
    public static IEnumerable<string> GetSpellings(string cultureName)
    {
        yield return cultureName;
        var underscored = cultureName.Replace('-', '_');
        if (!string.Equals(underscored, cultureName, StringComparison.Ordinal))
        {
            yield return underscored;
        }
    }

    /// <summary>
    /// Finds the catalog of a domain and a culture: <c>.../c/&lt;domain&gt;</c>, <c>.../c/LC_MESSAGES/&lt;domain&gt;</c>, then <c>.../c</c>,
    /// and at each of these places the .po before the .mo.
    /// </summary>
    /// <param name="names">The resource names.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="cultureName">The culture name.</param>
    /// <param name="warnings">Receives a message for each two names that match equally well.</param>
    /// <returns>The name, or <see langword="null"/>.</returns>
    public static string? Find(IReadOnlyCollection<string> names, string domain, string cultureName, List<string> warnings)
    {
        if (names.Count == 0)
        {
            return null;
        }

        foreach (var spelling in GetSpellings(cultureName))
        {
            var found = FindAt(names, "/" + spelling + "/" + domain, warnings)
                ?? FindAt(names, "/" + spelling + "/" + MessagesFolder + "/" + domain, warnings)
                ?? FindAt(names, "/" + spelling, warnings);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>
    /// Gets the names of the cultures that <see cref="Find"/> finds a catalog of a domain for.
    /// </summary>
    /// <param name="names">The resource names.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="hasPo">Whether one of the catalogs is a .po.</param>
    /// <returns>The culture names, sorted, each once.</returns>
    public static IReadOnlyCollection<string> GetCultureNames(IReadOnlyCollection<string> names, string domain, out bool hasPo)
    {
        var cultureNames = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        hasPo = false;
        foreach (var name in names)
        {
            var isPo = IsPo(name);
            if (!isPo && !name.EndsWith(MoExtension, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // Both extensions have the same length.
            var segments = name.Substring(0, name.Length - PoExtension.Length).Split('/');
            var last = segments.Length - 1;
            if (last > 0)
            {
                hasPo |= AddCultureName(cultureNames, segments[last]) && isPo;
            }

            if (!string.Equals(segments[last], domain, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (last > 1)
            {
                hasPo |= AddCultureName(cultureNames, segments[last - 1]) && isPo;
            }

            if (last > 2 && string.Equals(segments[last - 1], MessagesFolder, StringComparison.OrdinalIgnoreCase))
            {
                hasPo |= AddCultureName(cultureNames, segments[last - 2]) && isPo;
            }
        }

        return cultureNames;
    }

    private static bool AddCultureName(SortedSet<string> cultureNames, string segment)
    {
        var cultureName = KnownCultures.GetName(segment);
        if (cultureName is null)
        {
            return false;
        }

        cultureNames.Add(cultureName);
        return true;
    }

    private static string? FindAt(IReadOnlyCollection<string> names, string place, List<string> warnings)
    {
        return FindShortest(names, place + PoExtension, warnings) ?? FindShortest(names, place + MoExtension, warnings);
    }

    private static string? FindShortest(IReadOnlyCollection<string> names, string suffix, List<string> warnings)
    {
        string? found = null;
        foreach (var name in names)
        {
            if (!name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (found is null)
            {
                found = name;
                continue;
            }

            warnings.Add($"Sundew.GetText: the embedded catalogs '{found}' and '{name}' both match '{suffix}'; the shorter one is used.");
            if (name.Length < found.Length)
            {
                found = name;
            }
        }

        return found;
    }
}
