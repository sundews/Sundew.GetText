// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DeltaPaths.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Delta;

using System;
using System.IO;

/// <summary>
/// The files of a delta: <c>da.delta.po</c>, its manifest <c>da.delta.json</c>, its rejects <c>da.delta.rej.po</c> and the .po it belongs
/// to, <c>da.po</c>.
/// </summary>
internal static class DeltaPaths
{
    /// <summary>The extension of a delta.</summary>
    public const string DeltaExtension = ".delta.po";

    private const string PoExtension = ".po";

    /// <summary>
    /// Gets the name of a .po without <c>.po</c>: <c>da</c> for <c>da.po</c>.
    /// </summary>
    /// <param name="poPath">The .po path.</param>
    /// <returns>The name.</returns>
    public static string GetName(string poPath)
    {
        var fileName = Path.GetFileName(poPath);
        return fileName.EndsWith(PoExtension, StringComparison.OrdinalIgnoreCase) ? fileName.Substring(0, fileName.Length - PoExtension.Length) : fileName;
    }

    /// <summary>
    /// Gets the delta of a .po in a folder: <c>&lt;folder&gt;/da.delta.po</c>.
    /// </summary>
    /// <param name="folder">The output folder.</param>
    /// <param name="poPath">The .po path.</param>
    /// <returns>The delta path.</returns>
    public static string GetDeltaPath(string folder, string poPath)
    {
        return Path.Combine(folder, GetName(poPath) + DeltaExtension);
    }

    /// <summary>
    /// Gets the manifest of a delta: the delta path with <c>.json</c> instead of <c>.po</c>.
    /// </summary>
    /// <param name="deltaPath">The delta path.</param>
    /// <returns>The manifest path.</returns>
    public static string GetManifestPath(string deltaPath)
    {
        return WithoutPoExtension(deltaPath) + ".json";
    }

    /// <summary>
    /// Gets the rejects of a delta: the delta path with <c>.rej.po</c> instead of <c>.po</c>.
    /// </summary>
    /// <param name="deltaPath">The delta path.</param>
    /// <returns>The rejects path.</returns>
    public static string GetRejectsPath(string deltaPath)
    {
        return WithoutPoExtension(deltaPath) + ".rej" + PoExtension;
    }

    /// <summary>
    /// Gets the .po a delta belongs to when nothing else says so: <c>da.po</c> next to <c>da.delta.po</c>.
    /// </summary>
    /// <param name="deltaPath">The delta path.</param>
    /// <returns>The .po path, or <see langword="null"/> when the delta's name does not end with <c>.delta.po</c>.</returns>
    public static string? GetDefaultTargetPath(string deltaPath)
    {
        return deltaPath.EndsWith(DeltaExtension, StringComparison.OrdinalIgnoreCase)
            ? deltaPath.Substring(0, deltaPath.Length - DeltaExtension.Length) + PoExtension
            : null;
    }

    private static string WithoutPoExtension(string path)
    {
        return path.EndsWith(PoExtension, StringComparison.OrdinalIgnoreCase) ? path.Substring(0, path.Length - PoExtension.Length) : path;
    }
}
