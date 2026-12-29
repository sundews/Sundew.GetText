// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GettextRunner.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Gettext;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Sundew.GetText.Shared;

/// <summary>
/// Runs msgmerge and msgfmt the one way sgx ever runs them: in a fresh temporary folder with the inputs copied in as <c>in.po</c> and
/// <c>in.pot</c>, so paths with spaces or non-ASCII characters never reach the tools, with <c>LC_ALL=C</c> and always the
/// same options for the same verb and switches, so a no-op update is a no-op. The lines the tools print are mapped back to the real file names. A .po whose translations write
/// .NET formats, which <c>msgfmt -c</c> does not know, is checked as a copy without them (<see cref="TranslationFormats"/>).
/// </summary>
internal sealed class GettextRunner
{
    /// <summary>The name of msgmerge.</summary>
    public const string MsgMerge = "msgmerge";

    /// <summary>The name of msgfmt.</summary>
    public const string MsgFmt = "msgfmt";

    private const string InPo = "in.po";
    private const string InPot = "in.pot";
    private const string OutPo = "out.po";
    private const string OutMo = "out.mo";

    private static readonly Regex Located = new Regex("^(?<file>in\\.pot?):(?<line>[0-9]+): (?<text>.*)$", RegexOptions.CultureInvariant);
    private static readonly Regex StatisticsLine = new Regex("^[0-9]+ (translated|fuzzy|untranslated) ", RegexOptions.CultureInvariant);
    private static readonly Regex InPotName = new Regex("\\bin\\.pot\\b", RegexOptions.CultureInvariant);
    private static readonly Regex InPoName = new Regex("\\bin\\.po\\b", RegexOptions.CultureInvariant);

    private readonly GettextTools tools;
    private readonly IProcessRunner processRunner;

    /// <summary>
    /// Initializes a new instance of the <see cref="GettextRunner"/> class.
    /// </summary>
    /// <param name="tools">The tools.</param>
    /// <param name="processRunner">The process runner.</param>
    public GettextRunner(GettextTools tools, IProcessRunner processRunner)
    {
        this.tools = tools;
        this.processRunner = processRunner;
    }

    /// <summary>
    /// Gets the arguments of msgmerge: <c>--quiet --previous --force-po -o out.po in.po in.pot</c>. Without
    /// <c>--force-po</c> msgmerge writes no file when nothing but the header is left.
    /// </summary>
    public static IReadOnlyList<string> MergeArguments { get; } = new[] { "--quiet", "--previous", "--force-po", "-o", OutPo, InPo, InPot };

    /// <summary>
    /// Gets the arguments of msgmerge when it must not guess: <see cref="MergeArguments"/> with <c>--no-fuzzy-matching</c>.
    /// </summary>
    public static IReadOnlyList<string> MergeWithoutGuessesArguments { get; } = new[] { "--quiet", "--previous", "--force-po", "--no-fuzzy-matching", "-o", OutPo, InPo, InPot };

    /// <summary>
    /// Gets the arguments of msgfmt: <c>-c --statistics -o out.mo in.po</c>; fuzzy entries are left out (no <c>--use-fuzzy</c>).
    /// </summary>
    public static IReadOnlyList<string> CompileArguments { get; } = new[] { "-c", "--statistics", "-o", OutMo, InPo };

    /// <summary>
    /// Gets the arguments of the msgfmt run that makes the .mo when a copy of the .po was checked: <see cref="CompileArguments"/> without <c>-c</c>.
    /// </summary>
    public static IReadOnlyList<string> CompileUncheckedArguments { get; } = new[] { "--statistics", "-o", OutMo, InPo };

    /// <summary>
    /// Merges a .po with a template: <c>msgmerge --quiet --previous --force-po</c>.
    /// </summary>
    /// <param name="poPath">The .po.</param>
    /// <param name="potPath">The .pot.</param>
    /// <param name="guess">Whether a new text gets a fuzzy guess from a similar text.</param>
    /// <returns>The result; <see cref="GettextResult.Output"/> holds the merged .po.</returns>
    public Task<GettextResult> MergeAsync(string poPath, string potPath, bool guess)
    {
        return this.RunAsync(MsgMerge, guess ? MergeArguments : MergeWithoutGuessesArguments, poPath, null, potPath, OutPo);
    }

    /// <summary>
    /// Compiles a .po with its format checks: <c>msgfmt -c --statistics</c>, and once more without <c>-c</c> when a copy was checked.
    /// </summary>
    /// <param name="poPath">The .po.</param>
    /// <returns>The result; <see cref="GettextResult.Output"/> holds the .mo when msgfmt exited with 0.</returns>
    public async Task<GettextResult> CompileAsync(string poPath)
    {
        var problems = new List<KeyValuePair<int, string>>();
        var po = await File.ReadAllBytesAsync(poPath).ConfigureAwait(false);
        var copy = TranslationFormats.RemoveFromPo(po, problems);
        var result = await this.RunAsync(MsgFmt, CompileArguments, poPath, copy ?? po, null, OutMo).ConfigureAwait(false);
        if (copy != null && result.ExitCode == 0 && result.Failure is null)
        {
            var compiled = await this.RunAsync(MsgFmt, CompileUncheckedArguments, poPath, po, null, OutMo).ConfigureAwait(false);
            result = compiled with { Messages = result.Messages.Where(x => x.Kind != GettextMessageKind.Statistics).Concat(compiled.Messages).ToList() };
        }

        return result with { FormatProblems = problems };
    }

