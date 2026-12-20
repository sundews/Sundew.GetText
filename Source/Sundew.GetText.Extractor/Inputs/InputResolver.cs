// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InputResolver.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Inputs;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

/// <summary>
/// Turns the positional inputs of a verb into projects and catalog files: solutions (.slnx, .sln), projects, folders, .pot and .po files.
/// </summary>
internal static class InputResolver
{
    private static readonly HashSet<string> SkippedFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "bin", "obj", ".git", ".vs", "node_modules" };

    private static readonly Regex SlnProject = new Regex("^Project\\(\"[^\"]*\"\\)\\s*=\\s*\"[^\"]*\",\\s*\"(?<path>[^\"]+\\.csproj)\"", RegexOptions.Multiline | RegexOptions.CultureInvariant);

    /// <summary>
    /// Resolves inputs.
    /// </summary>
    /// <param name="inputs">The inputs; none means the current folder.</param>
    /// <param name="projectFilters">Globs of project names (<c>--project</c>); projects named as inputs are always kept.</param>
    /// <param name="environment">The environment.</param>
    /// <returns>The resolved inputs.</returns>
    /// <exception cref="FileNotFoundException">An input does not exist.</exception>
    /// <exception cref="InvalidDataException">An input cannot be read.</exception>
    public static ResolvedInputs Resolve(IReadOnlyList<string> inputs, IReadOnlyList<string> projectFilters, SgxEnvironment environment)
    {
        var resolved = new ResolvedInputs();
        var projectPaths = new List<(string Path, bool IsExplicit)>();
        var list = inputs.Count == 0 ? new[] { "." } : inputs;
        foreach (var input in list)
        {
            var path = environment.GetFullPath(input);
            if (System.IO.Directory.Exists(path))
            {
                foreach (var project in ResolveFolder(path))
                {
                    projectPaths.Add((project, false));
                }

                continue;
            }

            if (!File.Exists(path))
            {
                throw new FileNotFoundException("The input " + input + " does not exist.", path);
            }

            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".slnx":
                    projectPaths.AddRange(ReadSlnx(path).Select(x => (x, false)));
                    break;
                case ".sln":
                    projectPaths.AddRange(ReadSln(path).Select(x => (x, false)));
                    break;
                case ".csproj":
                    projectPaths.Add((path, true));
                    break;
                case ".pot":
                    resolved.Templates.Add(path);
                    break;
                case ".po":
                    resolved.Catalogs.Add(path);
                    break;
                default:
                    throw new InvalidDataException("The input " + input + " is not a solution, project, folder, .pot or .po file.");
            }
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (projectPath, isExplicit) in projectPaths)
        {
            if (!seen.Add(projectPath))
            {
                continue;
            }

            if (!File.Exists(projectPath))
            {
                throw new FileNotFoundException("The project " + projectPath + " does not exist.", projectPath);
            }

            var project = ProjectFile.Read(projectPath);
            resolved.AllProjects.Add(project);
            if (isExplicit || (project.IsInScope && Matches(project, projectFilters)))
            {
                // A project named as an input is always in scope (3.3), even one that sets SundewGetTextExtract to false.
                if (isExplicit && project.ExtractDisabled)
                {
                    resolved.AddNote("Note: " + project.Path + " has SundewGetTextExtract=false; it is used because it was named as an input.", true);
                }

                resolved.Projects.Add(project);
                continue;
            }

            if (project.ExtractDisabled && project.UsesSundewGetText && !project.IsTestProject && Matches(project, projectFilters))
            {
                // Skipped by its own choice: said with --verbose, and always when it has catalogs, which sgx then leaves alone.
                var catalogs = FindCatalogFiles(project);
                resolved.AddNote(
                    catalogs.Count == 0
                        ? "Skipped: " + project.Path + " has SundewGetTextExtract=false."
                        : "Note: " + project.Path + " has SundewGetTextExtract=false, so sgx leaves its catalogs alone (" + string.Join(", ", catalogs.Take(3)) + (catalogs.Count > 3 ? ", ..." : string.Empty) + "), while the build still compiles its .po files; name the project as an input, or remove the property.",
                    catalogs.Count == 0);
            }
        }

        return resolved;
    }

    /// <summary>
    /// Gets the source files of a project: <c>*.cs</c>, <c>*.xaml</c> and <c>*.axaml</c> below its folder, except in bin, obj and the
    /// folders of nested projects; sorted ordinally.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <returns>The full paths.</returns>
    public static List<string> GetSourceFiles(ProjectFile project)
    {
        var files = new List<string>();
        AddSourceFiles(project.Directory, true, files);
        files.Sort(StringComparer.Ordinal);
        return files;
    }

    /// <summary>
    /// Determines whether a name matches a glob with <c>*</c> and <c>?</c>, case-insensitively.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="glob">The glob.</param>
    /// <returns><see langword="true"/> on a match.</returns>
    public static bool MatchesGlob(string name, string glob)
    {
        var pattern = "^" + Regex.Escape(glob).Replace("\\*", ".*", StringComparison.Ordinal).Replace("\\?", ".", StringComparison.Ordinal) + "$";
        return Regex.IsMatch(name, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static bool Matches(ProjectFile project, IReadOnlyList<string> filters)
    {
        return filters.Count == 0 || filters.Any(x => MatchesGlob(project.Name, x));
    }

    private static IEnumerable<string> ResolveFolder(string folder)
    {
        var solutions = System.IO.Directory.GetFiles(folder, "*.slnx");
        if (solutions.Length == 1)
        {
            return ReadSlnx(solutions[0]);
        }

        var legacy = System.IO.Directory.GetFiles(folder, "*.sln");
        if (solutions.Length == 0 && legacy.Length == 1)
        {
            return ReadSln(legacy[0]);
        }

        var projects = System.IO.Directory.GetFiles(folder, "*.csproj");
        if (projects.Length == 1)
        {
            return projects;
        }

        var found = new List<string>();
        FindProjects(folder, found);
        found.Sort(StringComparer.Ordinal);
        return found;
    }

    private static void FindProjects(string folder, List<string> found)
    {
        found.AddRange(System.IO.Directory.GetFiles(folder, "*.csproj"));
        foreach (var child in System.IO.Directory.GetDirectories(folder))
        {
            if (!SkippedFolders.Contains(Path.GetFileName(child)))
            {
                FindProjects(child, found);
            }
        }
    }

    private static IEnumerable<string> ReadSlnx(string path)
    {
        var folder = Path.GetDirectoryName(path)!;
        var document = XDocument.Load(path);
        return document.Descendants()
            .Where(x => x.Name.LocalName == "Project")
            .Select(x => (string?)x.Attribute("Path"))
            .Where(x => x != null && x.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            .Select(x => Path.GetFullPath(Path.Combine(folder, x!.Replace('\\', Path.DirectorySeparatorChar))))
            .ToList();
    }

    private static IEnumerable<string> ReadSln(string path)
    {
        var folder = Path.GetDirectoryName(path)!;
        var text = File.ReadAllText(path);
        return SlnProject.Matches(text)
            .Select(x => Path.GetFullPath(Path.Combine(folder, x.Groups["path"].Value.Replace('\\', Path.DirectorySeparatorChar))))
            .ToList();
    }

    private static List<string> FindCatalogFiles(ProjectFile project)
    {
        // The .pot and .po files sgx would keep for the project: below its folder, outside bin, obj, hidden folders and nested projects.
        var files = new List<string>();
        FindCatalogFiles(project.Directory, true, files);
        files.Sort(StringComparer.Ordinal);
        return files;
    }

    private static void FindCatalogFiles(string folder, bool isRoot, List<string> files)
    {
        if (!isRoot && System.IO.Directory.GetFiles(folder, "*.csproj").Length != 0)
        {
            return;
        }

        foreach (var file in System.IO.Directory.GetFiles(folder))
        {
            var name = Path.GetFileName(file);
            if (name.EndsWith(".pot", StringComparison.OrdinalIgnoreCase)
                || (name.EndsWith(".po", StringComparison.OrdinalIgnoreCase) && !name.EndsWith(".delta.po", StringComparison.OrdinalIgnoreCase) && !name.EndsWith(".rej.po", StringComparison.OrdinalIgnoreCase)))
            {
                files.Add(file);
            }
        }

        foreach (var child in System.IO.Directory.GetDirectories(folder))
        {
            var name = Path.GetFileName(child);
            if (!SkippedFolders.Contains(name) && !name.StartsWith('.'))
            {
                FindCatalogFiles(child, false, files);
            }
        }
    }

    private static void AddSourceFiles(string folder, bool isRoot, List<string> files)
    {
        if (!isRoot && System.IO.Directory.GetFiles(folder, "*.csproj").Length != 0)
        {
            return;
        }

        foreach (var file in System.IO.Directory.GetFiles(folder))
        {
            var extension = Path.GetExtension(file);
            if (string.Equals(extension, ".cs", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".xaml", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".axaml", StringComparison.OrdinalIgnoreCase))
            {
                files.Add(file);
            }
        }

        foreach (var child in System.IO.Directory.GetDirectories(folder))
        {
            if (!SkippedFolders.Contains(Path.GetFileName(child)))
            {
                AddSourceFiles(child, false, files);
            }
        }
    }
}
