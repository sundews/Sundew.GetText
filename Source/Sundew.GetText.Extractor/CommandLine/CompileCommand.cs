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
/// Runs <c>sgx compile</c>: <c>msgfmt -c --statistics</c> per .po; on success the .mo is copied next to the .po, or into <c>--output</c> in
/// the folders the run time looks in (<see cref="GetOutputMoPath"/>), only when its bytes differ; on a failed check the existing .mo is left
/// as it is, although msgfmt writes one. Fuzzy entries are left out, as msgfmt does by default. A format in a translation that looks like
/// Python's, or a width that is not a number, is a warning.
/// </summary>
internal static class CompileCommand
{
    private const string MoExtension = ".mo";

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
        foreach (var (po, potPath) in catalogs.SelectMany(x => x.PoPaths, (catalog, po) => (po, catalog.PotPath)))
        {
            // Each .po is read once with sgx's reader, so a file that is not a valid UTF-8 PO file is an input error before a tool runs.
            var file = InputFiles.Read(po);
            var mo = Path.ChangeExtension(po, MoExtension);
            if (outputFolder != null)
            {
                var outputMo = GetOutputMoPath(po, potPath, file.HeaderFields.Get("Language"), outputFolder);
                mo = outputMo ?? Path.Combine(outputFolder, Path.GetFileNameWithoutExtension(po) + MoExtension);
                if (outputMo is null)
                {
                    environment.Output.WriteLine("Note: neither a .pot nor the folders of " + po + " tell its language and domain, so it is compiled to " + mo + ", but the run time looks for <culture>/<domain>.mo; set the .po's Language header, or keep its .pot beside or above it.");
                }
            }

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
            GettextSetup.WriteFormatProblems(result, po, "warning", environment);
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
    /// Gets the .mo of a .po below the <c>--output</c> folder, where the run time finds it: <c>&lt;culture&gt;/&lt;Domain&gt;.mo</c> for
    /// <c>&lt;culture&gt;/&lt;Domain&gt;.po</c> and for <c>&lt;culture&gt;.po</c> beside <c>&lt;Domain&gt;.pot</c>, and
    /// <c>&lt;culture&gt;/LC_MESSAGES/&lt;Domain&gt;.mo</c> for <c>&lt;culture&gt;/LC_MESSAGES/&lt;Domain&gt;.po</c>.
    /// </summary>
    /// <param name="poPath">The full path of the .po.</param>
    /// <param name="potPath">The full path of its template, or <see langword="null"/> when none is known.</param>
    /// <param name="language">The <c>Language</c> of the .po's header, or <see langword="null"/>; it tells which folder is the culture's when
    /// the template does not.</param>
    /// <param name="outputFolder">The <c>--output</c> folder.</param>
    /// <returns>The full path of the .mo, or <see langword="null"/> when the culture and the domain are not known.</returns>
    public static string? GetOutputMoPath(string poPath, string? potPath, string? language, string outputFolder)
    {
        var name = Path.GetFileNameWithoutExtension(poPath);
        var folder = Path.GetDirectoryName(poPath)!;
        var folderName = Path.GetFileName(folder);
        var parent = Path.GetDirectoryName(folder);
        if (string.Equals(folderName, CatalogResolver.LcMessages, StringComparison.OrdinalIgnoreCase))
        {
            var cultureName = Path.GetFileName(parent);
            return string.IsNullOrEmpty(cultureName) ? null : Path.Combine(outputFolder, cultureName, folderName, name + MoExtension);
        }

        if (potPath != null)
        {
            var domain = Path.GetFileNameWithoutExtension(potPath);
            var potFolder = Path.GetDirectoryName(potPath);
            var isNamedAsDomain = string.Equals(name, domain, StringComparison.OrdinalIgnoreCase);
            if (isNamedAsDomain && string.Equals(potFolder, parent, StringComparison.OrdinalIgnoreCase))
            {
                return Path.Combine(outputFolder, folderName, name + MoExtension);
            }

            // da/App.po beside da/Lib.pot is the .po of another domain in a culture's folder, not one of a language called App.
            if (!isNamedAsDomain
                && !IsCultureFolder(folderName, name, language)
                && string.Equals(potFolder, folder, StringComparison.OrdinalIgnoreCase)
                && (IsSameLanguage(name, language) || CatalogResolver.IsCultureName(name)))
            {
                return Path.Combine(outputFolder, name, domain + MoExtension);
            }
        }

        return IsCultureFolder(folderName, name, language) ? Path.Combine(outputFolder, folderName, name + MoExtension) : null;
    }

    private static bool IsCultureFolder(string folderName, string name, string? language)
    {
        return IsSameLanguage(folderName, language) && !IsSameLanguage(name, language);
    }

    private static bool IsSameLanguage(string name, string? language)
    {
        // da for da_DK and da-DK: the region of the header may be more or less specific than the folder.
        return !string.IsNullOrEmpty(language) && string.Equals(GetLanguagePart(name), GetLanguagePart(language), StringComparison.OrdinalIgnoreCase);
    }

    private static string GetLanguagePart(string name)
    {
        return name.Split('-', '_', '@')[0];
    }
}
