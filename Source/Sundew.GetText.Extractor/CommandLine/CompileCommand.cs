// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CompileCommand.cs" company="Sundews">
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
using Sundew.GetText.Extractor.Gettext;
using Sundew.GetText.Extractor.Inputs;

/// <summary>
/// Runs <c>sgx compile</c> (section 11): <c>msgfmt -c --statistics</c> per .po; on success the .mo is copied next to the .po (or into
/// <c>--output</c>) only when its bytes differ (UNCONFIRMED U44); on a failed check the existing .mo is left as it is, although msgfmt
/// writes one (F7). Fuzzy entries are left out, as msgfmt does by default.
/// </summary>
internal static class CompileCommand
{
    /// <summary>
    /// Runs the verb.
    /// </summary>
    /// <param name="verb">The verb.</param>
    /// <param name="environment">The environment.</param>
    /// <returns>The exit code.</returns>
    public static async Task<int> RunAsync(CompileVerb verb, SgxEnvironment environment)
    {
        var catalogs = CatalogResolver.Resolve(verb.Inputs, null, verb.PoFiles, verb.Projects, environment, verb.Verbose);
        var outputFolder = verb.Output is null ? null : environment.GetFullPath(verb.Output);
        var targets = new List<(string Po, string Mo)>();
        var seenTargets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var po in catalogs.SelectMany(x => x.PoPaths))
        {
            var mo = GetMoPath(po, outputFolder);
            if (seenTargets.TryGetValue(mo, out var other))
            {
                throw new SgxInputException(po + " and " + other + " would both be compiled to " + mo + "; compile them with different --output folders.");
            }

            seenTargets.Add(mo, po);
            targets.Add((po, mo));
        }

        if (targets.Count == 0)
        {
            environment.Output.WriteLine("Nothing to compile: no .po files found.");
            return ExitCodes.Success;
        }

        // Each .po is read once with sgx's reader, so a file that is not a valid UTF-8 PO file is an input error before a tool runs.
        foreach (var (po, _) in targets)
        {
            InputFiles.Read(po);
        }

        var runner = await GettextSetup.LocateAsync("compile", verb.Gettext, verb.Timeout, verb.Verbose, environment).ConfigureAwait(false);
        if (runner is null)
        {
            return ExitCodes.GettextNotFound;
        }

        var exitCode = ExitCodes.Success;
        foreach (var (po, mo) in targets)
        {
            var result = await runner.CompileAsync(po).ConfigureAwait(false);
            if (result.Failure != null || result.ExitCode is not (0 or 1))
            {
                exitCode = Math.Max(exitCode, GettextSetup.WriteFailure(result, GettextRunner.MsgFmt, po, environment));
                continue;
            }

            GettextSetup.WriteMessages(result.Messages, environment);
            var statistics = result.Statistics is null ? string.Empty : " (" + result.Statistics + ")";
            if (result.ExitCode != 0 || result.Output is null)
            {
                environment.Output.WriteLine("Failed: " + po + statistics + "; " + mo + " is left as it is.");
                exitCode = Math.Max(exitCode, ExitCodes.Findings);
                continue;
            }

            var written = false;
            if (!InputFiles.TryRun(() => written = InputFiles.WriteIfChanged(mo, result.Output), environment))
            {
                // A .mo locked by a running app or a read-only checkout: the old .mo stays, the other .po files are still compiled.
                exitCode = Math.Max(exitCode, ExitCodes.Usage);
                continue;
            }

            environment.Output.WriteLine((written ? "Compiled: " : "Unchanged: ") + mo + statistics);
        }

        return exitCode;
    }

    /// <summary>
    /// Gets the .mo of a .po: the same path with <c>.mo</c>, or <c>&lt;output&gt;/&lt;name&gt;.mo</c>.
    /// </summary>
    /// <param name="poPath">The .po.</param>
    /// <param name="outputFolder">The <c>--output</c> folder, or <see langword="null"/>.</param>
    /// <returns>The full path of the .mo.</returns>
    public static string GetMoPath(string poPath, string? outputFolder)
    {
        var name = Path.GetFileNameWithoutExtension(poPath) + ".mo";
        return outputFolder is null ? Path.Combine(Path.GetDirectoryName(poPath)!, name) : Path.Combine(outputFolder, name);
    }
}
