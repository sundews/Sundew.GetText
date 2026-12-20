// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtractedText.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction;

using System.Collections.Generic;

/// <summary>
/// One usage of a text found in C#, XAML or an enum: its catalog key, whether it is formatted at run time, and where it is.
/// </summary>
/// <param name="Domain">The domain, or <see langword="null"/> for the project's.</param>
/// <param name="Context">The msgctxt, or <see langword="null"/>.</param>
/// <param name="Id">The msgid, as the run time looks it up.</param>
/// <param name="IdPlural">The msgid_plural, or <see langword="null"/>.</param>
/// <param name="IsFormatted">Whether the run time formats the text with arguments.</param>
/// <param name="Path">The full path of the file.</param>
/// <param name="Line">The 1-based line.</param>
/// <param name="Comments">The translator comments (<c>TRANSLATORS:</c>), one per source line.</param>
internal sealed record ExtractedText(string? Domain, string? Context, string Id, string? IdPlural, bool IsFormatted, string Path, int Line, IReadOnlyList<string> Comments);
