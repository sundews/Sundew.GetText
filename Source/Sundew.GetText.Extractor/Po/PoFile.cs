// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoFile.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Po;

using System.Collections.Generic;

/// <summary>
/// A PO or POT file: the header entry and the other entries in file order, obsolete ones included.
/// </summary>
internal sealed class PoFile
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PoFile"/> class.
    /// </summary>
    /// <param name="header">The header entry, or <see langword="null"/> when the file has none.</param>
    public PoFile(PoEntry? header)
    {
        this.Header = header;
    }

    /// <summary>
    /// Gets or sets the header entry (msgid "" without msgctxt, with its comments and flags), or <see langword="null"/>.
    /// </summary>
    public PoEntry? Header { get; set; }

    /// <summary>
    /// Gets the entries other than the header, in file order; obsolete entries are written after the active ones.
    /// </summary>
    public List<PoEntry> Entries { get; } = new List<PoEntry>();

    /// <summary>
    /// Gets the header fields, read from and written to the header's msgstr.
    /// </summary>
    public PoHeader HeaderFields => new PoHeader(this);

    /// <summary>
    /// Finds the active entry with a key.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>The entry, or <see langword="null"/>.</returns>
    public PoEntry? Find(PoKey key)
    {
        foreach (var entry in this.Entries)
        {
            if (!entry.IsObsolete && entry.Key == key)
            {
                return entry;
            }
        }

        return null;
    }
}
