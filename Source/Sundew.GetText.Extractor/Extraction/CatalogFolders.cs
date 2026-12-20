// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogFolders.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction;

using System;
using System.IO;
using System.Linq;
using Sundew.GetText.Extractor.Inputs;

/// <summary>
/// Where the .pot of a domain goes (UNCONFIRMED U7): <c>--catalogs</c>, else the folder of an existing <c>&lt;Domain&gt;.pot</c> under the
/// project, else the folder of the first <c>SundewGetTextCatalog</c> or <c>SundewGetTextPo</c> item, else <c>&lt;project&gt;/Catalogs</c>.
/// </summary>
internal static class CatalogFolders
{
    private const string DefaultFolder = "Catalogs";

    /// <summary>
    /// Gets the full path of a domain's .pot.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="catalogs">The <c>--catalogs</c> folder, or <see langword="null"/>.</param>
    /// <returns>The path.</returns>
    public static string GetPotPath(ProjectFile project, string domain, string? catalogs)
    {
        var fileName = domain + ".pot";
        if (catalogs != null)
        {
            return Path.GetFullPath(Path.Combine(project.Directory, catalogs, fileName));
        }

        var existing = FindExisting(project.Directory, fileName);
        if (existing != null)
        {
            return existing;
        }

        foreach (var include in project.CatalogIncludes)
        {
            var folder = GetIncludeFolder(include);
            if (folder != null)
            {
                return Path.GetFullPath(Path.Combine(project.Directory, folder, fileName));
            }
        }

        return Path.GetFullPath(Path.Combine(project.Directory, DefaultFolder, fileName));
    }

    /// <summary>
    /// Gets the folder of an item include: the segments before the first one with a wildcard, else the folder of the file.
    /// </summary>
    /// <param name="include">The include.</param>
    /// <returns>The folder relative to the project, or <see langword="null"/> when it uses properties.</returns>
    public static string? GetIncludeFolder(string include)
    {
        var first = include.Split(';')[0].Trim();
        if (first.Length == 0 || first.Contains("$(", StringComparison.Ordinal) || first.Contains("@(", StringComparison.Ordinal))
        {
            return null;
        }

        var segments = first.Split('/', '\\');
        var wildcard = Array.FindIndex(segments, x => x.IndexOfAny(new[] { '*', '?' }) >= 0);
        var count = wildcard >= 0 ? wildcard : segments.Length - 1;
        return string.Join(Path.DirectorySeparatorChar.ToString(), segments.Take(count));
    }

    private static string? FindExisting(string folder, string fileName)
    {
        var path = Path.Combine(folder, fileName);
        if (File.Exists(path))
        {
            return path;
        }

        foreach (var child in Directory.GetDirectories(folder).OrderBy(x => x, StringComparer.Ordinal))
        {
            var name = Path.GetFileName(child);
            if (string.Equals(name, "bin", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "obj", StringComparison.OrdinalIgnoreCase) || name.StartsWith('.'))
            {
                continue;
            }

            if (Directory.GetFiles(child, "*.csproj").Length != 0)
            {
                continue;
            }

            var found = FindExisting(child, fileName);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }
}
