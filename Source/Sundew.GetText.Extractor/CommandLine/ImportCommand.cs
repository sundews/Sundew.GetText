// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ImportCommand.cs" company="Sundews">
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
using Sundew.GetText.Extractor.Po;

/// <summary>
/// Runs <c>sgx import</c> (spec 9.2): every delta and target is read first; the deltas are applied in the order given, in memory; then
/// each target is written once, with sgx's PO writer (msgmerge's layout, so the next <c>sgx update</c> changes nothing), and only when its
/// bytes change. Rejected entries go to <c>&lt;name&gt;.delta.rej.po</c>, which is deleted when a later import of the delta has none
/// (UNCONFIRMED U42).
/// </summary>
internal static class ImportCommand
{
    /// <summary>
    /// Runs the verb.
    /// </summary>
    /// <param name="verb">The verb.</param>
    /// <param name="environment">The environment.</param>
    /// <returns>The exit code: 0 when everything was imported, same or skipped; 1 on conflicts, rejects or problems; 2 when a delta was
    /// refused.</returns>
    public static Task<int> RunAsync(ImportVerb verb, SgxEnvironment environment)
    {
        var targets = new Dictionary<string, Target>(StringComparer.OrdinalIgnoreCase);
        var work = new List<(string Delta, PoFile File, DeltaManifest? Manifest, Target Target)>();
        foreach (var deltaArgument in verb.Deltas)
        {
            var delta = environment.GetFullPath(deltaArgument);
            var file = InputFiles.Read(delta, InputFiles.ReadBytes(delta), true);
            var manifestPath = DeltaPaths.GetManifestPath(delta);
            var manifest = File.Exists(manifestPath) ? DeltaManifest.Read(manifestPath, InputFiles.ReadBytes(manifestPath)) : null;
            var targetPath = verb.Po != null
                ? environment.GetFullPath(verb.Po)
                : manifest != null
                    ? GetManifestTarget(manifestPath, manifest, environment)
                    : DeltaPaths.GetDefaultTargetPath(delta) ?? throw new SgxInputException(delta + ": no manifest and not named <name>.delta.po; pass the .po with --po.");
            if (!targets.TryGetValue(targetPath, out var target))
            {
                if (!File.Exists(targetPath))
                {
                    throw new SgxInputException(delta + ": the .po to import into, " + targetPath + ", does not exist; pass it with --po.");
                }

                var bytes = InputFiles.ReadBytes(targetPath);
                target = new Target(targetPath, bytes, InputFiles.Read(targetPath, bytes));
                targets.Add(targetPath, target);
            }

            work.Add((delta, file, manifest, target));
        }

        var exitCode = ExitCodes.Success;
        var rejectFiles = new List<(string Path, PoFile? Rejects)>();
        foreach (var (delta, file, manifest, target) in work)
        {
            environment.Output.WriteLine("Import " + delta + " into " + target.Path + (manifest is null ? " (no manifest)" : string.Empty) + ":");
            var result = DeltaImporter.Import(target.File, target.Path, file, manifest, verb.MachineTranslated);
            if (result.IsRefused)
            {
                environment.Error.WriteLine(delta + ": error sgx: refused: " + result.Refusal + "; nothing imported.");
                exitCode = Math.Max(exitCode, ExitCodes.Usage);
                continue;
            }

            foreach (var entry in result.Entries.Where(x => verb.Verbose || x.Outcome != ImportOutcome.Skipped))
            {
                environment.Output.WriteLine("  " + Describe(entry));
            }

            environment.Output.WriteLine(Summarize(result));
            target.Changed |= result.HeaderChanged || result.Entries.Any(x => x.IsChange);
            if (result.HasProblems)
            {
                exitCode = Math.Max(exitCode, ExitCodes.Findings);
            }

            var rejectsPath = DeltaPaths.GetRejectsPath(delta);
            var rejects = result.Rejects;
            if (rejects.Count == 0)
            {
                rejectFiles.Add((rejectsPath, null));
                continue;
            }

            var rejectsFile = new PoFile(file.Header?.Clone());
            rejectsFile.Entries.AddRange(rejects.Select(x => x.Rejected!));
            rejectFiles.Add((rejectsPath, rejectsFile));
        }

        foreach (var target in targets.Values)
        {
            // A target the deltas did not change is never rewritten, even when sgx's writer would lay it out differently; a changed one
            // keeps its line ends (CR LF in a checkout with core.autocrlf).
            var bytes = target.Changed ? PoWriter.GetBytes(target.File) : target.Bytes;
            if (InputFiles.IsSameText(target.Bytes, bytes))
            {
                environment.Output.WriteLine("Unchanged: " + target.Path);
                continue;
            }

            if (!verb.DryRun && !InputFiles.TryRun(() => InputFiles.Write(target.Path, InputFiles.MatchLineEnds(bytes, target.Bytes)), environment))
            {
                exitCode = Math.Max(exitCode, ExitCodes.Usage);
                continue;
            }

            environment.Output.WriteLine((verb.DryRun ? "Would update: " : "Updated: ") + target.Path);
        }

        foreach (var (path, rejects) in rejectFiles)
        {
            if (rejects is null)
            {
                if (File.Exists(path))
                {
                    if (!verb.DryRun && !InputFiles.TryRun(() => InputFiles.Delete(path), environment))
                    {
                        exitCode = Math.Max(exitCode, ExitCodes.Usage);
                        continue;
                    }

                    environment.Output.WriteLine((verb.DryRun ? "Would delete" : "Deleted") + " the old rejects: " + path);
                }

                continue;
            }

            if (!verb.DryRun && !InputFiles.TryRun(() => InputFiles.WriteTextIfChanged(path, PoWriter.GetBytes(rejects)), environment))
            {
                exitCode = Math.Max(exitCode, ExitCodes.Usage);
                continue;
            }

            environment.Output.WriteLine((verb.DryRun ? "Would write" : "Wrote") + " the rejected entries to " + path);
        }

        return Task.FromResult(exitCode);
    }

