// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MsgIdFallbackReason.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

/// <summary>
/// Why a hole of a msgid is named by its argument index instead of its expression.
/// </summary>
internal enum MsgIdFallbackReason
{
    /// <summary>The expression is not a name path (a call, an operator, a literal and so on), or its text is not known.</summary>
    NotANamePath,

    /// <summary>
    /// An earlier hole with the same name has another cast to a built-in integral type, or none, such as <c>{ratio}</c> and
    /// <c>{(int)ratio}</c>: the cast may give another value, so the holes are different arguments.
    /// </summary>
    NameWithAnotherCast,

    /// <summary>An earlier hole with the same name and cast has a different alignment or format, such as <c>{size}</c> and <c>{size:N1}</c>.</summary>
    NameWithAnotherFormat,
}
