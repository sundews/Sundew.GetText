// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SgxEnvironment.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor;

using System;
using System.IO;
using System.Runtime.InteropServices;
using Sundew.GetText.Extractor.Gettext;

/// <summary>
/// What sgx takes from the machine: the output writers, the current folder, the clock, environment variables and the process runner, so
/// tests run every command in-process with a fixed weekend clock and fake gettext tools.
/// </summary>
internal sealed class SgxEnvironment
{
    /// <summary>
    /// Gets the environment of the running process.
    /// </summary>
    public static SgxEnvironment Default => new SgxEnvironment
    {
        Output = Console.Out,
        Error = Console.Error,
        CurrentDirectory = Environment.CurrentDirectory,
        GetUtcNow = () => DateTimeOffset.UtcNow,
        GetVariable = Environment.GetEnvironmentVariable,
        IsWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows),
        ProcessRunner = new ProcessRunner(),
        EvaluateProjects = true,
    };

    /// <summary>
    /// Gets the writer of progress and results.
    /// </summary>
    public TextWriter Output { get; init; } = TextWriter.Null;

    /// <summary>
    /// Gets the writer of diagnostics and errors.
    /// </summary>
    public TextWriter Error { get; init; } = TextWriter.Null;

    /// <summary>
    /// Gets the folder relative paths are resolved against.
    /// </summary>
    public string CurrentDirectory { get; init; } = Environment.CurrentDirectory;

    /// <summary>
    /// Gets the clock.
    /// </summary>
    public Func<DateTimeOffset> GetUtcNow { get; init; } = () => DateTimeOffset.UtcNow;

    /// <summary>
    /// Gets the reader of environment variables.
    /// </summary>
    public Func<string, string?> GetVariable { get; init; } = _ => null;

    /// <summary>
    /// Gets a value indicating whether sgx runs on Windows, where the Gettext.Tools package holds the tools.
    /// </summary>
    public bool IsWindows { get; init; } = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

    /// <summary>
    /// Gets the process runner.
    /// </summary>
    public IProcessRunner ProcessRunner { get; init; } = new ProcessRunner();

    /// <summary>
    /// Gets a value indicating whether MSBuild evaluates each project (<c>dotnet msbuild -getProperty</c>), so values from
    /// Directory.Build.props, imports and properties are seen; otherwise, and when the evaluation fails, the .csproj is read as XML. Tests
    /// read the XML unless they set it.
    /// </summary>
    public bool EvaluateProjects { get; init; }

    /// <summary>
    /// Gets a copy of the environment that reads each .csproj as XML (<c>--no-evaluate</c>).
    /// </summary>
    /// <returns>The copy.</returns>
    public SgxEnvironment WithoutEvaluation()
    {
        return new SgxEnvironment
        {
            Output = this.Output,
            Error = this.Error,
            CurrentDirectory = this.CurrentDirectory,
            GetUtcNow = this.GetUtcNow,
            GetVariable = this.GetVariable,
            IsWindows = this.IsWindows,
            ProcessRunner = this.ProcessRunner,
            EvaluateProjects = false,
        };
    }

    /// <summary>
    /// Resolves a path against <see cref="CurrentDirectory"/>.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>The full path.</returns>
    public string GetFullPath(string path)
    {
        return Path.GetFullPath(Path.Combine(this.CurrentDirectory, path));
    }
}
