// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UpdateVerb.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.CommandLine;

using System.Collections.Generic;
using Sundew.CommandLine;

/// <summary>
/// <c>sgx update</c>: merges every .po of every domain with its .pot (msgmerge), applies the length-ratio guard and writes only what changed.
/// </summary>
internal sealed class UpdateVerb : IVerb
{
    private readonly List<string> inputs = new List<string>();
    private readonly List<string> poFiles = new List<string>();
    private readonly List<string> projects = new List<string>();

    /// <inheritdoc/>
    public IVerb? NextVerb => null;

    /// <inheritdoc/>
    public string Name => "update";

    /// <inheritdoc/>
    public string? ShortName => "u";

    /// <inheritdoc/>
    public string HelpText => "Merges the .po files with their .pot (GNU gettext msgmerge) and writes only the files that change.";

    /// <summary>
    /// Gets the inputs: solutions, projects, folders, .pot or .po files.
    /// </summary>
    public IReadOnlyList<string> Inputs => this.inputs;

    /// <summary>
    /// Gets the template to merge with, or <see langword="null"/> for each domain's .pot.
    /// </summary>
    public string? Pot { get; private set; }

    /// <summary>
    /// Gets the .po files to update.
    /// </summary>
    public IReadOnlyList<string> PoFiles => this.poFiles;

    /// <summary>
    /// Gets the globs of the project names.
    /// </summary>
    public IReadOnlyList<string> Projects => this.projects;

    /// <summary>
    /// Gets a value indicating whether to write nothing and exit with 1 when a .po would change.
    /// </summary>
    public bool Check { get; private set; }

    /// <summary>
    /// Gets a value indicating whether a new text gets no guessed translation from a similar text.
    /// </summary>
    public bool NoFuzzyMatching { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the obsolete entries (<c>#~</c>) are removed.
    /// </summary>
    public bool RemoveObsolete { get; private set; }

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
    /// Gets a value indicating whether to read only each project file instead of asking MSBuild for the project's name and settings.
    /// </summary>
    public bool NoMsBuild { get; private set; }

    /// <inheritdoc/>
    public void Configure(IArgumentsBuilder argumentsBuilder)
    {
        argumentsBuilder.AddOptional(null, "pot", () => this.Pot, x => this.Pot = x, "The template to merge with", true);
        argumentsBuilder.AddOptionalList(null, "po", this.poFiles, "The .po files to update; takes the values up to the next option, so put the inputs before it", true);
        argumentsBuilder.AddSwitch(null, "check", this.Check, x => this.Check = x, "Writes nothing and exits with 1 when a .po would change");
        argumentsBuilder.AddSwitch(null, "no-fuzzy-matching", this.NoFuzzyMatching, x => this.NoFuzzyMatching = x, "Leaves new texts untranslated instead of guessing a fuzzy translation from a similar text");
        argumentsBuilder.AddSwitch(null, "remove-obsolete", this.RemoveObsolete, x => this.RemoveObsolete = x, "Removes the obsolete entries (#~), the translations of texts that are no longer in the .pot");
        argumentsBuilder.AddOptional(null, "gettext", () => this.Gettext, x => this.Gettext = x, "The folder of GNU gettext's msgmerge and msgfmt; only this folder is used when given", true);
        argumentsBuilder.AddOptional(null, "timeout", () => this.Timeout, x => this.Timeout = x, "The seconds after which a gettext tool is stopped", defaultValueText: "120");
        argumentsBuilder.AddOptionalList(null, "project", this.projects, "Updates only the projects whose names match these globs; takes the values up to the next option, so put the inputs before it");
        argumentsBuilder.AddSwitch(null, NoMsBuildOption.Name, this.NoMsBuild, x => this.NoMsBuild = x, NoMsBuildOption.HelpText);
        argumentsBuilder.AddSwitch("v", "verbose", this.Verbose, x => this.Verbose = x, "Prints the tools found and more detail");
        argumentsBuilder.AddOptionalValues("inputs", this.inputs, "Solutions (.slnx, .sln), projects, folders, .pot or .po files; the current folder by default", true);
    }
}
