// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogDomainPattern.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

/// <summary>
/// Determines the pattern to be used when trying to load a catalog.
/// </summary>
public enum CatalogDomainPattern
{
    /// <summary>
    /// Catalog domain is derived from Assembly name, so the catalog name should be same as assembly file name
    /// ie. for Sundew.GetText.dll the catalog would be loaded from Sundew.GetText.mo.
    /// </summary>
    AssemblyName,

    /// <summary>
    /// Catalog domain name is a constant value, such as 'message', so it will load a catalog 'messages.mo'
    /// Only a single catalog is supported!
    /// </summary>
    Static,

    /// <summary>
    /// Catalog domain name is build from given pattern.
    /// Valid pattern arguments are
    /// {AssemblyName}
    /// {CultureName} (in CultureInfo.Name format "languagecode2-country/regioncode2").
    /// </summary>
    FormatPattern,
}
