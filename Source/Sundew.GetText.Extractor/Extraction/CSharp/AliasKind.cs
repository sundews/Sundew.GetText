// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AliasKind.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction.CSharp;

/// <summary>
/// The shorthand whose arguments an alias takes.
/// </summary>
internal enum AliasKind
{
    /// <summary>Like <c>L</c>: text.</summary>
    L,

    /// <summary>Like <c>LC</c>: context, text.</summary>
    LC,

    /// <summary>Like <c>LN</c>: text, plural, count.</summary>
    LN,

    /// <summary>Like <c>LNC</c>: context, text, plural, count.</summary>
    LNC,
}
