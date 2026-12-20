// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestFolder.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.BuildTask.Tests.Infrastructure;

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

/// <summary>
/// A folder of its own below the temp folder, deleted when disposed, and the files the tests need.
/// </summary>
public sealed class TestFolder : IDisposable
{
    /// <summary>
    /// The header of a valid Danish .po catalog (lines 1 to 6).
    /// </summary>
    public const string PoHeader = "msgid \"\"\nmsgstr \"\"\n\"Language: da\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\"Plural-Forms: nplurals=2; plural=(n != 1);\\n\"\n\n";

    private static readonly UTF8Encoding Utf8 = new(false);

    /// <summary>
    /// Initializes a new instance of the <see cref="TestFolder"/> class.
    /// </summary>
    public TestFolder()
    {
        this.Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Sundew.GetText.BuildTask.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(this.Path);
    }

    /// <summary>
    /// Gets the folder of msgfmt from Gettext.Tools (the test project's GettextToolsDir).
    /// </summary>
    public static string GettextToolsDir => typeof(TestFolder).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(x => x.Key == "GettextToolsDir").Value!;

    /// <summary>
    /// Gets the real msgfmt.
    /// </summary>
    public static string Msgfmt => System.IO.Path.GetFullPath(System.IO.Path.Combine(GettextToolsDir, "msgfmt.exe"));

    /// <summary>
    /// Gets the folder.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Gets the full path of a file or folder in this folder.
    /// </summary>
    /// <param name="relativePath">The path relative to this folder.</param>
    /// <returns>The full path.</returns>
    public string GetPath(string relativePath)
    {
        return System.IO.Path.Combine(this.Path, relativePath);
    }

    /// <summary>
    /// Writes a UTF-8 file without a BOM, with its folders.
    /// </summary>
    /// <param name="relativePath">The path relative to this folder.</param>
    /// <param name="text">The text.</param>
    /// <returns>The full path.</returns>
    public string Write(string relativePath, string text)
    {
        var path = this.GetPath(relativePath);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text, Utf8);
        return path;
    }

    /// <summary>
    /// Writes a .po catalog: <see cref="PoHeader"/> followed by the entries.
    /// </summary>
    /// <param name="relativePath">The path relative to this folder.</param>
    /// <param name="entries">The entries.</param>
    /// <returns>The full path.</returns>
    public string WritePo(string relativePath, string entries)
    {
        return this.Write(relativePath, PoHeader + entries);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        try
        {
            Directory.Delete(this.Path, true);
        }
        catch (IOException)
        {
            // A file still open by a process the test stopped; the temp folder is cleaned up eventually.
        }
        catch (UnauthorizedAccessException)
        {
            // As above.
        }
    }
}
