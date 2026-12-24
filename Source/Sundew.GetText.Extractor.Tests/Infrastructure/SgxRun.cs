// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SgxRun.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Infrastructure;

using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Sundew.GetText.Extractor.Gettext;

/// <summary>
/// Runs sgx in-process with a weekend clock.
/// </summary>
internal static class SgxRun
{
    /// <summary>The clock of the tests: a Saturday.</summary>
    public static readonly DateTimeOffset Saturday = new DateTimeOffset(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Runs sgx with fake tools: only the <c>--gettext</c> folder can be found.
    /// </summary>
    /// <param name="currentDirectory">The current folder.</param>
    /// <param name="processRunner">The process runner.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The exit code and what sgx printed.</returns>
    public static Task<SgxRunResult> WithFakeAsync(string currentDirectory, IProcessRunner processRunner, params string[] arguments)
    {
        return RunAsync(currentDirectory, processRunner, _ => null, arguments);
    }

    /// <summary>
    /// Runs sgx with the real process runner and environment variables, so it finds GNU gettext as it does on the command line.
    /// </summary>
    /// <param name="currentDirectory">The current folder.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The exit code and what sgx printed.</returns>
    public static Task<SgxRunResult> WithRealToolsAsync(string currentDirectory, params string[] arguments)
    {
        return RunAsync(currentDirectory, new ProcessRunner(), Environment.GetEnvironmentVariable, arguments);
    }

    /// <summary>
    /// Runs sgx with MSBuild evaluating the projects, as on the command line, through a process runner.
    /// </summary>
    /// <param name="currentDirectory">The current folder.</param>
    /// <param name="processRunner">The process runner: a <see cref="ProcessRunner"/> to run dotnet msbuild.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The exit code and what sgx printed.</returns>
    public static Task<SgxRunResult> WithEvaluationAsync(string currentDirectory, IProcessRunner processRunner, params string[] arguments)
    {
        return RunAsync(currentDirectory, processRunner, _ => null, arguments, true);
    }

    private static async Task<SgxRunResult> RunAsync(string currentDirectory, IProcessRunner processRunner, Func<string, string?> getVariable, string[] arguments, bool evaluateProjects = false)
    {
        var output = new StringWriter(new StringBuilder());
        var error = new StringWriter(new StringBuilder());
        var environment = new SgxEnvironment
        {
            CurrentDirectory = currentDirectory,
            Output = output,
            Error = error,
            GetUtcNow = () => Saturday,
            GetVariable = getVariable,
            ProcessRunner = processRunner,
            EvaluateProjects = evaluateProjects,
        };
        var exitCode = await Program.RunAsync(arguments, environment);
        return new SgxRunResult(exitCode, output.ToString(), error.ToString());
    }
}
