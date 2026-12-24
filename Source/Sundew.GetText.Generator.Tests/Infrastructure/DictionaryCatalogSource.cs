// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DictionaryCatalogSource.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests.Infrastructure;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

/// <summary>
/// A catalog source with translations given in code, per culture name.
/// </summary>
public sealed class DictionaryCatalogSource : ICatalogSource
{
    private readonly ConcurrentDictionary<string, Dictionary<string, string[]>> cultures = new(StringComparer.OrdinalIgnoreCase);
    private int loadCount;

    /// <summary>
    /// Gets the number of catalogs loaded from this source.
    /// </summary>
    public int LoadCount => Volatile.Read(ref this.loadCount);

    /// <summary>
    /// Gets or sets an exception that <see cref="TryLoad"/> and <see cref="GetCultureNames"/> throw, to simulate a broken catalog.
    /// </summary>
    public Exception? Failure { get; set; }

    /// <summary>
    /// Adds a translation.
    /// </summary>
    /// <param name="cultureName">The culture name.</param>
    /// <param name="text">The msgid.</param>
    /// <param name="translations">The translations, one per plural form.</param>
    /// <returns>This source.</returns>
    public DictionaryCatalogSource Add(string cultureName, string text, params string[] translations)
    {
        this.cultures.GetOrAdd(cultureName, _ => new Dictionary<string, string[]>())[text] = translations;
        return this;
    }

    /// <summary>
    /// Adds a translation in a context.
    /// </summary>
    /// <param name="cultureName">The culture name.</param>
    /// <param name="context">The msgctxt.</param>
    /// <param name="text">The msgid.</param>
    /// <param name="translations">The translations, one per plural form.</param>
    /// <returns>This source.</returns>
    public DictionaryCatalogSource AddParticular(string cultureName, string context, string text, params string[] translations)
    {
        return this.Add(cultureName, context + Catalog.CONTEXTGLUE + text, translations);
    }

    /// <inheritdoc/>
    public Catalog? TryLoad(string domain, string cultureName)
    {
        if (this.Failure != null)
        {
            throw this.Failure;
        }

        if (!this.cultures.TryGetValue(cultureName, out var entries))
        {
            return null;
        }

        Interlocked.Increment(ref this.loadCount);
        var catalog = new Catalog(CultureInfo.GetCultureInfo(cultureName));
        foreach (var entry in entries)
        {
            catalog.Translations.Add(entry.Key, entry.Value);
        }

        return catalog;
    }

    /// <inheritdoc/>
    public IReadOnlyCollection<string> GetCultureNames(string domain)
    {
        return this.Failure is null ? new List<string>(this.cultures.Keys) : throw this.Failure;
    }
}
