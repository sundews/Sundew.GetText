// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExportVerb.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.CommandLine;

using System.Collections.Generic;
using Sundew.CommandLine;

/// <summary>
/// <c>sgx export</c>: writes <c>&lt;name&gt;.delta.po</c> and <c>&lt;name&gt;.delta.json</c> with the untranslated and fuzzy entries of each
/// .po, for a translator.
/// </summary>
internal sealed class ExportVerb : IVerb
{
    private readonly List<string> inputs = new List<string>();
    private readonly List<string> poFiles = new List<string>();
    private readonly List<string> languages = new List<string>();
    private readonly List<string> projects = new List<string>();

    /// <inheritdoc/>
    public IVerb? NextVerb => null;

    /// <inheritdoc/>
    public string Name => "export";

    /// <inheritdoc/>
    public string? ShortName => "e";

    /// <inheritdoc/>
    public string HelpText => "Writes a delta (<name>.delta.po and .delta.json) with the untranslated and fuzzy entries of each .po, for a translator.";

    /// <summary>
    /// Gets the inputs: solutions, projects, folders, .pot or .po files.
    /// </summary>
    public IReadOnlyList<string> Inputs => this.inputs;

    /// <summary>
    /// Gets the .po files to export.
    /// </summary>
    public IReadOnlyList<string> PoFiles => this.poFiles;

    /// <summary>
    /// Gets the languages to export; all when empty.
    /// </summary>
    public IReadOnlyList<string> Languages => this.languages;

    /// <summary>
    /// Gets the globs of the project names.
    /// </summary>
    public IReadOnlyList<string> Projects => this.projects;

    /// <summary>
    /// Gets the folder the deltas are written to, or <see langword="null"/> for the folder of each .po.
    /// </summary>
    public string? Output { get; private set; }

    /// <summary>
    /// Gets a value indicating whether to print more detail.
    /// </summary>
    public bool Verbose { get; private set; }

    /// <summary>
    /// Gets a value indicating whether to read each .csproj as XML instead of asking MSBuild for its values.
    /// </summary>
    public bool NoEvaluate { get; private set; }

    /// <inheritdoc/>
    public void Configure(IArgumentsBuilder argumentsBuilder)
    {
        argumentsBuilder.AddOptionalList(null, "po", this.poFiles, "The .po files to export; takes the values up to the next option, so put the inputs before it", true);
        argumentsBuilder.AddOptionalList(null, "language", this.languages, "Exports only the .po files of these languages, named as .NET or their Language header names them (pt-BR or pt_BR); takes the values up to the next option, so put the inputs before it");
        argumentsBuilder.AddOptional("o", "output", () => this.Output, x => this.Output = x, "The folder the deltas are written to; the folder of each .po by default", true);
        argumentsBuilder.AddOptionalList(null, "project", this.projects, "Exports only the projects whose names match these globs; takes the values up to the next option, so put the inputs before it");
        argumentsBuilder.AddSwitch(null, "no-evaluate", this.NoEvaluate, x => this.NoEvaluate = x, "Reads each .csproj as XML instead of asking MSBuild for its values: faster, but values from Directory.Build.props, imports and properties are not seen");
        argumentsBuilder.AddSwitch("v", "verbose", this.Verbose, x => this.Verbose = x, "Prints every exported entry");
        argumentsBuilder.AddOptionalValues("inputs", this.inputs, "Solutions (.slnx, .sln), projects, folders, .pot or .po files; the current folder by default", true);
    }
}
