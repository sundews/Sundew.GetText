// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogLayout.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Languages;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sundew.GetText.Extractor.Inputs;

/// <summary>
/// The languages a template has, and where the .po of another one goes: where most of them are and spelled as they are (<c>pt_BR</c> or
/// <c>pt-BR</c>), so the other verbs and the run time find it.
/// </summary>
internal sealed class CatalogLayout
{
    private const string PoExtension = ".po";

    private readonly string folder;
    private readonly string domain;
    private readonly CatalogLayoutKind kind;
    private readonly bool usesUnderscores;
    private readonly List<(string Name, CatalogLayoutKind Kind, string Path)> languages;

    private CatalogLayout(string potPath, IEnumerable<string> poPaths)
    {
        this.folder = Path.GetDirectoryName(potPath)!;
        this.domain = Path.GetFileNameWithoutExtension(potPath);
        var templates = Directory.GetFiles(this.folder, "*.pot");
        this.languages = GetLanguages(potPath, poPaths);

        // A template without languages follows the other templates of its folder.
        var examples = this.languages.Where(IsCulture).ToList();
        if (examples.Count == 0)
        {
            examples = templates.SelectMany(x => GetLanguages(x, CatalogResolver.FindPoFiles(x, false))).Where(IsCulture).ToList();
        }

        this.kind = examples.Count > 0
            ? examples.GroupBy(x => x.Kind).OrderByDescending(x => x.Count()).ThenBy(x => x.Key).First().Key
            : templates.Length == 1 ? CatalogLayoutKind.Beside : CatalogLayoutKind.Folder;
        this.usesUnderscores = examples.Count(x => x.Name.Contains('_', StringComparison.Ordinal)) > examples.Count(x => x.Name.Contains('-', StringComparison.Ordinal));
    }

    /// <summary>
    /// Reads the layout of a template.
    /// </summary>
    /// <param name="potPath">The full path of the .pot, which exists.</param>
    /// <param name="poPaths">The .po files that <see cref="CatalogResolver"/> found for it, so the languages are those the other verbs see:
    /// whether a <c>da.po</c> beside several .pot files belongs to this one depends on the input.</param>
    /// <returns>The layout.</returns>
    public static CatalogLayout Read(string potPath, IEnumerable<string> poPaths)
    {
        return new CatalogLayout(potPath, poPaths);
    }

    /// <summary>
    /// Finds the .po of a language, in any layout and spelling.
    /// </summary>
    /// <param name="language">The language.</param>
    /// <returns>The full path, or <see langword="null"/> when the template does not have the language.</returns>
    public string? FindPo(LanguageName language)
    {
        var found = this.languages.Find(x => IsNameOf(x.Name, language)).Path;
        return found ?? (File.Exists(this.GetPoPath(language)) ? this.GetPoPath(language) : null);
    }

    /// <summary>
    /// Finds the .po of a language beside the .pot, whichever of the .pot files there it translates.
    /// </summary>
    /// <param name="language">The language.</param>
    /// <returns>The full path, or <see langword="null"/> when there is none.</returns>
    public string? FindPoBeside(LanguageName language)
    {
        return Array.Find(Directory.GetFiles(this.folder, "*" + PoExtension), x => IsNameOf(Path.GetFileNameWithoutExtension(x), language));
    }

    /// <summary>
    /// Gets the path of the .po of a new language.
    /// </summary>
    /// <param name="language">The language.</param>
    /// <returns>The full path.</returns>
    public string GetPoPath(LanguageName language)
    {
        var name = this.usesUnderscores ? language.Name.Replace('-', '_') : language.Name;
        return this.kind switch
        {
            CatalogLayoutKind.Beside => Path.Combine(this.folder, name + PoExtension),
            CatalogLayoutKind.Folder => Path.Combine(this.folder, name, this.domain + PoExtension),
            _ => Path.Combine(this.folder, name, CatalogResolver.LcMessages, this.domain + PoExtension),
        };
    }

    private static bool IsNameOf(string name, LanguageName language)
    {
        return string.Equals(name.Replace('_', '-'), language.Name, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsCulture((string Name, CatalogLayoutKind Kind, string Path) language)
    {
        return CatalogResolver.IsCultureName(language.Name);
    }

    private static List<(string Name, CatalogLayoutKind Kind, string Path)> GetLanguages(string potPath, IEnumerable<string> poPaths)
    {
        var potFolder = Path.GetDirectoryName(potPath)!;
        var languages = new List<(string Name, CatalogLayoutKind Kind, string Path)>();
        foreach (var po in poPaths)
        {
            // The path below the .pot's folder: da.po, da/App.po or da/LC_MESSAGES/App.po.
            var segments = Path.GetRelativePath(potFolder, po).Split(Path.DirectorySeparatorChar);
            var kind = (CatalogLayoutKind)(segments.Length - 1);
            languages.Add((kind == CatalogLayoutKind.Beside ? Path.GetFileNameWithoutExtension(po) : segments[0], kind, po));
        }

        return languages;
    }
}
