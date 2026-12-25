// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StatsCommand.cs" company="Sundews">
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
using System.Text.Json;
using System.Threading.Tasks;
using Sundew.GetText.Extractor.Gettext;
using Sundew.GetText.Extractor.Inputs;
using Sundew.GetText.Extractor.Po;
using Sundew.GetText.Extractor.Stats;

/// <summary>
/// Runs <c>sgx stats</c>: counts per .po from sgx's reader; with a template (<c>--pot</c>, a .pot input, or the domain .pot
/// of a project input) a .po that is out of step fails (exit 1); <c>--check</c> also runs <c>msgfmt -c</c> on every .po,
/// and checks the .NET formats in the translations.
/// </summary>
internal static class StatsCommand
{
    /// <summary>
    /// Runs the verb.
    /// </summary>
    /// <param name="verb">The verb.</param>
    /// <param name="environment">The environment.</param>
    /// <returns>The exit code.</returns>
    public static async Task<int> RunAsync(StatsVerb verb, SgxEnvironment environment)
    {
        var catalogs = CatalogResolver.Resolve(verb.Inputs, verb.Pot, verb.PoFiles, verb.Projects, environment, verb.Verbose);
        var templates = new Dictionary<string, PoFile>(StringComparer.OrdinalIgnoreCase);
        var reports = new List<PoReport>();
        foreach (var catalog in catalogs)
        {
            var compare = catalog.PotSource is TemplateSource.Option or TemplateSource.Input or TemplateSource.Project;
            PoFile? template = null;
            if (compare && catalog.PoPaths.Count > 0 && catalog.PotPath != null && File.Exists(catalog.PotPath) && !templates.TryGetValue(catalog.PotPath, out template))
            {
                template = InputFiles.Read(catalog.PotPath);
                templates.Add(catalog.PotPath, template);
            }

            foreach (var po in catalog.PoPaths)
            {
                var file = InputFiles.Read(po);
                List<string>? differences = null;
                if (compare)
                {
                    differences = template is null
                        ? new List<string> { "no template: " + catalog.PotPath + " does not exist (run sgx extract)" }
                        : TemplateComparison.GetDifferences(file, template);
                }

                reports.Add(new PoReport(po, compare ? catalog.PotPath : null, CatalogStatistics.Compute(file), differences));
            }
        }

        var exitCode = ExitCodes.Success;
        if (verb.Check && reports.Count > 0)
        {
            var runner = await GettextSetup.LocateAsync("stats", verb.Gettext, verb.Timeout, verb.Verbose, environment).ConfigureAwait(false);
            if (runner is null)
            {
                return ExitCodes.GettextNotFound;
            }

            foreach (var report in reports)
            {
                var result = await runner.CompileAsync(report.Po).ConfigureAwait(false);
                if (result.Failure != null || result.ExitCode is not (0 or 1))
                {
                    exitCode = Math.Max(exitCode, GettextSetup.WriteFailure(result, GettextRunner.MsgFmt, report.Po, environment));
                    continue;
                }

                GettextSetup.WriteMessages(result.Messages.Where(x => x.Kind == GettextMessageKind.Error || verb.Verbose), environment);
                GettextSetup.WriteFormatProblems(result, report.Po, "error", environment);
                report.HasFormatProblems = result.FormatProblems.Count > 0;
                report.CheckPassed = result.ExitCode == 0;
            }
        }

        foreach (var report in reports)
        {
            foreach (var problem in report.Statistics.Problems)
            {
                environment.Error.WriteLine(report.Po + ": error sgx: " + problem);
            }

            foreach (var difference in report.Differences ?? new List<string>())
            {
                environment.Error.WriteLine(report.Po + ": error sgx: out of step with " + Path.GetFileName(report.Pot) + ": " + difference);
            }

            if (report.Statistics.Problems.Count > 0 || report.Differences?.Count > 0 || report.CheckPassed == false || report.HasFormatProblems)
            {
                exitCode = Math.Max(exitCode, ExitCodes.Findings);
            }
        }

        if (verb.Json)
        {
            environment.Output.Write(WriteJson(reports));
        }
        else if (reports.Count == 0)
        {
            environment.Output.WriteLine("Nothing to count: no .po files found.");
        }
        else
        {
            foreach (var report in reports)
            {
                environment.Output.WriteLine(Describe(report));
            }
        }

        return exitCode;
    }

    private static string Describe(PoReport report)
    {
        var statistics = report.Statistics;
        var text = FormattableString.Invariant(
            $"{report.Po}: {statistics.Language ?? "(no language)"}: {statistics.Translated}/{statistics.Total} translated ({statistics.Percent}%), {statistics.Fuzzy} fuzzy, {statistics.Untranslated} untranslated, {statistics.Obsolete} obsolete");
        if (report.Differences != null)
        {
            text += report.Differences.Count == 0 ? ", in step" : ", OUT OF STEP";
        }

        if (report.CheckPassed != null)
        {
            text += report.CheckPassed == true ? ", msgfmt -c passed" : ", msgfmt -c FAILED";
            text += report.HasFormatProblems ? ", formats FAILED" : string.Empty;
        }

        return text;
    }

    private static string WriteJson(List<PoReport> reports)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, NewLine = "\n" }))
        {
            writer.WriteStartArray();
            foreach (var report in reports)
            {
                var statistics = report.Statistics;
                writer.WriteStartObject();
                writer.WriteString("po", report.Po);
                writer.WriteString("language", statistics.Language);
                writer.WriteNumber("total", statistics.Total);
                writer.WriteNumber("translated", statistics.Translated);
                writer.WriteNumber("fuzzy", statistics.Fuzzy);
                writer.WriteNumber("untranslated", statistics.Untranslated);
                writer.WriteNumber("obsolete", statistics.Obsolete);
                writer.WriteNumber("percent", statistics.Percent);
                writer.WriteNumber("nplurals", statistics.PluralCount);
                WriteArray(writer, "problems", statistics.Problems);
                writer.WriteString("pot", report.Pot);
                if (report.Differences is null)
                {
                    writer.WriteNull("outOfStep");
                }
                else
                {
                    writer.WriteBoolean("outOfStep", report.Differences.Count > 0);
                }

                WriteArray(writer, "differences", report.Differences ?? new List<string>());
                if (report.CheckPassed is null)
                {
                    writer.WriteNull("checkPassed");
                }
                else
                {
                    writer.WriteBoolean("checkPassed", report.CheckPassed.Value && !report.HasFormatProblems);
                }

                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    private static void WriteArray(Utf8JsonWriter writer, string name, IReadOnlyList<string> values)
    {
        writer.WriteStartArray(name);
        foreach (var value in values)
        {
            writer.WriteStringValue(value);
        }

        writer.WriteEndArray();
    }

    private sealed class PoReport
    {
        public PoReport(string po, string? pot, CatalogStatistics statistics, List<string>? differences)
        {
            this.Po = po;
            this.Pot = pot;
            this.Statistics = statistics;
            this.Differences = differences;
        }

        public string Po { get; }

        public string? Pot { get; }

        public CatalogStatistics Statistics { get; }

        public List<string>? Differences { get; }

        public bool? CheckPassed { get; set; }

        public bool HasFormatProblems { get; set; }
    }
}
