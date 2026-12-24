// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogResolver.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Inputs;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Sundew.GetText.Extractor.Extraction;
using Sundew.GetText.Extractor.Extraction.CSharp;

/// <summary>
/// Finds the templates and .po files the verbs after <c>extract</c> work on: <c>--pot</c> and <c>--po</c>, .pot and .po
/// inputs, and the domain .pot of every project in scope with the .po files next to it (<c>&lt;lang&gt;.po</c> beside it,
/// <c>&lt;lang&gt;/&lt;Domain&gt;.po</c> and <c>&lt;lang&gt;/LC_MESSAGES/&lt;Domain&gt;.po</c> below it). Deltas and rejects are never catalogs.
/// </summary>
internal static class CatalogResolver
{
    /// <summary>
    /// The folder of the message catalogs in a language's folder, as gettext lays them out.
    /// </summary>
    public const string LcMessages = "LC_MESSAGES";

    private static readonly Regex CultureName = new Regex("^[a-z]{2,3}([-_@][A-Za-z0-9]+)*$", RegexOptions.CultureInvariant);

    /// <summary>
    /// Resolves the catalogs of a verb.
    /// </summary>
    /// <param name="inputs">The positional inputs; none means the current folder, unless <c>--pot</c> or <c>--po</c> is given.</param>
    /// <param name="pot">The <c>--pot</c> file, or <see langword="null"/>.</param>
    /// <param name="poFiles">The <c>--po</c> files.</param>
    /// <param name="projectFilters">The <c>--project</c> globs.</param>
    /// <param name="environment">The environment.</param>
    /// <param name="verbose">Whether <c>--verbose</c> is given: then every note about the inputs is written, else only those always written.</param>
    /// <returns>The catalogs, each .po once, in input order.</returns>
    /// <exception cref="SgxInputException">An input does not exist or cannot be read.</exception>
    public static List<DomainCatalogs> Resolve(IReadOnlyList<string> inputs, string? pot, IReadOnlyList<string> poFiles, IReadOnlyList<string> projectFilters, SgxEnvironment environment, bool verbose = false)
    {
        var result = new List<DomainCatalogs>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var potPath = pot is null ? null : GetExistingFile(pot, environment);
        if (potPath != null || poFiles.Count > 0)
        {
            var explicitPo = poFiles.Select(x => GetExistingFile(x, environment)).ToList();
            if (potPath != null)
            {
                result.Add(new DomainCatalogs(potPath, TemplateSource.Option, Distinct(explicitPo.Count > 0 ? explicitPo : FindPoFiles(potPath, IsOnlyTemplate(potPath)), seen)));
            }
            else
            {
                foreach (var po in explicitPo)
                {
                    AddPo(result, po, seen);
                }
            }

            if (inputs.Count == 0)
            {
                return result;
            }
        }

        ResolvedInputs resolved;
        try
        {
            resolved = InputResolver.Resolve(inputs, projectFilters, environment);
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or System.Xml.XmlException or UnauthorizedAccessException)
        {
            throw new SgxInputException(exception.Message, exception);
        }

        resolved.WriteNotes(verbose, environment);
        foreach (var diagnostic in resolved.Diagnostics)
        {
            environment.Error.WriteLine(diagnostic.ToString());
        }

        foreach (var template in resolved.Templates)
        {
            result.Add(new DomainCatalogs(template, TemplateSource.Input, Distinct(FindPoFiles(template, IsOnlyTemplate(template)), seen)));
        }

        foreach (var po in resolved.Catalogs)
        {
            AddPo(result, po, seen);
        }

        foreach (var project in resolved.Projects)
        {
            var template = CatalogFolders.GetPotPath(project, GetDomain(project), null);
            result.Add(new DomainCatalogs(template, TemplateSource.Project, Distinct(FindPoFiles(template, true), seen)));
        }

        return result;
    }

    /// <summary>
    /// Finds the .po files of a template: <c>&lt;lang&gt;.po</c> beside it (when <paramref name="includeBeside"/>),
    /// <c>&lt;lang&gt;/&lt;Domain&gt;.po</c> and <c>&lt;lang&gt;/LC_MESSAGES/&lt;Domain&gt;.po</c> below it.
    /// </summary>
    /// <param name="potPath">The template's path, which may not exist.</param>
    /// <param name="includeBeside">Whether the .po files in the template's folder belong to it.</param>
    /// <returns>The .po files, sorted ordinally.</returns>
    public static List<string> FindPoFiles(string potPath, bool includeBeside)
    {
        var folder = Path.GetDirectoryName(potPath)!;
        var domain = Path.GetFileNameWithoutExtension(potPath);
        var found = new List<string>();
        if (!Directory.Exists(folder))
        {
            return found;
        }

        if (includeBeside)
        {
            found.AddRange(Directory.GetFiles(folder, "*.po").Where(IsCatalog));
        }

        foreach (var child in Directory.GetDirectories(folder))
        {
            var below = Path.Combine(child, domain + ".po");
            if (File.Exists(below))
            {
                found.Add(below);
            }

            var messages = Path.Combine(child, LcMessages, domain + ".po");
            if (File.Exists(messages))
            {
                found.Add(messages);
            }
        }

        found.Sort(StringComparer.Ordinal);
        return found;
    }

