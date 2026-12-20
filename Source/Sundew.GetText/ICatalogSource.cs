// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ICatalogSource.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

/// <summary>
/// Provides the catalogs of a domain, one culture name at a time. Register a source with
/// <see cref="LocalizationManager.RegisterCatalogs(string, ICatalogSource)"/>.
/// </summary>
/// <remarks>
/// A source answers for exactly the culture name it is given; the <see cref="LocalizationManager"/> owns the fallback from fr-CA to fr to the msgid.
/// Implement <see cref="object.Equals(object)"/> so that registering an equal source again changes nothing.
/// </remarks>
public interface ICatalogSource
{
    /// <summary>
    /// Loads the catalog of a domain for one culture name.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="cultureName">The culture name, such as fr-CA or fr.</param>
    /// <returns>The catalog, or <see langword="null"/> when the source has none for the culture.</returns>
    Catalog? TryLoad(string domain, string cultureName);
}