    private static string GetManifestTarget(string manifestPath, DeltaManifest manifest, SgxEnvironment environment)
    {
        // The manifest may come back from a translator: it names its .po relative to itself (export writes it so), never with a full path,
        // and a .po outside the manifest's folder is said, so a changed manifest cannot quietly send an import elsewhere.
        if (Path.IsPathRooted(manifest.Po))
        {
            throw new SgxInputException(manifestPath + ": the manifest names " + manifest.Po + " with a full path; pass the .po to import into with --po.");
        }

        var folder = Path.GetDirectoryName(manifestPath)!;
        var target = Path.GetFullPath(Path.Combine(folder, manifest.Po));
        if (!target.StartsWith(Path.TrimEndingDirectorySeparator(folder) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            environment.Output.WriteLine("Note: the manifest " + manifestPath + " names a .po outside its folder: " + target + "; pass --po to choose the .po yourself.");
        }

        return target;
    }

    private static string Describe(ImportedEntry entry)
    {
        var key = DeltaImporter.Describe(entry.Key);
        var details = entry.Problems.Count > 0 ? string.Join("; ", entry.Problems) : entry.Note;
        return entry.Outcome switch
        {
            ImportOutcome.Skipped => "skipped " + key + " (not touched)",
            ImportOutcome.Imported => "imported " + key,
            ImportOutcome.ImportedFuzzy => "imported fuzzy " + key + " (" + details + ")",
            ImportOutcome.Partial => "partial " + key + " (" + details + ")",
            ImportOutcome.Cleared => "cleared " + key + " (" + details + ")",
            ImportOutcome.Same => "same " + key,
            ImportOutcome.Conflict => "CONFLICT " + key + ": " + details,
            _ => "REJECTED " + key + " (" + details + ")",
        };
    }

    private static string Summarize(DeltaImportResult result)
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"  {result.Count(ImportOutcome.Imported)} imported, {result.Count(ImportOutcome.ImportedFuzzy)} imported fuzzy, {result.Count(ImportOutcome.Partial)} partial, {result.Count(ImportOutcome.Cleared)} cleared, {result.Count(ImportOutcome.Same)} same, {result.Count(ImportOutcome.Conflict)} conflicts, {result.Count(ImportOutcome.Rejected)} rejected, {result.Count(ImportOutcome.Skipped)} skipped");
    }

    private sealed class Target
    {
        public Target(string path, byte[] bytes, PoFile file)
        {
            this.Path = path;
            this.Bytes = bytes;
            this.File = file;
        }

        public string Path { get; }

        public byte[] Bytes { get; }

        public PoFile File { get; }

        public bool Changed { get; set; }
    }
}
