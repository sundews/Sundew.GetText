// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveFolder.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Live;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Sundew.GetText.Internal;

/// <summary>
/// A temporary folder with .po files, as the project folder an assembly was built from, and the locations its build embeds.
/// </summary>
internal sealed class LiveFolder : IDisposable
{
    private readonly List<string> locations = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="LiveFolder"/> class.
    /// </summary>
    public LiveFolder()
    {
        this.Path = Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Sundew.GetText.Tests", Guid.NewGuid().ToString("N"))).FullName;
    }

    /// <summary>
    /// Gets the full path.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Creates the text of a .po file that translates "Open".
    /// </summary>
    /// <param name="translation">The translation.</param>
    /// <returns>The text.</returns>
    public static string Po(string translation)
    {
        return "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=UTF-8\\n\"\n\nmsgid \"Open\"\nmsgstr \"" + translation + "\"\n";
    }

    /// <summary>
    /// Adds a location to the ones the assembly has embedded.
    /// </summary>
    /// <param name="relativePath">The path in this folder, with '/'.</param>
    /// <param name="catalogPath">The catalog path, or <see langword="null"/> for the same path.</param>
    /// <returns>This folder.</returns>
    public LiveFolder Locate(string relativePath, string? catalogPath = null)
    {
        this.locations.Add(this.GetPath(relativePath) + "|" + (catalogPath ?? relativePath));
        return this;
    }

    /// <summary>
    /// Gets the full path of a file.
    /// </summary>
    /// <param name="relativePath">The path in this folder, with '/'.</param>
    /// <returns>The full path.</returns>
    public string GetPath(string relativePath)
    {
        return System.IO.Path.GetFullPath(System.IO.Path.Combine(this.Path, relativePath));
    }

    /// <summary>
    /// Writes a file.
    /// </summary>
    /// <param name="relativePath">The path in this folder, with '/'.</param>
    /// <param name="text">The text.</param>
    public void Write(string relativePath, string text)
    {
        var path = this.GetPath(relativePath);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    /// <summary>
    /// Creates a source for this test assembly that has these locations embedded.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The source.</returns>
    public EmbeddedCatalogSource CreateSource(LiveCatalogEnvironment environment)
    {
        return new EmbeddedCatalogSource(typeof(LiveFolder).Assembly, this.OpenLocations, environment);
    }

    /// <summary>
    /// Opens the locations.
    /// </summary>
    /// <returns>The resource.</returns>
    public Stream OpenLocations()
    {
        return new MemoryStream(Encoding.UTF8.GetBytes(string.Concat(this.locations.Select(x => x + Environment.NewLine))));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Directory.Exists(this.Path))
        {
            Directory.Delete(this.Path, true);
        }
    }
}
