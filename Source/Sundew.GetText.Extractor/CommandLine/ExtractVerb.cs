// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtractVerb.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.CommandLine;

using System.Collections.Generic;
using Sundew.CommandLine;

/// <summary>
/// <c>sgx extract</c>: writes one .pot per domain from the C#, XAML and AXAML of the projects in scope.
/// </summary>
internal sealed class ExtractVerb : IVerb
{
    private readonly List<string> inputs = new List<string>();
    private readonly List<string> projects = new List<string>();
    private readonly List<string> aliases = new List<string>();

    /// <inheritdoc/>
    public IVerb? NextVerb => null;

    /// <inheritdoc/>
    public string Name => "extract";

    /// <inheritdoc/>
    public string? ShortName => "x";

    /// <inheritdoc/>
    public string HelpText => "Extracts the texts of the projects into one .pot per domain.";

    /// <summary>
    /// Gets the inputs: solutions, projects or folders.
    /// </summary>
    public IReadOnlyList<string> Inputs => this.inputs;

    /// <summary>
    /// Gets the globs of the project names to extract.
    /// </summary>
    public IReadOnlyList<string> Projects => this.projects;

    /// <summary>
    /// Gets the aliases: the user's own wrapper methods as <c>Name=L</c>, <c>LC</c>, <c>LN</c> or <c>LNC</c>.
    /// </summary>
    public IReadOnlyList<string> Aliases => this.aliases;

    /// <summary>
    /// Gets the catalog folder, relative to each project.
    /// </summary>
    public string? Catalogs { get; private set; }

    /// <summary>
    /// Gets which references to write: full, file or never.
    /// </summary>
    public string Location { get; private set; } = "full";

    /// <summary>
    /// Gets a value indicating whether to write nothing and exit with 1 when a .pot would change.
    /// </summary>
    public bool Check { get; private set; }

    /// <summary>
    /// Gets the POT-Creation-Date to write when entries changed, or <see langword="null"/> for now.
    /// </summary>
    public string? CreationDate { get; private set; }

    /// <summary>
    /// Gets the file to write every usage and diagnostic to, or <see langword="null"/>.
    /// </summary>
    public string? Report { get; private set; }

    /// <summary>
    /// Gets a value indicating whether to write the texts of domains no input project owns.
    /// </summary>
    public bool ForeignDomains { get; private set; }

    /// <summary>
    /// Gets a value indicating whether to write info diagnostics.
    /// </summary>
    public bool Verbose { get; private set; }

    /// <summary>
    /// Gets a value indicating whether to read each .csproj as XML instead of asking MSBuild for its values.
    /// </summary>
    public bool NoEvaluate { get; private set; }

    /// <inheritdoc/>
    public void Configure(IArgumentsBuilder argumentsBuilder)
    {
        argumentsBuilder.AddOptional("c", "catalogs", () => this.Catalogs, x => this.Catalogs = x, "The catalog folder, relative to each project", true);
        argumentsBuilder.AddOptional("l", "location", () => this.Location, x => this.Location = x, "Which references to write: full, file or never", defaultValueText: "full");
        argumentsBuilder.AddSwitch(null, "check", this.Check, x => this.Check = x, "Writes nothing and exits with 1 when a .pot would change");
        argumentsBuilder.AddOptional(null, "creation-date", () => this.CreationDate, x => this.CreationDate = x, "The POT-Creation-Date (yyyy-MM-dd HH:mm+zzzz) to write when entries changed", true);
        argumentsBuilder.AddOptional(null, "report", () => this.Report, x => this.Report = x, "Writes every usage with its key and every diagnostic to a file", true);
        argumentsBuilder.AddOptionalList(null, "project", this.projects, "Extracts only the projects whose names match these globs; takes the values up to the next option, so put the inputs before it");
        argumentsBuilder.AddOptionalList(null, "alias", this.aliases, "Extracts calls to your own wrapper methods like the shorthand: Name=L, LC, LN or LNC (text; context, text; text, plural, count; context, text, plural, count); as <SundewGetTextAlias Include=\"Name\" As=\"L\" /> in a project, which wins for the same name; a call is extracted into the domain of the project it is in, so declare a wrapper in the project of its texts");
        argumentsBuilder.AddSwitch(null, "foreign-domains", this.ForeignDomains, x => this.ForeignDomains = x, "Writes the texts of domains no input project owns into the calling project's catalog folder");
        argumentsBuilder.AddSwitch(null, "no-evaluate", this.NoEvaluate, x => this.NoEvaluate = x, "Reads each .csproj as XML instead of asking MSBuild for its values: faster, but values from Directory.Build.props, imports and properties are not seen");
        argumentsBuilder.AddSwitch("v", "verbose", this.Verbose, x => this.Verbose = x, "Writes info diagnostics too");
        argumentsBuilder.AddOptionalValues("inputs", this.inputs, "Solutions (.slnx, .sln), projects or folders; the current folder by default", true);
    }
}
