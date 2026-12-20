// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogCulture.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Globalization;

/// <summary>
/// Creates the culture a loaded catalog is tagged with.
/// </summary>
internal static class CatalogCulture
{
    /// <summary>
    /// Gets the culture with the specified name, or the invariant culture when the name is not known, as for every name but the
    /// invariant one under InvariantGlobalization with predefined cultures only.
    /// </summary>
    /// <param name="cultureName">The culture name.</param>
    /// <returns>The culture.</returns>
    public static CultureInfo Get(string cultureName)
    {
        try
        {
            return CultureInfo.GetCultureInfo(cultureName);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }
}
