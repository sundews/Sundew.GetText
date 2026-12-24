// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CultureListBuilder.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// Collects the cultures an application can be switched to: those that catalogs exist for and the languages the msgids are written in.
/// </summary>
internal sealed class CultureListBuilder
{
    private readonly Dictionary<string, CultureInfo> cultures = new Dictionary<string, CultureInfo>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, CultureInfo> sourceLanguages = new Dictionary<string, CultureInfo>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the list without cultures.
    /// </summary>
    public static IReadOnlyList<CultureInfo> Empty { get; } = Array.AsReadOnly(Array.Empty<CultureInfo>());

    /// <summary>
    /// Adds the cultures that catalogs exist for.
    /// </summary>
    /// <param name="names">The culture names; those that .NET has no culture for are left out.</param>
    public void AddCatalogs(IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            Add(this.cultures, name);
        }
    }

    /// <summary>
    /// Adds the language of the msgids of a domain.
    /// </summary>
    /// <param name="name">The culture name, or <see langword="null"/> when it is not known.</param>
    public void AddSourceLanguage(string? name)
    {
        if (name != null)
        {
            Add(this.sourceLanguages, name);
        }
    }

    /// <summary>
    /// Creates the list, sorted by name. A source language is left out when the list has a culture it falls back to: with a catalog for en, or a
    /// library written in en, en-US would only be English a second time.
    /// </summary>
    /// <returns>The list, which cannot be changed.</returns>
    public IReadOnlyList<CultureInfo> Build()
    {
        var chains = new List<string[]>(this.sourceLanguages.Count);
        foreach (var language in this.sourceLanguages.Values)
        {
            chains.Add(CultureNames.For(language));
        }

        // The shortest chain first, so that en is in the list before en-US is considered.
        chains.Sort(static (left, right) => left.Length != right.Length ? left.Length.CompareTo(right.Length) : string.CompareOrdinal(left[0], right[0]));
        foreach (var chain in chains)
        {
            if (!Array.Exists(chain, this.cultures.ContainsKey))
            {
                this.cultures.Add(chain[0], this.sourceLanguages[chain[0]]);
            }
        }

        if (this.cultures.Count == 0)
        {
            return Empty;
        }

        var list = new CultureInfo[this.cultures.Count];
        this.cultures.Values.CopyTo(list, 0);
        Array.Sort(list, static (left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));
        return Array.AsReadOnly(list);
    }

    private static void Add(Dictionary<string, CultureInfo> cultures, string? name)
    {
        // A source written by an application may return anything.
        var cultureName = name?.Replace('_', '-');
        if (string.IsNullOrEmpty(cultureName) || cultures.ContainsKey(cultureName))
        {
            return;
        }

        var culture = KnownCultures.TryGet(cultureName);
        if (culture != null)
        {
            cultures.Add(culture.Name, culture);
        }
    }
}
