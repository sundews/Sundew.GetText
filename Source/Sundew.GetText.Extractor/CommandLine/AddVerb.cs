// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AddVerb.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.CommandLine;

using System.Collections.Generic;
using Sundew.CommandLine;

/// <summary>
/// <c>sgx add</c>: starts languages, by writing a .po with empty translations for each language from every .pot in scope.
/// </summary>
internal sealed class AddVerb : IVerb
{
    private readonly List<string> languages = new List<string>();
    private readonly List<string> inputs = new List<string>();
    private readonly List<string> projects = new List<string>();

    /// <inheritdoc/>
    public IVerb? NextVerb => null;

    /// <inheritdoc/>
    public string Name => "add";

    /// <inheritdoc/>
    public string? ShortName => "a";

    /// <inheritdoc/>
    public string HelpText => "Starts new languages: writes a .po for each language from every .pot; a .po that exists is left alone.";

    /// <summary>
    /// Gets the languages to start, such as <c>da</c> and <c>pt-BR</c>.
    /// </summary>
    public IReadOnlyList<string> Languages => this.languages;

    /// <summary>
    /// Gets the inputs: solutions, projects, folders or .pot files.
    /// </summary>
    public IReadOnlyList<string> Inputs => this.inputs;

    /// <summary>
    /// Gets the globs of the project names.
    /// </summary>
    public IReadOnlyList<string> Projects => this.projects;

    /// <summary>
    /// Gets the <c>Plural-Forms</c> to write, or <see langword="null"/> for the language's own.
    /// </summary>
    public string? PluralForms { get; private set; }

    /// <summary>
    /// Gets a value indicating whether to report only, writing nothing.
    /// </summary>
    public bool DryRun { get; private set; }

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
        argumentsBuilder.AddOptionalList(null, "input", this.inputs, "Solutions (.slnx, .sln), projects, folders or .pot files; the current folder by default; repeat --input for each, as a second value without a / or . in it is taken as a language", true);
        argumentsBuilder.AddOptional(null, "plural-forms", () => this.PluralForms, x => this.PluralForms = x, "The Plural-Forms header to write, such as \"nplurals=2; plural=(n != 1);\", for a language whose rule sgx does not know, or instead of the one it knows", true);
        argumentsBuilder.AddSwitch(null, "dry-run", this.DryRun, x => this.DryRun = x, "Reports what would be written and writes nothing");
        argumentsBuilder.AddOptionalList(null, "project", this.projects, "Adds the languages only to the projects whose names match these globs; takes the values up to the next option, so put the languages before it");
        argumentsBuilder.AddSwitch(null, "no-evaluate", this.NoEvaluate, x => this.NoEvaluate = x, "Reads each .csproj as XML instead of asking MSBuild for its values: faster, but values from Directory.Build.props, imports and properties are not seen");
        argumentsBuilder.AddSwitch("v", "verbose", this.Verbose, x => this.Verbose = x, "Prints more detail");
        argumentsBuilder.AddRequiredValues("languages", this.languages, "The languages to start, as .NET names them, such as da, pt-BR or sr-Latn");
    }
}
