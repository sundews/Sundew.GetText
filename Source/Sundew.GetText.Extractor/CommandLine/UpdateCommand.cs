// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UpdateCommand.cs" company="Sundews">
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
using Sundew.GetText.Extractor.Gettext;
using Sundew.GetText.Extractor.Inputs;
using Sundew.GetText.Extractor.Po;

/// <summary>
/// Runs <c>sgx update</c>: per .po, msgmerge with the fixed options (and <c>--no-fuzzy-matching</c> when given), then the length-ratio guard and the placeholder-only
/// rename on msgmerge's new fuzzy guesses, then a write only when the bytes differ, so an update with no real change leaves every file
/// untouched. With <c>--remove-obsolete</c> the obsolete entries are removed last, those the guard put back included.
/// </summary>
internal static class UpdateCommand
{
    /// <summary>
    /// Runs the verb.
    /// </summary>
    /// <param name="verb">The verb.</param>
    /// <param name="environment">The environment.</param>
    /// <returns>The exit code.</returns>
    public static async Task<int> RunAsync(UpdateVerb verb, SgxEnvironment environment)
    {
        var catalogs = CatalogResolver.Resolve(verb.Inputs, verb.Pot, verb.PoFiles, verb.Projects, environment, verb.Verbose);
        var missing = catalogs.Where(x => x.PoPaths.Count > 0 && (x.PotPath is null || !File.Exists(x.PotPath))).ToList();
        if (missing.Count > 0)
        {
            throw new SgxInputException(string.Join(
                Environment.NewLine,
                missing.Select(x => "no template for " + string.Join(", ", x.PoPaths) + (x.PotPath is null ? string.Empty : ": " + x.PotPath + " does not exist") + " (run sgx extract, or pass --pot).")));
        }

        // Every input is read before a tool runs, so a broken file stops the run before anything is written.
        var work = new List<(string Po, string Pot, byte[] Bytes, PoFile Before)>();
        foreach (var catalog in catalogs)
        {
            if (catalog.PoPaths.Count == 0)
            {
                if (verb.Verbose && catalog.PotPath != null)
                {
                    environment.Output.WriteLine("No .po files: " + catalog.PotPath);
                }

                continue;
            }

            InputFiles.Read(catalog.PotPath!);
            foreach (var po in catalog.PoPaths)
            {
                var bytes = InputFiles.ReadBytes(po);
                work.Add((po, catalog.PotPath!, bytes, InputFiles.Read(po, bytes)));
            }
        }

        if (work.Count == 0)
        {
            environment.Output.WriteLine("Nothing to update: no .po files found.");
            return ExitCodes.Success;
        }

        var runner = await GettextSetup.LocateAsync("update", verb.Gettext, verb.Timeout, verb.Verbose, environment).ConfigureAwait(false);
        if (runner is null)
        {
            return ExitCodes.GettextNotFound;
        }

        var exitCode = ExitCodes.Success;
        foreach (var (po, pot, bytes, before) in work)
        {
            var result = await runner.MergeAsync(po, pot, !verb.NoFuzzyMatching).ConfigureAwait(false);
            if (result.ExitCode != 0 || result.Output is null)
            {
                exitCode = Math.Max(exitCode, GettextSetup.WriteFailure(result, GettextRunner.MsgMerge, po, environment));
                continue;
            }

            GettextSetup.WriteMessages(result.Messages, environment);
            PoFile merged;
            try
            {
                merged = InputFiles.Read(po + " (msgmerge's output)", result.Output);
            }
            catch (SgxInputException exception)
            {
                environment.Error.WriteLine("sgx: " + exception.Message);
                exitCode = Math.Max(exitCode, ExitCodes.GettextFailed);
                continue;
            }

            var layoutDiffers = verb.Verbose && !PoWriter.GetBytes(merged).AsSpan().SequenceEqual(result.Output);
            var changes = MergePostProcessor.Process(before, merged);
            var removedObsolete = verb.RemoveObsolete ? merged.Entries.RemoveAll(x => x.IsObsolete) : 0;
            var isChanged = changes.HasChanges || removedObsolete > 0;
            if (layoutDiffers)
            {
                environment.Output.WriteLine(isChanged
                    ? "Note: sgx's PO writer lays out msgmerge's output of " + po + " differently; the guard, a rename or --remove-obsolete changed it, so sgx's bytes are written."
                    : "Note: sgx's PO writer lays out msgmerge's output of " + po + " differently; msgmerge's bytes are kept.");
            }

            var output = isChanged ? PoWriter.GetBytes(merged) : result.Output;
            if (InputFiles.IsSameText(bytes, output))
            {
                environment.Output.WriteLine("Unchanged: " + po);
                continue;
            }

            var summary = Summarize(before, merged, changes);
            if (verb.RemoveObsolete)
            {
                summary += string.Create(CultureInfo.InvariantCulture, $" removed-obsolete:{removedObsolete}");
            }

            if (verb.Check)
            {
                environment.Output.WriteLine("Would update: " + po + " " + summary);
                exitCode = Math.Max(exitCode, ExitCodes.Findings);
                continue;
            }

            try
            {
                InputFiles.Write(po, InputFiles.MatchLineEnds(output, bytes));
            }
            catch (SgxInputException exception)
            {
                environment.Error.WriteLine("sgx: " + exception.Message);
                exitCode = Math.Max(exitCode, ExitCodes.Usage);
                continue;
            }

            environment.Output.WriteLine("Updated: " + po + " " + summary);
        }

        return exitCode;
    }

    /// <summary>
    /// Summarizes an update: <c>+new ~fuzzy -obsolete guard:n rename:n</c>, where new are keys the .po did not have, fuzzy are entries that
    /// became fuzzy, and obsolete are keys that left.
    /// </summary>
    /// <param name="before">The .po before.</param>
    /// <param name="after">The .po after.</param>
    /// <param name="changes">The post-processing changes.</param>
    /// <returns>The summary.</returns>
    public static string Summarize(PoFile before, PoFile after, MergeChanges changes)
    {
        var beforeActive = new Dictionary<PoKey, PoEntry>();
        foreach (var entry in before.Entries.Where(x => !x.IsObsolete))
        {
            beforeActive.TryAdd(entry.Key, entry);
        }

        var afterActive = after.Entries.Where(x => !x.IsObsolete).ToList();
        var afterKeys = new HashSet<PoKey>(afterActive.Select(x => x.Key));
        var added = afterActive.Count(x => !beforeActive.ContainsKey(x.Key));
        var fuzzy = afterActive.Count(x => IsFuzzy(x) && !(beforeActive.TryGetValue(x.Key, out var old) && IsFuzzy(old)));
        var removed = beforeActive.Keys.Count(x => !afterKeys.Contains(x));
        return string.Create(
            CultureInfo.InvariantCulture,
            $"+{added} ~{fuzzy} -{removed} guard:{changes.Guarded} rename:{changes.Renamed}");
    }

    private static bool IsFuzzy(PoEntry entry)
    {
        return entry.IsFuzzy && entry.Translations.Count > 0 && entry.Translations[0].Length > 0;
    }
}
