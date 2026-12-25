// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtractOptions.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction;

using System.Collections.Generic;
using Sundew.GetText.Extractor.Extraction.CSharp;
using Sundew.GetText.Generator.Analysis;

/// <summary>
/// The options of an extraction.
/// </summary>
/// <param name="Catalogs">The catalog folder relative to each project, or <see langword="null"/> for the rules of <see cref="CatalogFolders"/>.</param>
/// <param name="ForeignDomains">Whether texts of domains no input project owns are written to the calling project's catalog folder.</param>
/// <param name="Aliases">The aliases of the command line (<c>--alias Tr=L</c>), for every project; a project's own alias of the same name wins.</param>
internal sealed record ExtractOptions(string? Catalogs, bool ForeignDomains, IReadOnlyList<KeyValuePair<string, AliasKind>> Aliases)
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ExtractOptions"/> class without command-line aliases.
    /// </summary>
    /// <param name="catalogs">The catalog folder relative to each project, or <see langword="null"/>.</param>
    /// <param name="foreignDomains">Whether texts of domains no input project owns are written to the calling project's catalog folder.</param>
    public ExtractOptions(string? catalogs, bool foreignDomains)
        : this(catalogs, foreignDomains, new List<KeyValuePair<string, AliasKind>>())
    {
    }
}
