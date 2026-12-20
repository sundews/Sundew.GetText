// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ImportVerb.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.CommandLine;

using System.Collections.Generic;
using Sundew.CommandLine;

/// <summary>
/// <c>sgx import</c>: brings translated deltas back into their .po files with a three-way check.
/// </summary>
internal sealed class ImportVerb : IVerb
{
    private readonly List<string> deltas = new List<string>();

    /// <inheritdoc/>
    public IVerb? NextVerb => null;

    /// <inheritdoc/>
    public string Name => "import";

    /// <inheritdoc/>
    public string? ShortName => "i";

    /// <inheritdoc/>
    public string HelpText => "Imports translated deltas into their .po files; conflicts are reported and rejected entries written to <name>.delta.rej.po.";

    /// <summary>
    /// Gets the deltas, imported in this order.
    /// </summary>
    public IReadOnlyList<string> Deltas => this.deltas;

    /// <summary>
    /// Gets the .po to import into, or <see langword="null"/> for the one the manifest names (else <c>&lt;name&gt;.po</c> next to the delta).
    /// </summary>
    public string? Po { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the deltas are machine-translated, so every imported entry stays fuzzy.
    /// </summary>
    public bool MachineTranslated { get; private set; }

    /// <summary>
    /// Gets a value indicating whether to report only, writing nothing.
    /// </summary>
    public bool DryRun { get; private set; }

    /// <summary>
    /// Gets a value indicating whether to print skipped entries too.
    /// </summary>
    public bool Verbose { get; private set; }

    /// <inheritdoc/>
    public void Configure(IArgumentsBuilder argumentsBuilder)
    {
        argumentsBuilder.AddOptional(null, "po", () => this.Po, x => this.Po = x, "The .po to import into; by default the one the delta's manifest names, else <name>.po next to the delta", true);
        argumentsBuilder.AddSwitch(null, "machine-translated", this.MachineTranslated, x => this.MachineTranslated = x, "Keeps every imported entry fuzzy, so nothing machine-translated ships unreviewed");
        argumentsBuilder.AddSwitch(null, "dry-run", this.DryRun, x => this.DryRun = x, "Reports what would be imported and writes nothing");
        argumentsBuilder.AddSwitch("v", "verbose", this.Verbose, x => this.Verbose = x, "Prints skipped entries too");
        argumentsBuilder.AddRequiredValues("deltas", this.deltas, "The translated deltas (<name>.delta.po), imported in this order", true);
    }
}
