// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GettextMessageKind.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Gettext;

/// <summary>
/// The kind of a line a gettext tool printed.
/// </summary>
internal enum GettextMessageKind
{
    /// <summary>An error, such as a failed format check.</summary>
    Error,

    /// <summary>A warning, such as a missing header field.</summary>
    Warning,

    /// <summary>The counts of <c>msgfmt --statistics</c>.</summary>
    Statistics,
}
