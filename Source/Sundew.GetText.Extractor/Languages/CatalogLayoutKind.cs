// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogLayoutKind.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Languages;

/// <summary>
/// Where the .po files of a template are.
/// </summary>
internal enum CatalogLayoutKind
{
    /// <summary><c>&lt;culture&gt;.po</c> beside the .pot.</summary>
    Beside,

    /// <summary><c>&lt;culture&gt;/&lt;Domain&gt;.po</c>.</summary>
    Folder,

    /// <summary><c>&lt;culture&gt;/LC_MESSAGES/&lt;Domain&gt;.po</c>.</summary>
    Messages,
}
