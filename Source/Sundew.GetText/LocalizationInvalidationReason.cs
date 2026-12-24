// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationInvalidationReason.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

/// <summary>
/// Why the texts of a <see cref="LocalizationManager"/> may have changed.
/// </summary>
public enum LocalizationInvalidationReason
{
    /// <summary>The culture changed; every domain is affected.</summary>
    CultureChanged,

    /// <summary>
    /// The catalogs of domains that have been looked up changed: a source was registered or removed, or a .po file that is followed was
    /// saved; the culture is the same.
    /// </summary>
    CatalogsChanged,
}
