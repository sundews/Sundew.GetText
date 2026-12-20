// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GettextTools.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Gettext;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// A folder with GNU gettext's tools, and how sgx runs them: always with the same options, <c>LC_ALL=C</c> and no <c>LANGUAGE</c>, so the
/// messages are English on every machine (the output bytes do not depend on the locale).
/// </summary>
/// <param name="Folder">The folder holding msgmerge and msgfmt.</param>
/// <param name="ExecutableSuffix">The suffix of the executables: <c>.exe</c> on Windows, else empty.</param>
internal sealed record GettextTools(string Folder, string ExecutableSuffix)
{
    /// <summary>The time after which a tool run is killed, unless <c>--timeout</c> gives another.</summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(120);

    /// <summary>
    /// Gets the environment variables of a tool run: <c>LC_ALL=C</c>, and <c>LANGUAGE</c> removed (UNCONFIRMED: the plan has not agreed it).
    /// </summary>
    public static IReadOnlyDictionary<string, string?> Environment { get; } = new Dictionary<string, string?>
    {
        ["LC_ALL"] = "C",
        ["LANGUAGE"] = null,
    };

    /// <summary>
    /// Gets the time after which a tool run is killed.
    /// </summary>
    public TimeSpan Timeout { get; init; } = DefaultTimeout;

    /// <summary>
    /// Gets the path of a tool.
    /// </summary>
    /// <param name="name">The tool name, such as <c>msgmerge</c>.</param>
    /// <returns>The path.</returns>
    public string GetPath(string name)
    {
        return System.IO.Path.Combine(this.Folder, name + this.ExecutableSuffix);
    }

    /// <summary>
    /// Runs a tool.
    /// </summary>
    /// <param name="runner">The process runner.</param>
    /// <param name="name">The tool name.</param>
    /// <param name="arguments">The arguments.</param>
    /// <param name="workingDirectory">The working folder.</param>
    /// <returns>The result.</returns>
    public Task<ProcessResult> RunAsync(IProcessRunner runner, string name, IReadOnlyList<string> arguments, string workingDirectory)
    {
        return runner.RunAsync(this.GetPath(name), arguments, workingDirectory, Environment, this.Timeout);
    }
}
