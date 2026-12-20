// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TemporaryFolders.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Gettext;

using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;

/// <summary>
/// The temporary folders the tools run in (<c>%TEMP%/sgx-&lt;guid&gt;</c>): each is deleted when its tool is done, and all that are left
/// when sgx is stopped with Ctrl+C.
/// </summary>
internal static class TemporaryFolders
{
    private static readonly ConcurrentDictionary<string, byte> Folders = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);

    /// <summary>
    /// Creates a temporary folder.
    /// </summary>
    /// <returns>The full path.</returns>
    public static string Create()
    {
        var folder = Path.Combine(Path.GetTempPath(), "sgx-" + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture));
        Directory.CreateDirectory(folder);
        Folders.TryAdd(folder, 0);
        return folder;
    }

    /// <summary>
    /// Deletes a temporary folder, ignoring a failure (a tool that still holds a file).
    /// </summary>
    /// <param name="folder">The folder.</param>
    public static void Delete(string folder)
    {
        try
        {
            Directory.Delete(folder, true);
            Folders.TryRemove(folder, out _);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Left for DeleteAll or the system's cleanup of the temporary folder.
        }
    }

    /// <summary>
    /// Deletes every temporary folder that is left; called when sgx is stopped.
    /// </summary>
    public static void DeleteAll()
    {
        foreach (var folder in Folders.Keys)
        {
            Delete(folder);
        }
    }
}
