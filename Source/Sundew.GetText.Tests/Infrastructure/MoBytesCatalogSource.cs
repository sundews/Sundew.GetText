// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MoBytesCatalogSource.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Sundew.GetText.Loaders;

/// <summary>
/// A catalog source that parses the bytes of an MO file, such as one written by <see cref="MoWriter"/>, for one culture name.
/// </summary>
public sealed class MoBytesCatalogSource : ICatalogSource
{
    private readonly string cultureName;
    private readonly byte[] bytes;

    /// <summary>
    /// Initializes a new instance of the <see cref="MoBytesCatalogSource"/> class.
    /// </summary>
    /// <param name="cultureName">The culture name the bytes are the catalog of.</param>
    /// <param name="bytes">The MO file.</param>
    public MoBytesCatalogSource(string cultureName, byte[] bytes)
    {
        this.cultureName = cultureName;
        this.bytes = bytes;
    }

    /// <inheritdoc/>
    public Catalog? TryLoad(string domain, string cultureName)
    {
        if (!string.Equals(cultureName, this.cultureName, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        using var stream = new MemoryStream(this.bytes, false);
        return new Catalog(new MoLoader(stream), CultureInfo.GetCultureInfo(cultureName));
    }

    /// <inheritdoc/>
    public IReadOnlyCollection<string> GetCultureNames(string domain)
    {
        return new[] { this.cultureName };
    }
}
