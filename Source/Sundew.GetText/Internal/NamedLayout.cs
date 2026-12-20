// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NamedLayout.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

/// <summary>
/// The layout of the holes of a msgid, as <see cref="NamedHoles.GetArgumentNames"/> reads it.
/// </summary>
internal enum NamedLayout
{
    /// <summary>The braces of the msgid are malformed.</summary>
    Malformed,

    /// <summary>Every hole is numeric (or there is none): a legacy numbered msgid, whose translations are used as written.</summary>
    Numbered,

    /// <summary>The holes are named; numeric holes, if any, sit at their own argument index.</summary>
    Named,

    /// <summary>A named msgid has a numeric hole that is not at its own argument index, so its arguments are ambiguous.</summary>
    Misplaced,
}
