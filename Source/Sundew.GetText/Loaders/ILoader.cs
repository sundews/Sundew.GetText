// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ILoader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Loaders;

/// <summary>
/// Represents an abstract loader that loads required data to the catalog.
/// </summary>
public interface ILoader
{
    /// <summary>
    /// Loads translations to the specified catalog using catalog's culture info.
    /// </summary>
    /// <param name="catalog">A catalog instance to load translations to.</param>
    void Load(Catalog catalog);
}