// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogSet.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;

/// <summary>
/// The catalogs that the sources of one domain provide for one culture name, newest source first.
/// </summary>
internal sealed class CatalogSet
{
    public CatalogSet(Catalog[] catalogs)
    {
        this.Catalogs = catalogs;
    }

    /// <summary>
    /// Gets the set of a culture that no source has a catalog for.
    /// </summary>
    public static CatalogSet Empty { get; } = new CatalogSet(Array.Empty<Catalog>());

    public Catalog[] Catalogs { get; }
}
