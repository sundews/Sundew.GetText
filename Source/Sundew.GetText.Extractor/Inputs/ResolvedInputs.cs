// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ResolvedInputs.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Inputs;

using System.Collections.Generic;
using Sundew.GetText.Extractor.Extraction;

/// <summary>
/// The projects and catalog files the inputs of a verb name.
/// </summary>
internal sealed class ResolvedInputs
{
    private readonly List<InputNote> notes = new List<InputNote>();

    /// <summary>
    /// Gets the projects in scope, in input order.
    /// </summary>
    public List<ProjectFile> Projects { get; } = new List<ProjectFile>();

    /// <summary>
    /// Gets every project the inputs name, in scope or not, so the projects a project references can be followed.
    /// </summary>
    public List<ProjectFile> AllProjects { get; } = new List<ProjectFile>();

    /// <summary>
    /// Gets what sgx says about the inputs: a project extracted although it opts out, or skipped because it does (with <c>--verbose</c>),
    /// and an opted-out project that has catalogs (always).
    /// </summary>
    public IReadOnlyList<InputNote> Notes => this.notes;

    /// <summary>
    /// Gets the diagnostics about the inputs: a project MSBuild could not evaluate (SGX0023).
    /// </summary>
    public List<SgxDiagnostic> Diagnostics { get; } = new List<SgxDiagnostic>();

    /// <summary>
    /// Gets the .pot files named as inputs.
    /// </summary>
    public List<string> Templates { get; } = new List<string>();

    /// <summary>
    /// Gets the .po files named as inputs.
    /// </summary>
    public List<string> Catalogs { get; } = new List<string>();

    /// <summary>
    /// Adds a note.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="isVerbose">Whether only <c>--verbose</c> writes it.</param>
    internal void AddNote(string text, bool isVerbose)
    {
        this.notes.Add(new InputNote(text, isVerbose));
    }

    /// <summary>
    /// Writes the notes to the error stream: all of them with <c>--verbose</c>, else those that are always written.
    /// </summary>
    /// <param name="verbose">Whether <c>--verbose</c> is given.</param>
    /// <param name="environment">The environment.</param>
    internal void WriteNotes(bool verbose, SgxEnvironment environment)
    {
        foreach (var note in this.notes)
        {
            if (verbose || !note.IsVerbose)
            {
                environment.Error.WriteLine(note.Text);
            }
        }
    }
}
