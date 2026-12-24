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
using Sundew.GetText.Extractor.Extraction;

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
        var projectPaths = new List<(string Path, bool IsExplicit, string? Solution)>();
        var list = inputs.Count == 0 ? new[] { "." } : inputs;
        foreach (var input in list)
        {
            var path = environment.GetFullPath(input);
            if (System.IO.Directory.Exists(path))
            {
                var (solution, projects) = ResolveFolder(path);
                foreach (var project in projects)
                {
                    projectPaths.Add((project, false, solution));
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
                    projectPaths.AddRange(ReadSlnx(path).Select(x => (x, false, (string?)path)));
                    break;
                case ".sln":
                    projectPaths.AddRange(ReadSln(path).Select(x => (x, false, (string?)path)));
                    break;
                case ".csproj":
                    projectPaths.Add((path, true, null));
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
        var distinct = new List<(string Path, bool IsExplicit, string? Solution)>();
        foreach (var (projectPath, isExplicit, solution) in projectPaths)
        {
            if (!seen.Add(projectPath))
            {
                continue;
            }

            if (!File.Exists(projectPath))
            {
                throw new FileNotFoundException("The project " + projectPath + " does not exist.", projectPath);
            }

            distinct.Add((projectPath, isExplicit, solution));
        }

        var evaluated = environment.EvaluateProjects ? Evaluate(distinct, projectFilters, environment) : new Dictionary<string, (ProjectFile Project, string? Problem)>();
        foreach (var (projectPath, isExplicit, _) in distinct)
        {
            var (project, problem) = evaluated.TryGetValue(projectPath, out var result) ? result : (ProjectFile.Read(projectPath), null);

            // Said only of a project sgx would use, as the .csproj alone shows it.
            if (problem != null && (isExplicit || project.IsInScope) && !project.NoWarn.Contains(SgxDiagnostics.NotEvaluated))
            {
                resolved.Diagnostics.Add(SgxDiagnostics.Create(SgxDiagnostics.NotEvaluated, projectPath, 1, 1, "MSBuild could not evaluate the project (" + problem + "), so sgx read the .csproj alone: values from Directory.Build.props, imports and properties are not seen"));
            }

            resolved.AllProjects.Add(project);
            if (isExplicit || (project.IsInScope && Matches(project, projectFilters)))
            {
                // A project named as an input is always in scope, even one that sets SundewGetTextExtract to false.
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

    private static Dictionary<string, (ProjectFile Project, string? Problem)> Evaluate(IReadOnlyList<(string Path, bool IsExplicit, string? Solution)> projects, IReadOnlyList<string> projectFilters, SgxEnvironment environment)
    {
        // The projects --project selects, those named as inputs, and the projects they reference, round by round; the others are read as
        // XML, as nothing is extracted from them. The name of a project is that of its file, so the filter needs no evaluation.
        var byPath = projects.ToDictionary(x => x.Path, StringComparer.OrdinalIgnoreCase);
        var evaluated = new Dictionary<string, (ProjectFile Project, string? Problem)>(StringComparer.OrdinalIgnoreCase);
        var next = projects
            .Where(x => x.IsExplicit || projectFilters.Count == 0 || projectFilters.Any(glob => MatchesGlob(Path.GetFileNameWithoutExtension(x.Path), glob)))
            .Select(x => (x.Path, x.Solution))
            .ToList();
        while (next.Count != 0)
        {
            var results = ProjectEvaluator.EvaluateAsync(next, environment).GetAwaiter().GetResult();
            var references = new List<(string Path, string? Solution)>();
            foreach (var (path, _) in next)
            {
                var result = results[path];
                var project = ProjectFile.Read(path, result.Evaluation);
                evaluated[path] = (project, result.Problem);
                foreach (var reference in project.ProjectReferences)
                {
                    if (byPath.TryGetValue(reference, out var referenced) && !evaluated.ContainsKey(reference) && !references.Any(x => string.Equals(x.Path, reference, StringComparison.OrdinalIgnoreCase)))
                    {
                        references.Add((referenced.Path, referenced.Solution));
                    }
                }
            }

            next = references;
        }

        return evaluated;
    }

    private static (string? Solution, IEnumerable<string> Projects) ResolveFolder(string folder)
    {
        var solutions = System.IO.Directory.GetFiles(folder, "*.slnx");
        if (solutions.Length == 1)
        {
            return (solutions[0], ReadSlnx(solutions[0]));
        }

        var legacy = System.IO.Directory.GetFiles(folder, "*.sln");
        if (solutions.Length == 0 && legacy.Length == 1)
        {
            return (legacy[0], ReadSln(legacy[0]));
        }

        var projects = System.IO.Directory.GetFiles(folder, "*.csproj");
        if (projects.Length == 1)
        {
            return (null, projects);
        }

        var found = new List<string>();
        FindProjects(folder, found);
        found.Sort(StringComparer.Ordinal);
        return (null, found);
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
