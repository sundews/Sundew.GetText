// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogFolder.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.IO;

/// <summary>
/// A folder on this machine that holds the .po files of a domain, one per culture, in any of the supported layouts.
/// </summary>
internal sealed class CatalogFolder
{
    private static readonly char[] CultureNameSeparators = { '-', '_' };

    private CatalogFolder(string path, string? catalogPath, bool includesSubfolders)
    {
        this.Path = path;
        this.CatalogPath = catalogPath;
        this.IncludesSubfolders = includesSubfolders;
    }

    /// <summary>
    /// Gets the full path of the folder.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Gets the catalog path in front of the files, which is empty or ends in '/'; <see langword="null"/> when a file has another path in the
    /// assembly than in the folder, so nothing says which path a new file would have.
    /// </summary>
    public string? CatalogPath { get; }

    /// <summary>
    /// Gets a value indicating whether the files are in subfolders of the folder.
    /// </summary>
    public bool IncludesSubfolders { get; private set; }

    /// <summary>
    /// Gets the existing folders that hold the .po files of a domain.
    /// </summary>
    /// <param name="locations">Where the files lie.</param>
    /// <param name="domain">The domain.</param>
    /// <returns>The folders.</returns>
    public static IReadOnlyList<CatalogFolder> Find(CatalogLocations locations, string domain)
    {
        var folders = new List<CatalogFolder>();
        foreach (var file in locations.Files)
        {
            var folder = FromFile(file.Key, file.Value, domain);
            if (folder != null)
            {
                Add(folders, folder);
            }
        }

        foreach (var location in locations.Folders)
        {
            // Beside languages that lie directly in the folder, sgx adds the next one there too.
            if (!folders.Exists(x => IsSamePath(x.Path, location.Value) && string.Equals(x.CatalogPath, location.Key, StringComparison.OrdinalIgnoreCase)))
            {
                Add(folders, new CatalogFolder(location.Value, location.Key, true));
            }
        }

        return folders;
    }

    /// <summary>
    /// Adds the .po files that are in the folder now.
    /// </summary>
    /// <param name="files">Receives the full paths, by resource name.</param>
    /// <param name="domain">The domain.</param>
    public void AddFiles(Dictionary<string, string> files, string domain)
    {
        if (this.CatalogPath is null || !Directory.Exists(this.Path))
        {
            return;
        }

        var prefix = CatalogResources.Prefix + this.CatalogPath;
        foreach (var path in Directory.EnumerateFiles(this.Path, "*" + CatalogResources.PoExtension))
        {
            files[prefix + System.IO.Path.GetFileName(path)] = path;
        }

        if (!this.IncludesSubfolders)
        {
            return;
        }

        var fileName = domain + CatalogResources.PoExtension;
        foreach (var folder in Directory.EnumerateDirectories(this.Path))
        {
            var folderPrefix = prefix + System.IO.Path.GetFileName(folder) + "/";
            AddFile(files, System.IO.Path.Combine(folder, fileName), folderPrefix + fileName);
            AddFile(files, System.IO.Path.Combine(folder, CatalogResources.MessagesFolder, fileName), folderPrefix + CatalogResources.MessagesFolder + "/" + fileName);
        }
    }

    private static void AddFile(Dictionary<string, string> files, string path, string resourceName)
    {
        if (File.Exists(path))
        {
            files[resourceName] = path;
        }
    }

    private static CatalogFolder? FromFile(string catalogPath, string path, string domain)
    {
        // The last segments name the culture and the domain: da.po, da/App.po or da/LC_MESSAGES/App.po.
        var segments = catalogPath.Split('/');
        var count = 1;
        if (string.Equals(System.IO.Path.GetFileNameWithoutExtension(catalogPath), domain, StringComparison.OrdinalIgnoreCase))
        {
            count = segments.Length > 1 && string.Equals(segments[segments.Length - 2], CatalogResources.MessagesFolder, StringComparison.OrdinalIgnoreCase) ? 3 : 2;
        }
        else if (!IsCultureName(System.IO.Path.GetFileNameWithoutExtension(catalogPath)))
        {
            // A file of another domain.
            return null;
        }

        if (segments.Length < count)
        {
            return null;
        }

        var folder = path;
        for (var i = 1; i <= count && folder != null; i++)
        {
            if (!string.Equals(System.IO.Path.GetFileName(folder), segments[segments.Length - i], StringComparison.OrdinalIgnoreCase))
            {
                // A file with a Link of another name: only the file itself is known.
                var parent = System.IO.Path.GetDirectoryName(path);
                return parent is null ? null : new CatalogFolder(parent, null, false);
            }

            folder = System.IO.Path.GetDirectoryName(folder);
        }

        return folder is null ? null : new CatalogFolder(folder, string.Concat(Array.ConvertAll(SubArray(segments, segments.Length - count), x => x + "/")), count > 1);
    }

    /// <summary>
    /// Determines whether a file name can be that of a culture, such as da, fr-CA or zh_Hant_TW: two or three letters and more parts. A short
    /// domain name can too, which costs a watched folder and nothing else.
    /// </summary>
    private static bool IsCultureName(string name)
    {
        var length = name.IndexOfAny(CultureNameSeparators);
        length = length < 0 ? name.Length : length;
        if (length is not (2 or 3))
        {
            return false;
        }

        for (var i = 0; i < length; i++)
        {
            if (!char.IsLetter(name[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static string[] SubArray(string[] segments, int count)
    {
        var result = new string[count];
        Array.Copy(segments, result, count);
        return result;
    }

    private static void Add(List<CatalogFolder> folders, CatalogFolder folder)
    {
        if (!Directory.Exists(folder.Path))
        {
            return;
        }

        var existing = folders.Find(x => IsSamePath(x.Path, folder.Path) && string.Equals(x.CatalogPath, folder.CatalogPath, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            folders.Add(folder);
        }
        else
        {
            existing.IncludesSubfolders |= folder.IncludesSubfolders;
        }
    }

    private static bool IsSamePath(string left, string right)
    {
        return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
    }
}
