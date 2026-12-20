// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogManager{T}.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;

/// <summary>
/// A <see cref="CatalogManager"/> that derives the catalog domain from the assembly that declares <typeparamref name="T"/>
/// instead of the calling assembly, which also works under NativeAOT.
/// </summary>
/// <typeparam name="T">An enum type declared in the assembly whose catalog is used.</typeparam>
public class CatalogManager<T> : CatalogManager
    where T : Enum
{
    /// <summary>
    /// Gets the catalog for the assembly that declares <typeparamref name="T"/> and the current UI culture.
    /// The catalog is loaded on first access and cached per culture and domain.
    /// An empty catalog is returned when no domain can be determined.
    /// </summary>
    public static new Catalog Catalog => GetCatalogForDomain(ResolveDomain(typeof(T).Assembly, false));
}
