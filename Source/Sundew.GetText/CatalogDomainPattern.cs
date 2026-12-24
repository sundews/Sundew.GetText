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
    /// The domain is the assembly name: for MyApp.dll the catalog is MyApp.mo.
    /// </summary>
    AssemblyName,

    /// <summary>
    /// The domain is the fixed name given to <see cref="CatalogManager.SetCatalogDomainPattern"/>, such as messages for messages.mo; every
    /// assembly uses that catalog.
    /// </summary>
    Static,

    /// <summary>
    /// The domain is built from the pattern given to <see cref="CatalogManager.SetCatalogDomainPattern"/>, which may contain {AssemblyName},
    /// {CultureName} (<see cref="System.Globalization.CultureInfo.CurrentCulture"/>'s name, such as fr-CA) and {UICultureName}
    /// (<see cref="System.Globalization.CultureInfo.CurrentUICulture"/>'s name; <see cref="CatalogManager{T}"/> leaves it as written).
    /// </summary>
    FormatPattern,
}
