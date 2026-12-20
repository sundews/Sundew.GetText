// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FakeGettext.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Sundew.GetText.Extractor.Gettext;

/// <summary>
/// Fake msgmerge and msgfmt: a tools folder with empty executables for the discovery, and a process runner that records every run and
/// lets a test decide what the tool writes and prints.
/// </summary>
internal sealed class FakeGettext : IProcessRunner, IDisposable
{
    private readonly TempFolder tools = new TempFolder();

    /// <summary>
    /// Initializes a new instance of the <see cref="FakeGettext"/> class.
    /// </summary>
    /// <param name="handler">What a run does: it may write files into <see cref="FakeRun.WorkingDirectory"/>.</param>
    public FakeGettext(Func<FakeRun, ProcessResult> handler)
    {
        this.Handler = handler;
        var suffix = OperatingSystem.IsWindows() ? ".exe" : string.Empty;
        this.tools.Write("msgmerge" + suffix, string.Empty);
        this.tools.Write("msgfmt" + suffix, string.Empty);
    }

    /// <summary>
    /// Gets the folder to pass with <c>--gettext</c>.
    /// </summary>
    public string Folder => this.tools.Path;

    /// <summary>
    /// Gets or sets what a run does.
    /// </summary>
    public Func<FakeRun, ProcessResult> Handler { get; set; }

    /// <summary>
    /// Gets the runs, in order.
    /// </summary>
    public List<FakeRun> Runs { get; } = new List<FakeRun>();

    /// <summary>
    /// A handler for msgmerge that writes a fixed output.
    /// </summary>
    /// <param name="output">The merged .po text.</param>
    /// <returns>The handler.</returns>
    public static Func<FakeRun, ProcessResult> Merge(string output)
    {
        return run =>
        {
            run.WriteOutput("out.po", output);
            return new ProcessResult(0, string.Empty, string.Empty, false);
        };
    }

    /// <summary>
    /// A handler for msgmerge that writes its input .po unchanged, as msgmerge does when nothing changed.
    /// </summary>
    /// <returns>The handler.</returns>
    public static Func<FakeRun, ProcessResult> MergeUnchanged()
    {
        return run =>
        {
            File.Copy(Path.Combine(run.WorkingDirectory, "in.po"), Path.Combine(run.WorkingDirectory, "out.po"));
            return new ProcessResult(0, string.Empty, string.Empty, false);
        };
    }

    /// <summary>
    /// A handler for msgfmt that writes a .mo with the given bytes and prints statistics.
    /// </summary>
    /// <param name="exitCode">The exit code.</param>
    /// <param name="bytes">The bytes of out.mo.</param>
    /// <param name="error">What msgfmt prints to standard error.</param>
    /// <returns>The handler.</returns>
    public static Func<FakeRun, ProcessResult> Compile(int exitCode, byte[] bytes, string error)
    {
        return run =>
        {
            File.WriteAllBytes(Path.Combine(run.WorkingDirectory, "out.mo"), bytes);
            return new ProcessResult(exitCode, string.Empty, error, false);
        };
    }

    /// <inheritdoc/>
    public Task<ProcessResult> RunAsync(string fileName, IReadOnlyList<string> arguments, string workingDirectory, IReadOnlyDictionary<string, string?> environment, TimeSpan timeout)
    {
        var run = new FakeRun(
            Path.GetFileNameWithoutExtension(fileName),
            fileName,
            arguments.ToList(),
            workingDirectory,
            new Dictionary<string, string?>(environment),
            Directory.GetFiles(workingDirectory).OrderBy(x => x, StringComparer.Ordinal).ToDictionary(x => Path.GetFileName(x), x => File.ReadAllText(x, Encoding.UTF8)));
        this.Runs.Add(run);
        return Task.FromResult(this.Handler(run));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        this.tools.Dispose();
    }

    /// <summary>
    /// One run of a fake tool.
    /// </summary>
    /// <param name="Tool">The tool name, such as <c>msgmerge</c>.</param>
    /// <param name="FileName">The full path that was started.</param>
    /// <param name="Arguments">The arguments.</param>
    /// <param name="WorkingDirectory">The working folder.</param>
    /// <param name="Environment">The environment changes.</param>
    /// <param name="Inputs">The files in the working folder when the tool started, by name, with their text.</param>
    internal sealed record FakeRun(string Tool, string FileName, List<string> Arguments, string WorkingDirectory, Dictionary<string, string?> Environment, Dictionary<string, string> Inputs)
    {
        /// <summary>
        /// Gets the names of the files in the working folder when the tool started, sorted ordinally.
        /// </summary>
        public List<string> InputFiles => this.Inputs.Keys.ToList();

        /// <summary>
        /// Reads an input of the run, as it was when the tool started.
        /// </summary>
        /// <param name="name">The file name.</param>
        /// <returns>The text.</returns>
        public string ReadInput(string name)
        {
            return this.Inputs[name];
        }

        /// <summary>
        /// Writes an output of the run, UTF-8 without BOM, LF.
        /// </summary>
        /// <param name="name">The file name.</param>
        /// <param name="text">The text.</param>
        public void WriteOutput(string name, string text)
        {
            File.WriteAllText(Path.Combine(this.WorkingDirectory, name), text.ReplaceLineEndings("\n"), new UTF8Encoding(false));
        }
    }
}
