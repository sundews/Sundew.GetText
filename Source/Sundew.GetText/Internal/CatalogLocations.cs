// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogLocations.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

/// <summary>
/// Where the .po files of an assembly's embedded catalogs lie on the machine that built it, read from the resource
/// <see cref="CatalogResources.LocationsName"/>, which a build that embeds the .po files adds.
/// </summary>
/// <remarks>
/// <para>
/// The resource is UTF-8 text with one location per line, <c>&lt;full path&gt;|&lt;catalog path&gt;</c>, where the catalog path is the resource name
/// without <see cref="CatalogResources.Prefix"/>, with '/':
/// </para>
/// <list type="bullet">
/// <item><description><c>C:\App\Catalogs\da.po|Catalogs/da.po</c> is the file of an embedded .po.</description></item>
/// <item><description><c>C:\App\Catalogs|Catalogs/</c>, with an empty catalog path or one that ends in '/', is a folder where the first languages may
/// be added, such as that of a .pot; the folders of the files need no line of their own.</description></item>
/// </list>
/// <para>Lines may end in LF or CRLF and come in any order. Lines without a '|' and paths that are not
/// full paths on this operating system are ignored.</para>
/// </remarks>
internal sealed class CatalogLocations
{
    private CatalogLocations(IReadOnlyList<KeyValuePair<string, string>> files, IReadOnlyList<KeyValuePair<string, string>> folders)
    {
        this.Files = files;
        this.Folders = folders;
    }

    /// <summary>
    /// Gets the full paths of the files, by catalog path.
    /// </summary>
    public IReadOnlyList<KeyValuePair<string, string>> Files { get; }

    /// <summary>
    /// Gets the full paths of the folders, by the catalog path in front of their files, which is empty or ends in '/'.
    /// </summary>
    public IReadOnlyList<KeyValuePair<string, string>> Folders { get; }

    /// <summary>
    /// Reads the locations.
    /// </summary>
    /// <param name="stream">The resource.</param>
    /// <returns>The locations.</returns>
    public static CatalogLocations Read(Stream stream)
    {
        var files = new List<KeyValuePair<string, string>>();
        var folders = new List<KeyValuePair<string, string>>();
        using var reader = new StreamReader(stream, Encoding.UTF8);
        for (var line = reader.ReadLine(); line != null; line = reader.ReadLine())
        {
            var separator = line.LastIndexOf('|');
            if (separator <= 0 || !Path.IsPathFullyQualified(line.Substring(0, separator)))
            {
                continue;
            }

            var catalogPath = line.Substring(separator + 1).Trim();
            var isFolder = catalogPath.Length == 0 || catalogPath[catalogPath.Length - 1] == '/';
            (isFolder ? folders : files).Add(new KeyValuePair<string, string>(catalogPath, line.Substring(0, separator)));
        }

        return new CatalogLocations(files, folders);
    }
}
