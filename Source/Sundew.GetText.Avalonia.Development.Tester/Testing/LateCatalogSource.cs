// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LateCatalogSource.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.Testing;

using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// The Danish catalog of the domain Sundew.GetText.Avalonia.Development.Tester.Late, registered while texts of that domain are shown (R2).
/// </summary>
public sealed class LateCatalogSource : ICatalogSource
{
    public const string Domain = "Sundew.GetText.Avalonia.Development.Tester.Late";

    public Catalog? TryLoad(string domain, string cultureName)
    {
        if (!string.Equals(cultureName, "da", StringComparison.OrdinalIgnoreCase) && !cultureName.StartsWith("da-", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var catalog = new Catalog(CultureInfo.GetCultureInfo("da"));
        catalog.Translations.Add("Late text", new[] { "Sen tekst" });
        catalog.Translations.Add("{UserName} is late", new[] { "{UserName} er sent på den" });
        return catalog;
    }

    public IReadOnlyCollection<string> GetCultureNames(string domain) => new[] { "da" };
}
