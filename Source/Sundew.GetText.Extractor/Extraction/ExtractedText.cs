// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtractedText.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction;

using System;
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
internal sealed record ExtractedText(string? Domain, string? Context, string Id, string? IdPlural, bool IsFormatted, string Path, int Line, IReadOnlyList<string> Comments)
{
    /// <summary>
    /// Gets the format the code gives each placeholder, such as <c>price</c> and <c>:N2</c> (empty for none), when the msgid does not show it; else none.
    /// </summary>
    public IReadOnlyList<KeyValuePair<string, string>> Formats { get; init; } = Array.Empty<KeyValuePair<string, string>>();

    /// <summary>
    /// Pairs the names of the arguments with their formats.
    /// </summary>
    /// <param name="names">The names.</param>
    /// <param name="suffixes">The alignment and format of each, such as <c>,10:N2</c>.</param>
    /// <returns>The names and formats.</returns>
    public static IReadOnlyList<KeyValuePair<string, string>> GetFormats(IReadOnlyList<string> names, IReadOnlyList<string> suffixes)
    {
        var formats = new List<KeyValuePair<string, string>>();
        for (var index = 0; index < names.Count; index++)
        {
            var colon = suffixes[index].IndexOf(':', StringComparison.Ordinal);
            formats.Add(new KeyValuePair<string, string>(names[index], colon < 0 ? string.Empty : suffixes[index].Substring(colon)));
        }

        return formats;
    }
}
