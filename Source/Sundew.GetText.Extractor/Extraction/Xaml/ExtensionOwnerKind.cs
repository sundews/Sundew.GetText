// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtensionOwnerKind.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction.Xaml;

/// <summary>
/// Which project a library's <c>{l:Localize}</c> or <c>{l:Plural}</c> comes from.
/// </summary>
internal enum ExtensionOwnerKind
{
    /// <summary>The project of the XAML file: its texts are in the project's domain.</summary>
    Own,

    /// <summary>Another input project: its texts are in that project's domain.</summary>
    Library,

    /// <summary>No input project: the domain is not known.</summary>
    Unknown,

    /// <summary>Several input projects: the domain is not known.</summary>
    Ambiguous,
}
