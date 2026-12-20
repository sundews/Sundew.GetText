// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtensionKind.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Resolution;

/// <summary>
/// What a markup extension usage is to the generator.
/// </summary>
internal enum ExtensionKind
{
    /// <summary>Not {sgt:Localize} or {sgt:Plural}.</summary>
    None,

    /// <summary>{sgt:Localize} or a type derived from it.</summary>
    Localize,

    /// <summary>{sgt:Plural} or a type derived from it.</summary>
    Plural,
}
