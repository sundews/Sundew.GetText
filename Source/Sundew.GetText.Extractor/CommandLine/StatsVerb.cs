// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StatsVerb.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.CommandLine;

using System.Collections.Generic;
using Sundew.CommandLine;

/// <summary>
/// <c>sgx stats</c>: the counts per language; with a template, fails when a .po is out of step; with <c>--check</c>, also runs
/// <c>msgfmt -c</c>.
/// </summary>
internal sealed class StatsVerb : IVerb
{
    private readonly List<string> inputs = new List<string>();
    private readonly List<string> poFiles = new List<string>();
    private readonly List<string> projects = new List<string>();

    /// <inheritdoc/>
    public IVerb? NextVerb => null;

    /// <inheritdoc/>
    public string Name => "stats";

    /// <inheritdoc/>
    public string? ShortName => "s";

    /// <inheritdoc/>
    public string HelpText => "Counts the translated, fuzzy and untranslated entries per .po; fails when a .po is out of step with its .pot.";

    /// <summary>
    /// Gets the inputs: solutions, projects, folders, .pot or .po files.
    /// </summary>
    public IReadOnlyList<string> Inputs => this.inputs;

    /// <summary>
    /// Gets the template to compare with, or <see langword="null"/>.
    /// </summary>
    public string? Pot { get; private set; }

    /// <summary>
    /// Gets the .po files to count.
    /// </summary>
    public IReadOnlyList<string> PoFiles => this.poFiles;

    /// <summary>
    /// Gets the globs of the project names.
    /// </summary>
    public IReadOnlyList<string> Projects => this.projects;

    /// <summary>
    /// Gets a value indicating whether to run <c>msgfmt -c</c> on every .po too.
    /// </summary>
    public bool Check { get; private set; }

    /// <summary>
    /// Gets a value indicating whether to print one JSON array instead of text.
    /// </summary>
    public bool Json { get; private set; }

    /// <summary>
    /// Gets the folder of GNU gettext's tools, or <see langword="null"/> to search for them.
    /// </summary>
    public string? Gettext { get; private set; }

    /// <summary>
    /// Gets the seconds after which a gettext tool is stopped, or <see langword="null"/> for 120.
    /// </summary>
    public string? Timeout { get; private set; }

    /// <summary>
    /// Gets a value indicating whether to print the tools and more detail.
    /// </summary>
    public bool Verbose { get; private set; }

    /// <summary>
    /// Gets a value indicating whether to read each .csproj as XML instead of asking MSBuild for its values.
    /// </summary>
    public bool NoEvaluate { get; private set; }

    /// <inheritdoc/>
    public void Configure(IArgumentsBuilder argumentsBuilder)
    {
        argumentsBuilder.AddOptional(null, "pot", () => this.Pot, x => this.Pot = x, "The template to compare with; fails when a .po is out of step", true);
        argumentsBuilder.AddOptionalList(null, "po", this.poFiles, "The .po files to count; takes the values up to the next option, so put the inputs before it", true);
        argumentsBuilder.AddSwitch(null, "check", this.Check, x => this.Check = x, "Also runs GNU gettext's msgfmt -c on every .po");
        argumentsBuilder.AddSwitch(null, "json", this.Json, x => this.Json = x, "Prints one JSON array");
        argumentsBuilder.AddOptional(null, "gettext", () => this.Gettext, x => this.Gettext = x, "The folder of GNU gettext's msgmerge and msgfmt; only this folder is used when given", true);
        argumentsBuilder.AddOptional(null, "timeout", () => this.Timeout, x => this.Timeout = x, "The seconds after which a gettext tool is stopped", defaultValueText: "120");
        argumentsBuilder.AddOptionalList(null, "project", this.projects, "Counts only the projects whose names match these globs; takes the values up to the next option, so put the inputs before it");
        argumentsBuilder.AddSwitch(null, "no-evaluate", this.NoEvaluate, x => this.NoEvaluate = x, "Reads each .csproj as XML instead of asking MSBuild for its values: faster, but values from Directory.Build.props, imports and properties are not seen");
        argumentsBuilder.AddSwitch("v", "verbose", this.Verbose, x => this.Verbose = x, "Prints the tools found and more detail");
        argumentsBuilder.AddOptionalValues("inputs", this.inputs, "Solutions (.slnx, .sln), projects, folders, .pot or .po files; the current folder by default", true);
    }
}
