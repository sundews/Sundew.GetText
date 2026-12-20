// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlArgumentSource.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Model;

/// <summary>
/// Where an argument is written on a markup extension.
/// </summary>
internal enum XamlArgumentSource
{
    /// <summary>A positional value after the text (and the plural text).</summary>
    Positional,

    /// <summary>A property ArgumentN.</summary>
    Property,

    /// <summary>An element in the Arguments content.</summary>
    Content,
}
