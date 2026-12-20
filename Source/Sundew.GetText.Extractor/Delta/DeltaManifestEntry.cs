// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DeltaManifestEntry.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Delta;

using System.Collections.Generic;
using Sundew.GetText.Extractor.Po;

/// <summary>
/// One exported entry in a delta manifest: its key, its base hash and the state the translator got.
/// </summary>
/// <param name="Context">The msgctxt, or <see langword="null"/>.</param>
/// <param name="Id">The msgid.</param>
/// <param name="IdPlural">The msgid_plural, or <see langword="null"/>.</param>
/// <param name="Base">The base hash (<see cref="DeltaHash"/>).</param>
/// <param name="Translations">The translations as exported.</param>
/// <param name="Fuzzy">Whether the entry was exported fuzzy.</param>
internal sealed record DeltaManifestEntry(string? Context, string Id, string? IdPlural, string Base, IReadOnlyList<string> Translations, bool Fuzzy)
{
    /// <summary>
    /// Gets the key.
    /// </summary>
    public PoKey Key => new PoKey(this.Context, this.Id);
}
