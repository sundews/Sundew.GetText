// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FolderCatalogSource.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Sundew.GetText.Internal;
using Sundew.GetText.Loaders;

/// <summary>
/// Loads PO and MO files from a folder with one subfolder per culture: <c>&lt;folder&gt;/&lt;culture&gt;/&lt;domain&gt;.mo</c>, or the GNU layout
/// <c>&lt;folder&gt;/&lt;culture&gt;/LC_MESSAGES/&lt;domain&gt;.mo</c>, and the same with <c>.po</c>. A culture folder may be spelled fr-CA or fr_CA, in any case.
/// </summary>
/// <remarks>
/// Where a .po lies beside its .mo, the .po is loaded: it is the source, so the .mo is the same or older. The files are not watched, so a language
/// added while the application runs is found after the registrations of the domain changed or the application was started again.
/// </remarks>
public sealed class FolderCatalogSource : ICatalogSource
{
    private static readonly StringComparer PathComparer = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    /// <summary>
    /// Initializes a new instance of the <see cref="FolderCatalogSource"/> class for the application's folder, <see cref="AppContext.BaseDirectory"/>.
    /// </summary>
    public FolderCatalogSource()
        : this(AppContext.BaseDirectory)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FolderCatalogSource"/> class.
    /// </summary>
    /// <param name="folder">The folder; a relative folder is relative to the working directory.</param>
    public FolderCatalogSource(string folder)
    {
        if (folder is null)
        {
            throw new ArgumentNullException(nameof(folder));
        }

        this.Folder = Path.GetFullPath(folder);
    }

    /// <summary>
    /// Gets the full path of the folder.
    /// </summary>
    public string Folder { get; }

    /// <inheritdoc/>
    public Catalog? TryLoad(string domain, string cultureName)
    {
        if (domain is null)
        {
            throw new ArgumentNullException(nameof(domain));
        }

        if (cultureName is null)
        {
            throw new ArgumentNullException(nameof(cultureName));
        }

        var path = this.FindFile(domain, cultureName);
        if (path is null)
        {
            return null;
        }

        ILoader loader = CatalogResources.IsPo(path) ? new PoLoader(path) : new MoLoader(path);
        return new Catalog(loader, CatalogCulture.Get(cultureName));
    }

    /// <inheritdoc/>
    public IReadOnlyCollection<string> GetCultureNames(string domain)
    {
        if (domain is null)
        {
            throw new ArgumentNullException(nameof(domain));
        }

        return this.FindCultureNames(domain, out _);
    }

    /// <summary>
    /// Determines whether the specified object is a <see cref="FolderCatalogSource"/> for the same folder.
    /// </summary>
    /// <param name="obj">The object.</param>
    /// <returns><see langword="true"/> if both read the same folder; otherwise, <see langword="false"/>.</returns>
    public override bool Equals(object? obj)
    {
        return obj is FolderCatalogSource other && PathComparer.Equals(this.Folder, other.Folder);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return PathComparer.GetHashCode(this.Folder);
    }

    /// <summary>
    /// Returns a description for diagnostics.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"FolderCatalogSource({this.Folder})";
    }

    /// <summary>
    /// Gets how the catalogs of a domain are used: compiled, or as .po files when there is one.
    /// </summary>
    /// <param name="domain">The domain.</param>
    /// <returns>The mode.</returns>
    internal CatalogMode GetMode(string domain)
    {
        this.FindCultureNames(domain, out var hasPo);
        return hasPo ? CatalogMode.Po : CatalogMode.Compiled;
    }

    private static string? FindCatalog(string folder, string domain)
    {
        return FindEntry(folder, domain + CatalogResources.PoExtension, false) ?? FindEntry(folder, domain + CatalogResources.MoExtension, false);
    }

    private static string? FindEntry(string folder, string name, bool directory)
    {
        var path = Path.Combine(folder, name);
        if (directory ? Directory.Exists(path) : File.Exists(path))
        {
            return path;
        }

        if (!Directory.Exists(folder))
        {
            return null;
        }

        var entries = directory ? Directory.EnumerateDirectories(folder) : Directory.EnumerateFiles(folder);
        foreach (var entry in entries)
        {
            if (string.Equals(Path.GetFileName(entry), name, StringComparison.OrdinalIgnoreCase))
            {
                return entry;
            }
        }

        return null;
    }

    private static string? FindCatalogOfCulture(string cultureFolder, string domain)
    {
        var file = FindCatalog(cultureFolder, domain);
        if (file != null)
        {
            return file;
        }

        var messagesFolder = FindEntry(cultureFolder, CatalogResources.MessagesFolder, true);
        return messagesFolder is null ? null : FindCatalog(messagesFolder, domain);
    }

    private IReadOnlyCollection<string> FindCultureNames(string domain, out bool hasPo)
    {
        var cultureNames = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        hasPo = false;
        if (!Directory.Exists(this.Folder))
        {
            return cultureNames;
        }

        foreach (var cultureFolder in Directory.EnumerateDirectories(this.Folder))
        {
            var cultureName = KnownCultures.GetName(Path.GetFileName(cultureFolder));
            var file = cultureName is null ? null : FindCatalogOfCulture(cultureFolder, domain);
            if (file != null)
            {
                cultureNames.Add(cultureName!);
                hasPo |= CatalogResources.IsPo(file);
            }
        }

        return cultureNames;
    }

    private string? FindFile(string domain, string cultureName)
    {
        foreach (var spelling in CatalogResources.GetSpellings(cultureName))
        {
            var cultureFolder = FindEntry(this.Folder, spelling, true);
            if (cultureFolder is null)
            {
                continue;
            }

            var file = FindCatalogOfCulture(cultureFolder, domain);
            if (file != null)
            {
                return file;
            }
        }

        return null;
    }
}
