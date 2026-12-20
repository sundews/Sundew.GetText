// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DeltaExport.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Delta;

using Sundew.GetText.Extractor.Po;

/// <summary>
/// A delta cut from a .po, with its manifest and counts for quoting.
/// </summary>
/// <param name="Delta">The delta: the header and the untranslated and fuzzy entries.</param>
/// <param name="Manifest">The manifest.</param>
/// <param name="Untranslated">The number of untranslated entries.</param>
/// <param name="Fuzzy">The number of fuzzy entries.</param>
/// <param name="NewWords">The words of the untranslated entries' msgid (and msgid_plural).</param>
/// <param name="FuzzyWords">The words of the fuzzy entries' msgid (and msgid_plural).</param>
internal sealed record DeltaExport(PoFile Delta, DeltaManifest Manifest, int Untranslated, int Fuzzy, int NewWords, int FuzzyWords);
