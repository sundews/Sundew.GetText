// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IElementTarget.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

/// <summary>
/// A translation an element holds in <see cref="Localizations.TargetsProperty"/>, refreshed when one of the element's values changes.
/// </summary>
internal interface IElementTarget
{
    /// <summary>
    /// Recomputes the translation with the element's current values; exceptions are traced, never thrown into WinUI.
    /// </summary>
    void Refresh();
}
