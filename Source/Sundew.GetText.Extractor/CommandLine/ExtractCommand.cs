// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtractCommand.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.CommandLine;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Sundew.GetText.Extractor.Extraction;
using Sundew.GetText.Extractor.Extraction.CSharp;
using Sundew.GetText.Extractor.Inputs;
using Sundew.GetText.Generator.Analysis;

/// <summary>
/// Runs <c>sgx extract</c>.
/// </summary>
internal static class ExtractCommand
{
    /// <summary>
    /// Runs the verb.
    /// </summary>
    /// <param name="verb">The verb.</param>
    /// <param name="environment">The environment.</param>
    /// <returns>The exit code.</returns>
    public static Task<int> RunAsync(ExtractVerb verb, SgxEnvironment environment)
    {
        var location = verb.Location.ToLowerInvariant() switch
        {
            "full" => ReferenceLocation.Full,
            "file" => ReferenceLocation.File,
            "never" => ReferenceLocation.Never,
            _ => throw new SgxInputException("--location must be full, file or never, not '" + verb.Location + "'."),
        };
        var creationDate = TemplateWriter.GetCreationDate(verb.CreationDate, environment);
        var aliases = ParseAliases(verb.Aliases, environment);
        ResolvedInputs inputs;
        try
        {
            inputs = InputResolver.Resolve(verb.Inputs, verb.Projects, environment);
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or System.Xml.XmlException or UnauthorizedAccessException)
        {
            throw new SgxInputException(exception.Message, exception);
        }

        inputs.WriteNotes(verb.Verbose, environment);
        if (inputs.Projects.Count == 0)
        {
            foreach (var diagnostic in inputs.Diagnostics)
            {
                environment.Error.WriteLine(diagnostic.ToString());
            }

            throw new SgxInputException("no project in scope: a project is extracted when it references Sundew.GetText, is not a test project and does not set SundewGetTextExtract to false.");
        }

        var diagnostics = new List<SgxDiagnostic>(inputs.Diagnostics);
        var suppressions = new Suppressions();
        var templates = ExtractionRun.Extract(inputs.Projects, inputs.AllProjects, new ExtractOptions(verb.Catalogs, verb.ForeignDomains, aliases), diagnostics, suppressions);
        var changed = new List<string>();
        var failed = false;
        foreach (var template in templates)
        {
            var folder = Path.GetDirectoryName(template.PotPath)!;
            var bytes = TemplateWriter.Render(template.PotPath, date => CatalogBuilder.Build(template.Domain, template.Texts, folder, location, date, diagnostics), creationDate);
            if (bytes is null)
            {
                // No bytes for a .pot that does not exist: the domain has no texts, and an empty .pot is written only when one existed.
                environment.Output.WriteLine((File.Exists(template.PotPath) ? "Unchanged: " : "No texts (no .pot written): ") + template.PotPath);
                continue;
            }

            changed.Add(template.PotPath);
            if (verb.Check)
            {
                environment.Output.WriteLine("Would change: " + template.PotPath);
                continue;
            }

            try
            {
                InputFiles.Write(template.PotPath, bytes);
            }
            catch (SgxInputException exception)
            {
                environment.Error.WriteLine("sgx: " + exception.Message);
                failed = true;
                continue;
            }

            environment.Output.WriteLine("Wrote: " + template.PotPath);
        }

        // Builders run twice for a changed file: report each diagnostic once, unless the project suppresses it (#pragma warning, NoWarn).
        var distinct = suppressions.Apply(diagnostics.Distinct());
        foreach (var diagnostic in distinct)
        {
            if (diagnostic.Level != SgxDiagnosticLevel.Info || verb.Verbose)
            {
                environment.Error.WriteLine(diagnostic.ToString());
            }
        }

        if (verb.Report != null)
        {
            WriteReport(environment.GetFullPath(verb.Report), templates, distinct);
        }

        if (failed)
        {
            return Task.FromResult(ExitCodes.Usage);
        }

        if (distinct.Any(x => x.Level == SgxDiagnosticLevel.Error))
        {
            return Task.FromResult(ExitCodes.Findings);
        }

        return Task.FromResult(verb.Check && changed.Count > 0 ? ExitCodes.Findings : ExitCodes.Success);
    }

    private static List<KeyValuePair<string, AliasKind>> ParseAliases(IReadOnlyList<string> values, SgxEnvironment environment)
    {
        // --alias Tr=L LC=Translate: a usage error when a value cannot be used, as for the other options.
        var aliases = new List<KeyValuePair<string, AliasKind>>();
        foreach (var value in values)
        {
            var separator = value.IndexOf('=', StringComparison.Ordinal);
            var left = separator < 0 ? value.Trim() : value.Substring(0, separator).Trim();
            var right = separator < 0 ? null : value.Substring(separator + 1).Trim();
            if (!Aliases.TryParse(left, right, false, out var name, out var kind, out var problem))
            {
                var isInput = separator < 0 && (value.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) || value.EndsWith(".sln", StringComparison.OrdinalIgnoreCase) || value.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase) || Directory.Exists(environment.GetFullPath(value)));
                throw new SgxInputException("--alias " + value + ": " + problem + " (write --alias Name=L, LC, LN or LNC, or the other way round" + (isInput ? "; an input goes before --alias" : string.Empty) + ").");
            }

            var first = aliases.FindIndex(x => x.Key == name);
            if (first >= 0 && aliases[first].Value != kind)
            {
                throw new SgxInputException("--alias " + value + ": the alias '" + name + "' is already given as " + name + "=" + aliases[first].Value + "; an alias has one shape.");
            }

            aliases.Add(new KeyValuePair<string, AliasKind>(name, kind));
        }

        return aliases;
    }

    private static void WriteReport(string path, List<DomainTemplate> templates, List<SgxDiagnostic> diagnostics)
    {
        // One line per usage and per diagnostic, tab-separated, with tabs and line breaks escaped.
        var builder = new StringBuilder();
        builder.Append("kind\tpath\tline\tdomain\tmsgctxt\tmsgid\tmsgid_plural\tformatted\n");
        foreach (var template in templates)
        {
            foreach (var text in template.Texts.OrderBy(x => x.Path, StringComparer.Ordinal).ThenBy(x => x.Line))
            {
                builder.Append("usage\t").Append(text.Path).Append('\t').Append(text.Line).Append('\t').Append(template.Domain).Append('\t')
                    .Append(Escape(text.Context)).Append('\t').Append(Escape(text.Id)).Append('\t').Append(Escape(text.IdPlural)).Append('\t')
                    .Append(text.IsFormatted ? "true" : "false").Append('\n');
            }
        }

        foreach (var diagnostic in diagnostics)
        {
            builder.Append("diagnostic\t").Append(diagnostic.Path).Append('\t').Append(diagnostic.Line).Append('\t').Append(diagnostic.Id).Append('\t')
                .Append(diagnostic.LevelText).Append('\t').Append(Escape(diagnostic.Message)).Append("\t\t\n");
        }

        InputFiles.Write(path, new UTF8Encoding(false).GetBytes(builder.ToString()));
    }

    private static string Escape(string? value)
    {
        return value is null ? string.Empty : value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\t", "\\t", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal).Replace("\r", "\\r", StringComparison.Ordinal);
    }
}
