// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtensionKind.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Resolution;

/// <summary>
/// Which markup extension a usage is.
/// </summary>
internal enum ExtensionKind
{
    /// <summary>Not one of Sundew.GetText's.</summary>
    None,

    /// <summary>{sgt:Localize} or a library's {l:Localize}.</summary>
    Localize,

    /// <summary>{sgt:Plural} or a library's {l:Plural}.</summary>
    Plural,
}
