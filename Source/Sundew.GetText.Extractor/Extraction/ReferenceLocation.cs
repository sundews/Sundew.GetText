// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ReferenceLocation.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction;

/// <summary>
/// Which <c>#:</c> references a .pot gets, as xgettext's <c>--add-location</c>.
/// </summary>
internal enum ReferenceLocation
{
    /// <summary>The path and line of every call site.</summary>
    Full,

    /// <summary>Each path once, without lines.</summary>
    File,

    /// <summary>No references.</summary>
    Never,
}
