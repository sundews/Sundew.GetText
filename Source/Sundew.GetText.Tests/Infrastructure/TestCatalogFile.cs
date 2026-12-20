// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestCatalogFile.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Infrastructure;

using System.Collections.Generic;

/// <summary>
/// A committed MO file of the tests, given as data.
/// </summary>
public sealed class TestCatalogFile
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TestCatalogFile"/> class.
    /// </summary>
    /// <param name="path">The path relative to the Source folder, with '/'.</param>
    /// <param name="language">The value of the Language header.</param>
    /// <param name="pluralForms">The value of the Plural-Forms header.</param>
    /// <param name="entries">The entries, as <see cref="MoWriter.Write"/> takes them.</param>
    public TestCatalogFile(string path, string language, string pluralForms, IReadOnlyList<KeyValuePair<string, string[]>> entries)
    {
        this.Path = path;
        this.Language = language;
        this.PluralForms = pluralForms;
        this.Entries = entries;
    }

    /// <summary>
    /// Gets the path relative to the Source folder, with '/'.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Gets the value of the Language header.
    /// </summary>
    public string Language { get; }

    /// <summary>
    /// Gets the value of the Plural-Forms header.
    /// </summary>
    public string PluralForms { get; }

    /// <summary>
    /// Gets the entries.
    /// </summary>
    public IReadOnlyList<KeyValuePair<string, string[]>> Entries { get; }

    /// <summary>
    /// Gets the header entry.
    /// </summary>
    public string Header => "Content-Type: text/plain; charset=UTF-8\nContent-Transfer-Encoding: 8bit\nLanguage: " + this.Language + "\nPlural-Forms: " + this.PluralForms + "\n";

    /// <summary>
    /// Writes the MO bytes.
    /// </summary>
    /// <returns>The MO file.</returns>
    public byte[] ToMo()
    {
        return MoWriter.Write(this.Header, this.Entries);
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return this.Path;
    }
}
