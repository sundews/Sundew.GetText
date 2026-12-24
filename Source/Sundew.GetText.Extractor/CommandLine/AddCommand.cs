// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AddCommand.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.CommandLine;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Sundew.GetText.Extractor.Extraction;
using Sundew.GetText.Extractor.Inputs;
using Sundew.GetText.Extractor.Languages;
using Sundew.GetText.Extractor.Po;

/// <summary>
/// Runs <c>sgx add</c>: a .po for each language from every .pot in scope, beside the languages the .pot has. It needs no gettext tools.
/// Every input is checked before the first file is written, and a .po that exists is never changed.
/// </summary>
internal static class AddCommand
{
    /// <summary>
    /// Runs the verb.
    /// </summary>
    /// <param name="verb">The verb.</param>
    /// <param name="environment">The environment.</param>
    /// <returns>The exit code.</returns>
    public static Task<int> RunAsync(AddVerb verb, SgxEnvironment environment)
    {
        var po = verb.Inputs.FirstOrDefault(x => x.EndsWith(".po", StringComparison.OrdinalIgnoreCase));
        if (po != null)
        {
            throw new SgxInputException("--input " + po + ": a language is made from a .pot; name a solution, project, folder or .pot.");
        }

        var languages = ParseLanguages(verb.Languages);
        if (verb.PluralForms != null && languages.Count > 1)
        {
            throw new SgxInputException("--plural-forms is the rule of one language; add " + string.Join(", ", languages.Select(x => x.Name)) + " one at a time.");
        }

        var pluralForms = verb.PluralForms is null ? null : PluralFormsOption.Parse(verb.PluralForms);
        var revisionDate = TemplateWriter.GetCreationDate(null, environment);
        var templates = FindTemplates(verb, environment);

        // Every .po is built before the first is written, so a broken .pot or a language without a rule leaves everything as it is.
        var existing = new List<string>();
        var work = new List<(string Path, byte[] Bytes)>();
        var withoutRule = new HashSet<LanguageName>();
        foreach (var (potPath, poPaths, isProject) in templates)
        {
            var template = InputFiles.Read(potPath);
            var layout = CatalogLayout.Read(potPath, poPaths);
            foreach (var language in languages)
            {
                // Without the project, a da.po beside several .pot files may be of this one, and an empty da/App.po would hide its translations.
                var existingPath = layout.FindPo(language) ?? (isProject ? null : layout.FindPoBeside(language));
                if (existingPath != null)
                {
                    existing.Add(existingPath);
                    continue;
                }

                var rule = pluralForms ?? PluralFormsTable.Find(language);
                if (rule is null)
                {
                    withoutRule.Add(language);
                    continue;
                }

                var file = NewCatalog.Create(template, Path.GetFileNameWithoutExtension(potPath), language, rule, revisionDate);
                work.Add((layout.GetPoPath(language), PoWriter.GetBytes(file)));
            }
        }

        if (withoutRule.Count > 0)
        {
            throw new SgxInputException("no plural rule is known for " + string.Join(", ", withoutRule.Select(x => x.Name)) + ": " + (languages.Count == 1 ? "give it" : withoutRule.Count == 1 ? "add it on its own" : "add each on its own") + " with --plural-forms \"nplurals=...; plural=...;\", such as \"nplurals=2; plural=(n != 1);\".");
        }

        foreach (var path in existing.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            environment.Output.WriteLine("Exists, left alone: " + path);
        }

        var exitCode = ExitCodes.Success;
        var written = 0;
        foreach (var (path, bytes) in work)
        {
            if (!verb.DryRun && !InputFiles.TryRun(() => InputFiles.Write(path, bytes), environment))
            {
                exitCode = ExitCodes.Usage;
                continue;
            }

            written++;
            environment.Output.WriteLine((verb.DryRun ? "Would write: " : "Wrote: ") + path);
        }

        if (written > 0 && !verb.DryRun)
        {
            environment.Output.WriteLine("Next: translate the empty msgstr lines, then build, or run sgx compile.");
        }

        return Task.FromResult(exitCode);
    }

    private static List<LanguageName> ParseLanguages(IReadOnlyList<string> values)
    {
        // Every wrong name is reported, not only the first.
        var languages = new List<LanguageName>();
        var problems = new List<string>();
        foreach (var value in values)
        {
            try
            {
                var language = LanguageName.Parse(value);
                if (!languages.Contains(language))
                {
                    languages.Add(language);
                }
            }
            catch (SgxInputException exception)
            {
                problems.Add(exception.Message);
            }
        }

        return problems.Count == 0 ? languages : throw new SgxInputException(string.Join(Environment.NewLine, problems));
    }

    private static List<(string PotPath, List<string> PoPaths, bool IsProject)> FindTemplates(AddVerb verb, SgxEnvironment environment)
    {
        // A .pot that is found through two inputs, such as itself and its project, is one template with the languages of both.
        var catalogs = CatalogResolver.Resolve(verb.Inputs, null, Array.Empty<string>(), verb.Projects, environment, verb.Verbose)
            .GroupBy(x => x.PotPath!, StringComparer.OrdinalIgnoreCase)
            .Select(x => (PotPath: x.Key, PoPaths: x.SelectMany(catalog => catalog.PoPaths).ToList(), IsProject: x.Any(catalog => catalog.PotSource == TemplateSource.Project)))
            .ToList();
        if (catalogs.Count == 0)
        {
            throw new SgxInputException(DescribeNoProject(verb, environment));
        }

        var templates = catalogs.Where(x => File.Exists(x.PotPath)).ToList();
        var missing = catalogs.Select(x => x.PotPath).Where(x => !File.Exists(x)).ToList();
        if (templates.Count == 0)
        {
            throw new SgxInputException("no .pot found (" + string.Join(", ", missing) + "): run sgx extract first, or name the .pot with --input.");
        }

        if (verb.Verbose)
        {
            // A project without texts has no .pot, which is no error.
            foreach (var path in missing)
            {
                environment.Output.WriteLine("No .pot (run sgx extract if the project has texts): " + path);
            }
        }

        return templates;
    }

    private static string DescribeNoProject(AddVerb verb, SgxEnvironment environment)
    {
        if (verb.Projects.Count > 0)
        {
            return "no .pot found: no project in scope matches --project " + string.Join(" ", verb.Projects) + ".";
        }

        // A folder stands for its projects, not for the .pot files in it, so those have to be named.
        var inputs = verb.Inputs.Count == 0 ? new[] { "." } : verb.Inputs;
        var template = inputs
            .Where(x => Directory.Exists(environment.GetFullPath(x)))
            .SelectMany(x => Directory.GetFiles(environment.GetFullPath(x), "*.pot").Order(StringComparer.Ordinal).Select(pot => x == "." ? Path.GetFileName(pot) : Path.Combine(x, Path.GetFileName(pot))))
            .FirstOrDefault();
        return "no project in scope in " + string.Join(", ", inputs.Select(x => x == "." ? "the current folder" : x)) + ": "
            + (template is null ? "name a solution, a project, a folder with projects or a .pot with --input." : "name the .pot instead, such as --input " + template + ".");
    }
}
