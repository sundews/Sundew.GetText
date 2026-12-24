// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MoFile.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Loaders;

using System;
using System.Text;

/// <summary>
/// The content of a parsed MO file.
/// </summary>
internal sealed class MoFile : ParsedCatalog
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MoFile"/> class.
    /// </summary>
    /// <param name="formatRevision">The format revision of the file.</param>
    /// <param name="encoding">The encoding of the file.</param>
    public MoFile(Version formatRevision, Encoding encoding)
    {
        this.FormatRevision = formatRevision;
        this.Encoding = encoding;
    }

    /// <summary>
    /// Gets the format revision of the file.
    /// </summary>
    public Version FormatRevision { get; }

    /// <summary>
    /// Gets or sets the encoding of the file.
    /// </summary>
    public Encoding Encoding { get; set; }
}