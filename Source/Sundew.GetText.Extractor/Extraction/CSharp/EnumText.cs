// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EnumText.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction.CSharp;

/// <summary>
/// The text of one value of a <c>[LocalizedEnum]</c> enum.
/// </summary>
/// <param name="Context">The enum's simple name, its context.</param>
/// <param name="Text">The <c>[Localized]</c> text, or the member name.</param>
/// <param name="Path">The full path of the file.</param>
/// <param name="Line">The 1-based line of the member.</param>
internal sealed record EnumText(string Context, string Text, string Path, int Line);
