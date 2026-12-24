// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ParsedCatalog.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Loaders;

using System;
using System.Collections.Generic;

/// <summary>
/// The content of a parsed catalog file, whatever its format.
/// </summary>
internal class ParsedCatalog
{
    private static readonly char[] LineFeed = { '\n', '\r' };

    /// <summary>
    /// Gets the headers of the file, by name.
    /// </summary>
    public Dictionary<string, string> Headers { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the translations of the file, by msgid (with its context in front, if it has one).
    /// </summary>
    public Dictionary<string, string[]> Translations { get; } = new Dictionary<string, string[]>();

    /// <summary>
    /// Reads the header fields from the translation of the empty msgid. When a field is there twice, the first one counts, as in GNU gettext.
    /// </summary>
    /// <param name="header">The translation of the empty msgid.</param>
    public void AddHeaders(string header)
    {
        foreach (string headerText in header.Split(LineFeed, StringSplitOptions.RemoveEmptyEntries))
        {
            int separatorIndex = headerText.IndexOf(":", StringComparison.OrdinalIgnoreCase);
            if (separatorIndex > 0)
            {
                string headerName = headerText.Substring(0, separatorIndex);
                if (!this.Headers.ContainsKey(headerName))
                {
                    this.Headers.Add(headerName, headerText.Substring(separatorIndex + 1).Trim());
                }
            }
        }
    }
}
