// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogFiller.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Loaders;

using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Sundew.GetText.Plural;

/// <summary>
/// Fills a <see cref="Catalog"/> from a parsed file, the same way for every file format.
/// </summary>
internal static class CatalogFiller
{
    /// <summary>
    /// Adds the translations to the catalog, takes its culture from the Language header and creates its plural rule.
    /// </summary>
    /// <param name="catalog">The catalog; translations it already has are kept.</param>
    /// <param name="parsedCatalog">The content of the file.</param>
    /// <param name="pluralRuleGenerator">The generator that creates the plural rule for a catalog without a valid Plural-Forms header.</param>
    public static void Fill(Catalog catalog, ParsedCatalog parsedCatalog, IPluralRuleGenerator pluralRuleGenerator)
    {
        foreach (KeyValuePair<string, string[]> translation in parsedCatalog.Translations)
        {
            if (!catalog.Translations.ContainsKey(translation.Key))
            {
                catalog.Translations.Add(translation.Key, translation.Value);
            }
            else
            {
#if DEBUG
                Trace.WriteLine($"Duplicate Translation Key: \"{translation.Key}\".", "GetText");
#endif
            }
        }

        if (parsedCatalog.Headers.TryGetValue("Language", out string? language))
        {
            try
            {
                CultureInfo cultureInfo = new CultureInfo(language);
                if (!cultureInfo.Equals(catalog.CultureInfo))
                {
#if DEBUG
                    Trace.WriteLine($"Updating catalog's CultureInfo from {catalog.CultureInfo.Name} to {language} from file.", "GetText");
#endif
                    catalog.UpdateCultureInfo(cultureInfo);
                }
            }
            catch (CultureNotFoundException)
            {
#if DEBUG
                Trace.WriteLine($"Could not create CultureInfo from language code {language}.", "GetText");
#endif
            }
        }

        parsedCatalog.Headers.TryGetValue("Plural-Forms", out string? pluralForms);
        catalog.PluralRule = CreatePluralRule(pluralForms, catalog.CultureInfo, pluralRuleGenerator);
    }

    /// <summary>
    /// Creates the plural rule of a catalog: the rule of its Plural-Forms header, or the rule the generator creates for the culture
    /// when the catalog has no header or the header is malformed.
    /// </summary>
    private static IPluralRule CreatePluralRule(string? pluralForms, CultureInfo cultureInfo, IPluralRuleGenerator pluralRuleGenerator)
    {
        if (string.IsNullOrWhiteSpace(pluralForms))
        {
            return pluralRuleGenerator.CreateRule(cultureInfo);
        }

        // The header is always read, so the plural forms do not depend on culture data (NativeAOT, InvariantGlobalization).
        if (PluralForms.TryParse(pluralForms, out var parsedPluralForms))
        {
            return parsedPluralForms.CreateRule();
        }

        Trace.TraceWarning("GetText: the Plural-Forms header \"{0}\" is malformed; the plural rule of the culture \"{1}\" is used instead.", pluralForms, cultureInfo.Name);
        return pluralRuleGenerator.CreateRule(cultureInfo);
    }
}
