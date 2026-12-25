// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GettextSetup.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.CommandLine;

using System.Collections.Generic;
using System.Threading.Tasks;
using Sundew.GetText.Extractor.Gettext;

/// <summary>
/// Finds GNU gettext for the verbs that run it, and prints what the tools printed.
/// </summary>
internal static class GettextSetup
{
    /// <summary>
    /// Finds the tools; prints the not-found message when they are missing, and the folder and version with <c>-v</c>.
    /// </summary>
    /// <param name="verb">The verb, for the message.</param>
    /// <param name="folder">The <c>--gettext</c> folder, or <see langword="null"/>.</param>
    /// <param name="timeout">The <c>--timeout</c> seconds, or <see langword="null"/>.</param>
    /// <param name="verbose">Whether to print the folder and version.</param>
    /// <param name="environment">The environment.</param>
    /// <returns>The runner, or <see langword="null"/> when the tools are not found (exit 3).</returns>
    /// <exception cref="SgxInputException">The timeout is not a positive number of seconds.</exception>
    public static async Task<GettextRunner?> LocateAsync(string verb, string? folder, string? timeout, bool verbose, SgxEnvironment environment)
    {
        var seconds = 0;
        if (timeout != null && (!int.TryParse(timeout, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out seconds) || seconds <= 0))
        {
            throw new SgxInputException("--timeout '" + timeout + "' is not a positive number of seconds.");
        }

        var tools = GettextLocator.Locate(folder, environment, out var searched);
        if (tools is null)
        {
            environment.Error.WriteLine(GettextLocator.GetNotFoundMessage(verb, searched));
            return null;
        }

        if (timeout != null)
        {
            tools = tools with { Timeout = System.TimeSpan.FromSeconds(seconds) };
        }

        var runner = new GettextRunner(tools, environment.ProcessRunner);
        if (verbose)
        {
            environment.Output.WriteLine("GNU gettext: " + tools.Folder + " (" + (await runner.GetVersionAsync().ConfigureAwait(false) ?? "version unknown") + ")");
        }

        return runner;
    }

    /// <summary>
    /// Prints the errors and warnings a tool printed to standard error.
    /// </summary>
    /// <param name="messages">The messages.</param>
    /// <param name="environment">The environment.</param>
    public static void WriteMessages(IEnumerable<GettextMessage> messages, SgxEnvironment environment)
    {
        foreach (var message in messages)
        {
            if (message.Kind != GettextMessageKind.Statistics)
            {
                environment.Error.WriteLine(message.Text);
            }
        }
    }

    /// <summary>
    /// Prints the formats in the translations of a .po that cannot be right.
    /// </summary>
    /// <param name="result">The result of msgfmt.</param>
    /// <param name="path">The .po.</param>
    /// <param name="level">How they count: <c>error</c> or <c>warning</c>.</param>
    /// <param name="environment">The environment.</param>
    public static void WriteFormatProblems(GettextResult result, string path, string level, SgxEnvironment environment)
    {
        foreach (var (line, text) in result.FormatProblems)
        {
            environment.Error.WriteLine(path + "(" + line.ToString(System.Globalization.CultureInfo.InvariantCulture) + "): " + level + " sgx: " + text);
        }
    }

    /// <summary>
    /// Prints why a tool failed and returns the exit code of an unexpected tool failure.
    /// </summary>
    /// <param name="result">The result.</param>
    /// <param name="tool">The tool.</param>
    /// <param name="path">The file it ran on.</param>
    /// <param name="environment">The environment.</param>
    /// <returns><see cref="ExitCodes.GettextFailed"/>.</returns>
    public static int WriteFailure(GettextResult result, string tool, string path, SgxEnvironment environment)
    {
        WriteMessages(result.Messages, environment);
        environment.Error.WriteLine("sgx: " + (result.Failure ?? tool + " failed with exit code " + result.ExitCode.ToString(System.Globalization.CultureInfo.InvariantCulture)) + " on " + path + ".");
        return ExitCodes.GettextFailed;
    }
}