    /// <summary>
    /// Finds the template of a .po: <c>../../&lt;Domain&gt;.pot</c> for <c>&lt;lang&gt;/LC_MESSAGES/&lt;Domain&gt;.po</c>,
    /// <c>../&lt;Domain&gt;.pot</c> for <c>&lt;lang&gt;/&lt;Domain&gt;.po</c>, else the only .pot beside it.
    /// </summary>
    /// <param name="poPath">The .po.</param>
    /// <returns>The template, or <see langword="null"/>.</returns>
    public static string? FindTemplate(string poPath)
    {
        var folder = Path.GetDirectoryName(poPath)!;
        var name = Path.GetFileNameWithoutExtension(poPath);
        var parent = Path.GetDirectoryName(folder);
        if (parent != null)
        {
            if (string.Equals(Path.GetFileName(folder), LcMessages, StringComparison.OrdinalIgnoreCase))
            {
                var grandParent = Path.GetDirectoryName(parent);
                var messagesTemplate = grandParent is null ? null : Path.Combine(grandParent, name + ".pot");
                if (messagesTemplate != null && File.Exists(messagesTemplate))
                {
                    return messagesTemplate;
                }
            }

            var parentTemplate = Path.Combine(parent, name + ".pot");
            if (File.Exists(parentTemplate))
            {
                return parentTemplate;
            }
        }

        var beside = Directory.GetFiles(folder, "*.pot");
        return beside.Length == 1 ? beside[0] : null;
    }

    /// <summary>
    /// Determines whether a .po file is a catalog, not a delta (<c>*.delta.po</c>) or the rejects of an import (<c>*.rej.po</c>).
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> for a catalog.</returns>
    public static bool IsCatalog(string path)
    {
        var name = Path.GetFileName(path);
        return name.EndsWith(".po", StringComparison.OrdinalIgnoreCase)
            && !name.EndsWith(".delta.po", StringComparison.OrdinalIgnoreCase)
            && !name.EndsWith(".rej.po", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Determines whether the name of a .po or of its folder looks like a language, such as <c>da</c>, <c>pt_BR</c> or <c>sr@latin</c>, and
    /// not like a domain, such as <c>App</c>.
    /// </summary>
    /// <param name="name">The name, without extension.</param>
    /// <returns><see langword="true"/> for the name of a language.</returns>
    public static bool IsCultureName(string name)
    {
        return CultureName.IsMatch(name);
    }

    /// <summary>
    /// Gets the domain of a project: the string of <c>[assembly: LocalizationDomain("...")]</c>, else its assembly name.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <returns>The domain.</returns>
    public static string GetDomain(ProjectFile project)
    {
        var files = InputResolver.GetSourceFiles(project).Where(x => x.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)).ToList();

        // Parsing is only needed when a file names the attribute.
        if (!files.Any(x => File.ReadAllText(x, Encoding.UTF8).Contains("LocalizationDomain", StringComparison.Ordinal)))
        {
            return project.AssemblyName;
        }

        return CSharpProject.Parse(files, new List<SgxDiagnostic>()).DeclaredDomain ?? project.AssemblyName;
    }

    private static void AddPo(List<DomainCatalogs> result, string po, HashSet<string> seen)
    {
        if (seen.Add(po))
        {
            var template = FindTemplate(po);
            result.Add(new DomainCatalogs(template, template is null ? TemplateSource.None : TemplateSource.Found, new[] { po }));
        }
    }

    private static List<string> Distinct(List<string> poFiles, HashSet<string> seen)
    {
        return poFiles.Where(seen.Add).ToList();
    }

    private static bool IsOnlyTemplate(string potPath)
    {
        var folder = Path.GetDirectoryName(potPath)!;
        return Directory.GetFiles(folder, "*.pot").Length == 1;
    }

    private static string GetExistingFile(string path, SgxEnvironment environment)
    {
        var full = environment.GetFullPath(path);
        if (!File.Exists(full))
        {
            throw new SgxInputException("the file " + path + " does not exist.");
        }

        return full;
    }
}
