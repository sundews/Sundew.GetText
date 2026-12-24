// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogMode.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

/// <summary>
/// The form in which the catalogs of an application are used, from <see cref="LocalizationManager.CatalogMode"/>. The values are ordered: a higher
/// one is closer to the .po files that translators edit.
/// </summary>
public enum CatalogMode
{
    /// <summary>The catalogs are compiled .mo files, as in every normal build.</summary>
    Compiled = 0,

    /// <summary>At least one catalog is a .po file, embedded in an assembly or in a folder, and read as it is. It does not follow changes of the file.</summary>
    Po,

    /// <summary>At least one assembly reads its catalogs from the .po files it was built from and follows them: saving one changes the texts at once.</summary>
    LivePo,
}
