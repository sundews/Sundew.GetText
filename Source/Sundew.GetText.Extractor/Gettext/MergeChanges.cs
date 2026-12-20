// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MergeChanges.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Gettext;

/// <summary>
/// What <see cref="MergePostProcessor"/> changed in msgmerge's output.
/// </summary>
/// <param name="Guarded">The fuzzy guesses the length-ratio guard removed.</param>
/// <param name="Renamed">The fuzzy guesses whose placeholder names were rewritten.</param>
/// <param name="Restored">The entries put back as <c>#~</c> after the guard removed the guess made from them.</param>
internal sealed record MergeChanges(int Guarded, int Renamed, int Restored)
{
    /// <summary>
    /// Gets a value indicating whether anything was changed.
    /// </summary>
    public bool HasChanges => this.Guarded + this.Renamed + this.Restored > 0;
}
