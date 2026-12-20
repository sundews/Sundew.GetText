// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TempFolder.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Infrastructure;

using System;
using System.IO;
using System.Text;

/// <summary>
/// A temporary folder that is deleted when disposed.
/// </summary>
public sealed class TempFolder : IDisposable
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TempFolder"/> class.
    /// </summary>
    public TempFolder()
    {
        this.Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sgx-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(this.Path);
    }

    /// <summary>
    /// Gets the full path.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Writes a UTF-8 file without BOM, with LF line ends.
    /// </summary>
    /// <param name="relativePath">The path below the folder, with '/'.</param>
    /// <param name="text">The text.</param>
    /// <returns>The full path.</returns>
    public string Write(string relativePath, string text)
    {
        var path = this.GetPath(relativePath);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text.ReplaceLineEndings("\n"), new UTF8Encoding(false));
        return path;
    }

    /// <summary>
    /// Gets the full path of a file below the folder.
    /// </summary>
    /// <param name="relativePath">The path below the folder, with '/'.</param>
    /// <returns>The full path.</returns>
    public string GetPath(string relativePath)
    {
        return System.IO.Path.Combine(this.Path, relativePath.Replace('/', System.IO.Path.DirectorySeparatorChar));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        try
        {
            Directory.Delete(this.Path, true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