    /// <summary>
    /// Gets the first line of <c>msgmerge --version</c>, for <c>-v</c>.
    /// </summary>
    /// <returns>The line, or <see langword="null"/> when msgmerge did not run.</returns>
    public async Task<string?> GetVersionAsync()
    {
        try
        {
            var result = await this.tools.RunAsync(this.processRunner, MsgMerge, new[] { "--version" }, Path.GetTempPath()).ConfigureAwait(false);
            var line = result.Output.Split('\n')[0].Trim();
            return result.ExitCode == 0 && line.Length > 0 ? line : null;
        }
        catch (Exception exception) when (exception is Win32Exception or IOException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// Maps the lines a tool printed: <c>in.po:12: text</c> becomes <c>path(12): error tool: text</c> (or <c>warning</c>), the tool's full
    /// path becomes its name, and <c>in.po</c>/<c>in.pot</c> elsewhere become the real paths.
    /// </summary>
    /// <param name="tool">The tool name.</param>
    /// <param name="toolPath">The tool's full path.</param>
    /// <param name="text">The printed text.</param>
    /// <param name="poPath">The real .po.</param>
    /// <param name="potPath">The real .pot, or <see langword="null"/>.</param>
    /// <param name="exitCode">The tool's exit code: lines that are neither located nor warnings are errors only when it failed.</param>
    /// <returns>The messages.</returns>
    public static List<GettextMessage> MapMessages(string tool, string toolPath, string text, string poPath, string? potPath, int exitCode)
    {
        var messages = new List<GettextMessage>();
        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            if (line.Trim().Length == 0)
            {
                continue;
            }

            line = ReplaceToolPath(line, tool, toolPath);
            var located = Located.Match(line);
            if (located.Success)
            {
                var file = located.Groups["file"].Value == InPot ? potPath ?? InPot : poPath;
                var message = located.Groups["text"].Value;
                var isWarning = message.StartsWith("warning: ", StringComparison.Ordinal);
                if (isWarning)
                {
                    message = message.Substring("warning: ".Length);
                }

                messages.Add(new GettextMessage(
                    isWarning ? GettextMessageKind.Warning : GettextMessageKind.Error,
                    file + "(" + located.Groups["line"].Value + "): " + (isWarning ? "warning " : "error ") + tool + ": " + ReplaceNames(message, poPath, potPath)));
                continue;
            }

            if (StatisticsLine.IsMatch(line))
            {
                messages.Add(new GettextMessage(GettextMessageKind.Statistics, line.Trim()));
                continue;
            }

            var kind = line.Contains("warning", StringComparison.OrdinalIgnoreCase) || exitCode == 0 ? GettextMessageKind.Warning : GettextMessageKind.Error;
            messages.Add(new GettextMessage(kind, ReplaceNames(line, poPath, potPath)));
        }

        return messages;
    }

    private static string ReplaceToolPath(string line, string tool, string toolPath)
    {
        foreach (var prefix in new[] { toolPath, Path.GetFileName(toolPath) })
        {
            if (prefix.Length > 0 && line.StartsWith(prefix + ":", StringComparison.OrdinalIgnoreCase))
            {
                return tool + line.Substring(prefix.Length);
            }
        }

        return line;
    }

    private static string ReplaceNames(string text, string poPath, string? potPath)
    {
        if (potPath != null)
        {
            text = InPotName.Replace(text, potPath.Replace("$", "$$", StringComparison.Ordinal));
        }

        return InPoName.Replace(text, poPath.Replace("$", "$$", StringComparison.Ordinal));
    }

    private async Task<GettextResult> RunAsync(string tool, IReadOnlyList<string> arguments, string poPath, byte[]? po, string? potPath, string outputName)
    {
        var folder = TemporaryFolders.Create();
        try
        {
            if (po is null)
            {
                File.Copy(poPath, Path.Combine(folder, InPo));
            }
            else
            {
                await File.WriteAllBytesAsync(Path.Combine(folder, InPo), po).ConfigureAwait(false);
            }

            if (potPath != null)
            {
                File.Copy(potPath, Path.Combine(folder, InPot));
            }

            ProcessResult result;
            try
            {
                result = await this.tools.RunAsync(this.processRunner, tool, arguments, folder).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is Win32Exception or IOException or InvalidOperationException)
            {
                return new GettextResult(-1, tool + " could not be started: " + exception.Message, null, Array.Empty<GettextMessage>());
            }

            var messages = MapMessages(tool, this.tools.GetPath(tool), result.Error + "\n" + result.Output, poPath, potPath, result.ExitCode);
            if (result.TimedOut)
            {
                return new GettextResult(-1, tool + " did not finish within " + this.tools.Timeout.TotalSeconds.ToString(CultureInfo.InvariantCulture) + " s", null, messages);
            }

            var outputPath = Path.Combine(folder, outputName);
            var output = File.Exists(outputPath) ? await File.ReadAllBytesAsync(outputPath).ConfigureAwait(false) : null;
            return new GettextResult(result.ExitCode, null, output, messages);
        }
        finally
        {
            TemporaryFolders.Delete(folder);
        }
    }
}
