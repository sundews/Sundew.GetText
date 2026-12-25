// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtractionRun.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Sundew.GetText.Extractor.Extraction.CSharp;
using Sundew.GetText.Extractor.Extraction.Xaml;
using Sundew.GetText.Extractor.Inputs;
using Sundew.GetText.Generator.Analysis;

/// <summary>
/// Extracts the texts of the projects in scope and groups them by domain.
/// </summary>
internal static class ExtractionRun
{
    /// <summary>
    /// Extracts the texts of projects.
    /// </summary>
    /// <param name="projects">The projects in scope.</param>
    /// <param name="allProjects">Every project the inputs name, so the projects a project references can be followed.</param>
    /// <param name="options">The options.</param>
    /// <param name="diagnostics">The list the diagnostics are added to.</param>
    /// <param name="suppressions">The suppressions the projects are added to, so the diagnostics can be filtered at the end.</param>
    /// <returns>The templates, one per domain, in the order the domains were first seen.</returns>
    public static List<DomainTemplate> Extract(IReadOnlyList<ProjectFile> projects, IReadOnlyList<ProjectFile> allProjects, ExtractOptions options, List<SgxDiagnostic> diagnostics, Suppressions suppressions)
    {
        var parsed = new List<(ProjectFile Project, CSharpProject CSharp, List<string> Xaml, string Domain)>();
        foreach (var project in projects)
        {
            var files = InputResolver.GetSourceFiles(project);
            var csharp = CSharpProject.Parse(files.Where(x => x.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)), diagnostics);
            var xaml = files.Where(x => !x.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)).ToList();
            suppressions.Add(project, csharp.Trees, xaml.Concat(project.Aliases.Select(x => x.Path)));
            parsed.Add((project, csharp, xaml, csharp.DeclaredDomain ?? project.AssemblyName));
        }

        var owners = new ExtensionOwners(parsed.Select(x => (x.Project, x.Domain, x.Xaml.Count != 0)), allProjects);
        var templates = new Dictionary<string, DomainTemplate>(StringComparer.Ordinal);
        var result = new List<DomainTemplate>();
        foreach (var (project, _, _, domain) in parsed)
        {
            if (templates.TryGetValue(domain, out var existing))
            {
                diagnostics.Add(SgxDiagnostics.Create(SgxDiagnostics.SharedDomain, project.Path, 1, 1, "the domain '" + domain + "' is also the domain of another project; its texts go to " + existing.PotPath));
                continue;
            }

            var template = new DomainTemplate(domain, CatalogFolders.GetPotPath(project, domain, options.Catalogs));
            templates.Add(domain, template);
            result.Add(template);
        }

        foreach (var (project, csharp, xaml, domain) in parsed)
        {
            var projectAliases = GetProjectAliases(project, diagnostics, out var generated);
            var aliases = Aliases.Merge(projectAliases, options.Aliases);
            var texts = ExtractProject(project, csharp, xaml, (x, platform) => owners.Find(project, x, platform), diagnostics, aliases, generated);
            foreach (var text in texts)
            {
                var textDomain = text.Domain ?? domain;
                if (templates.TryGetValue(textDomain, out var template))
                {
                    template.Texts.Add(text);
                    continue;
                }

                if (!options.ForeignDomains)
                {
                    diagnostics.Add(SgxDiagnostics.Create(SgxDiagnostics.ForeignDomain, text.Path, text.Line, 1, "no input project owns the domain '" + textDomain + "'; '" + text.Id + "' is not extracted (--foreign-domains writes it next to this project's .pot)"));
                    continue;
                }

                template = new DomainTemplate(textDomain, Path.Combine(Path.GetDirectoryName(templates[domain].PotPath)!, textDomain + ".pot"));
                templates.Add(textDomain, template);
                result.Add(template);
                template.Texts.Add(text);
            }
        }

        return result;
    }

    /// <summary>
    /// Extracts the texts of one project.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <param name="csharp">Its C#.</param>
    /// <param name="xamlFiles">Its XAML and AXAML files.</param>
    /// <param name="findOwner">Finds the project a library's extension comes from, by its XML namespace and the platform of the file.</param>
    /// <param name="diagnostics">The list the diagnostics are added to.</param>
    /// <param name="aliases">The project's aliases: the user's own wrapper methods, by name.</param>
    /// <param name="generated">The names of the aliases whose method the source generator writes.</param>
    /// <returns>The texts; a text with a <see langword="null"/> domain is in the project's.</returns>
    public static List<ExtractedText> ExtractProject(ProjectFile project, CSharpProject csharp, IEnumerable<string> xamlFiles, Func<string, XamlPlatformKind, ExtensionOwner> findOwner, List<SgxDiagnostic> diagnostics, IReadOnlyDictionary<string, AliasKind> aliases, IReadOnlySet<string> generated)
    {
        var texts = new List<ExtractedText>();
        var csharpExtractor = new CSharpExtractor(csharp, texts, diagnostics, aliases, generated);
        var enums = new List<EnumText>();
        foreach (var tree in csharp.Trees)
        {
            csharpExtractor.Extract(tree);
            enums.AddRange(EnumReader.Read(tree, csharp, diagnostics));
        }

        var xamlExtractor = new XamlExtractor(findOwner, texts, diagnostics);
        foreach (var file in xamlFiles)
        {
            var text = File.ReadAllText(file, Encoding.UTF8);
            xamlExtractor.Extract(file, text, XamlExtractor.GetPlatform(file, text, project.UseWpf, project.UseWinUI));
        }

        AddEnumTexts(texts, enums, csharpExtractor.EnumLookups.Concat(xamlExtractor.EnumLookups).Select(x => x.Context));
        return texts;
    }

    /// <summary>
    /// Gets the valid <c>SundewGetTextAlias</c> items of a project, reporting the others.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <param name="diagnostics">The list the diagnostics are added to.</param>
    /// <param name="generated">The names of those whose method the source generator writes.</param>
    /// <returns>The aliases.</returns>
    public static List<KeyValuePair<string, AliasKind>> GetProjectAliases(ProjectFile project, List<SgxDiagnostic> diagnostics, out HashSet<string> generated)
    {
        var aliases = new List<KeyValuePair<string, AliasKind>>();
        generated = new HashSet<string>(StringComparer.Ordinal);
        foreach (var alias in project.Aliases)
        {
            if (Aliases.TryParse(alias.Include, alias.As, true, out var name, out var kind, out var problem))
            {
                if (Aliases.TryParseGenerate(alias.Generate) is not { } isGenerated)
                {
                    diagnostics.Add(SgxDiagnostics.Create(SgxDiagnostics.InvalidAlias, alias.Path, alias.Line, alias.Column, "the alias '" + name + "' has Generate '" + alias.Generate + "': write true or false; no method is generated for it"));
                }
                else if (isGenerated)
                {
                    generated.Add(name);
                }

                var first = aliases.FindIndex(x => x.Key == name);
                if (first < 0)
                {
                    aliases.Add(new KeyValuePair<string, AliasKind>(name, kind));
                }
                else if (aliases[first].Value != kind)
                {
                    diagnostics.Add(SgxDiagnostics.Create(SgxDiagnostics.InvalidAlias, alias.Path, alias.Line, alias.Column, "the alias '" + name + "' is declared again, with the shape " + kind + "; the first, with " + aliases[first].Value + ", is used"));
                }

                continue;
            }

            diagnostics.Add(SgxDiagnostics.Create(SgxDiagnostics.InvalidAlias, alias.Path, alias.Line, alias.Column, problem + "; it is ignored"));
        }

        return aliases;
    }

    /// <summary>
    /// Adds the texts of a project's <c>[LocalizedEnum]</c> enums, under their own context and under every context they are looked up with.
    /// </summary>
    /// <param name="texts">The list the texts are added to.</param>
    /// <param name="enums">The enum texts.</param>
    /// <param name="lookupContexts">The contexts of <c>EnumText</c>, <c>GetEnumString</c> and XAML <c>Value=</c> with <c>Context=</c>.</param>
    public static void AddEnumTexts(List<ExtractedText> texts, List<EnumText> enums, IEnumerable<string> lookupContexts)
    {
        foreach (var text in enums)
        {
            texts.Add(new ExtractedText(null, text.Context, text.Text, null, false, text.Path, text.Line, Array.Empty<string>()));
        }

        foreach (var context in lookupContexts.Distinct(StringComparer.Ordinal))
        {
            foreach (var text in enums)
            {
                if (!string.Equals(text.Context, context, StringComparison.Ordinal))
                {
                    texts.Add(new ExtractedText(null, context, text.Text, null, false, text.Path, text.Line, Array.Empty<string>()));
                }
            }
        }
    }
}
