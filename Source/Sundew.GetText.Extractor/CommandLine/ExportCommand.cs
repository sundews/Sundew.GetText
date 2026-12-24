// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExportCommand.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.CommandLine;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Sundew.GetText.Extractor.Delta;
using Sundew.GetText.Extractor.Inputs;
using Sundew.GetText.Extractor.Languages;
using Sundew.GetText.Extractor.Po;

/// <summary>
/// Runs <c>sgx export</c>: per .po, the untranslated and fuzzy entries into <c>&lt;name&gt;.delta.po</c> and the manifest
/// <c>&lt;name&gt;.delta.json</c>, next to the .po or in <c>--output</c>. A .po with nothing to translate writes no delta
/// and deletes an old delta of that name, so a stale delta is never sent to a translator.
/// </summary>
internal static class ExportCommand
{
    /// <summary>
    /// Runs the verb.
    /// </summary>
    /// <param name="verb">The verb.</param>
    /// <param name="environment">The environment.</param>
    /// <returns>The exit code.</returns>
    public static Task<int> RunAsync(ExportVerb verb, SgxEnvironment environment)
    {
        var catalogs = CatalogResolver.Resolve(verb.Inputs, null, verb.PoFiles, verb.Projects, environment, verb.Verbose);
        var outputFolder = verb.Output is null ? null : environment.GetFullPath(verb.Output);

        // Every .po is read, and every output path known, before anything is written.
        var work = new List<(string Po, PoFile File, string Delta)>();
        var deltas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var po in catalogs.SelectMany(x => x.PoPaths))
        {
            if (string.Equals(Path.GetExtension(po), ".pot", StringComparison.OrdinalIgnoreCase))
            {
                throw new SgxInputException(po + " is a template, not a translation: export the .po files made from it (sgx update creates their entries).");
            }

            var file = InputFiles.Read(po);
            var language = file.HeaderFields.Get("Language") ?? DeltaPaths.GetName(po);
            if (verb.Languages.Count > 0 && !verb.Languages.Any(x => IsLanguage(x, language)))
            {
                continue;
            }

            var delta = DeltaPaths.GetDeltaPath(outputFolder ?? Path.GetDirectoryName(po)!, po);
            if (!deltas.Add(delta))
            {
                throw new SgxInputException("two .po files would be exported to " + delta + "; export them to different folders with --output.");
            }

            work.Add((po, file, delta));
        }

        if (work.Count == 0)
        {
            environment.Output.WriteLine("Nothing to export: no .po files found" + (verb.Languages.Count > 0 ? " for " + string.Join(", ", verb.Languages) : string.Empty) + ".");
            return Task.FromResult(ExitCodes.Success);
        }

        var exitCode = ExitCodes.Success;
        foreach (var (po, file, delta) in work)
        {
            var manifestPath = DeltaPaths.GetManifestPath(delta);
            var manifestPo = Path.GetRelativePath(Path.GetDirectoryName(manifestPath)!, po).Replace('\\', '/');
            var export = DeltaExporter.Export(file, manifestPo);
            if (export is null)
            {
                environment.Output.WriteLine(po + ": nothing to translate");
                foreach (var stale in new[] { delta, manifestPath }.Where(File.Exists))
                {
                    if (!InputFiles.TryRun(() => InputFiles.Delete(stale), environment))
                    {
                        exitCode = Math.Max(exitCode, ExitCodes.Usage);
                        continue;
                    }

                    environment.Output.WriteLine("Deleted the earlier delta: " + stale);
                }

                continue;
            }

            var deltaBytes = PoWriter.GetBytes(export.Delta);
            var replaces = File.Exists(delta) && !InputFiles.IsSameText(InputFiles.ReadBytes(delta), deltaBytes);
            if (!InputFiles.TryRun(() => InputFiles.WriteTextIfChanged(delta, deltaBytes), environment)
                || !InputFiles.TryRun(() => InputFiles.WriteTextIfChanged(manifestPath, export.Manifest.ToBytes()), environment))
            {
                exitCode = Math.Max(exitCode, ExitCodes.Usage);
                continue;
            }

            if (replaces)
            {
                environment.Output.WriteLine("Note: " + delta + " replaced an earlier delta; a copy of the earlier one can only be imported with its own manifest.");
            }

            environment.Output.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"Exported: {delta} ({export.Untranslated + export.Fuzzy} entries: {export.Untranslated} untranslated, {export.Fuzzy} fuzzy; words: {export.NewWords} new, {export.FuzzyWords} fuzzy)"));
            if (verb.Verbose)
            {
                foreach (var entry in export.Manifest.Entries)
                {
                    environment.Output.WriteLine("  " + (entry.Fuzzy ? "fuzzy        " : "untranslated ") + DeltaImporter.Describe(entry.Key));
                }
            }
        }

        return Task.FromResult(exitCode);
    }

    private static bool IsLanguage(string value, string language)
    {
        // The header has gettext's spelling, pt_BR or zh_CN; the .NET name of the language, pt-BR or zh-Hans, is accepted too.
        return string.Equals(value, language, StringComparison.OrdinalIgnoreCase)
            || string.Equals(LanguageName.GetGettextName(value), language.Replace('-', '_'), StringComparison.OrdinalIgnoreCase);
    }
}
