// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GettextLocator.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Gettext;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

/// <summary>
/// Finds GNU gettext's msgmerge and msgfmt: the folder given with <c>--gettext</c>, and only that one when it is given (a build passes
/// <c>$(GettextToolsDir)</c>, and a wrong value must not quietly run another gettext); else (on Windows) the newest
/// <c>gettext.tools/&lt;version&gt;/tools/bin</c> of the NuGet package folder, then <c>PATH</c>. sgx never downloads the tools.
/// </summary>
internal static class GettextLocator
{
    /// <summary>The package folder name of Gettext.Tools.</summary>
    public const string PackageName = "gettext.tools";

    private static readonly string[] RequiredTools = { "msgmerge", "msgfmt" };

    /// <summary>
    /// Finds the tools.
    /// </summary>
    /// <param name="explicitFolder">The folder given with <c>--gettext</c>, or <see langword="null"/>.</param>
    /// <param name="environment">The environment.</param>
    /// <param name="searched">What was searched, for the message when nothing is found.</param>
    /// <returns>The tools, or <see langword="null"/>.</returns>
    public static GettextTools? Locate(string? explicitFolder, SgxEnvironment environment, out string searched)
    {
        var suffix = environment.IsWindows ? ".exe" : string.Empty;
        var steps = new List<string>();
        if (explicitFolder != null)
        {
            var folder = environment.GetFullPath(explicitFolder);
            if (HasTools(folder, suffix))
            {
                searched = string.Empty;
                return new GettextTools(folder, suffix);
            }

            searched = "--gettext " + folder + " (" + (Directory.Exists(folder) ? "no msgmerge" + suffix + " and msgfmt" + suffix + " there" : "no such folder")
                + "; the package folder and PATH are not searched when --gettext is given).";
            return null;
        }

        steps.Add("--gettext (not given)");

        if (environment.IsWindows)
        {
            var packages = GetPackagesFolder(environment);
            var packageFolder = packages is null ? null : Path.Combine(packages, PackageName);
            var found = packageFolder is null ? null : FindNewestPackage(packageFolder, suffix);
            if (found != null)
            {
                searched = string.Empty;
                return new GettextTools(found, suffix);
            }

            steps.Add((packageFolder ?? "<NuGet package folder>") + " (none)");
        }

        foreach (var entry in (environment.GetVariable("PATH") ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var folder = entry.Trim().Trim('"');
            if (folder.Length != 0 && HasTools(folder, suffix))
            {
                searched = string.Empty;
                return new GettextTools(folder, suffix);
            }
        }

        steps.Add("PATH");
        searched = string.Join("; ", steps) + ".";
        return null;
    }

    /// <summary>
    /// Gets the message sgx prints when the tools are not found.
    /// </summary>
    /// <param name="verb">The verb that needs them.</param>
    /// <param name="searched">What was searched.</param>
    /// <returns>The message.</returns>
    public static string GetNotFoundMessage(string verb, string searched)
    {
        return "sgx " + verb + " needs GNU gettext (msgmerge and msgfmt), which was not found.\n"
            + "  Windows: add <PackageReference Include=\"Gettext.Tools\" Version=\"1.0.0\" PrivateAssets=\"all\" /> (or\n"
            + "           <PackageDownload Include=\"Gettext.Tools\" Version=\"[1.0.0]\" />) to a project of the repository and restore,\n"
            + "           or pass --gettext <folder>.\n"
            + "  Linux:   apt install gettext      macOS: brew install gettext\n"
            + "Searched: " + searched;
    }

    /// <summary>
    /// Compares two NuGet versions: numerically per part, and a stable version after a prerelease of the same number.
    /// </summary>
    /// <param name="left">The left version.</param>
    /// <param name="right">The right version.</param>
    /// <returns>The order.</returns>
    public static int CompareVersions(string left, string right)
    {
        SplitVersion(left, out var leftNumbers, out var leftLabel);
        SplitVersion(right, out var rightNumbers, out var rightLabel);
        for (var index = 0; index < Math.Max(leftNumbers.Length, rightNumbers.Length); index++)
        {
            var leftPart = index < leftNumbers.Length ? leftNumbers[index] : 0;
            var rightPart = index < rightNumbers.Length ? rightNumbers[index] : 0;
            if (leftPart != rightPart)
            {
                return leftPart.CompareTo(rightPart);
            }
        }

        if (leftLabel is null || rightLabel is null)
        {
            return leftLabel is null ? (rightLabel is null ? 0 : 1) : -1;
        }

        return string.Compare(leftLabel, rightLabel, StringComparison.OrdinalIgnoreCase);
    }

    private static string? GetPackagesFolder(SgxEnvironment environment)
    {
        var configured = environment.GetVariable("NUGET_PACKAGES");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured;
        }

        var profile = environment.GetVariable("USERPROFILE");
        return string.IsNullOrWhiteSpace(profile) ? null : Path.Combine(profile, ".nuget", "packages");
    }

    private static string? FindNewestPackage(string packageFolder, string suffix)
    {
        if (!Directory.Exists(packageFolder))
        {
            return null;
        }

        string? best = null;
        string? bestVersion = null;
        foreach (var versionFolder in Directory.GetDirectories(packageFolder))
        {
            var version = Path.GetFileName(versionFolder);
            var bin = Path.Combine(versionFolder, "tools", "bin");
            if (!HasTools(bin, suffix))
            {
                continue;
            }

            if (bestVersion is null || CompareVersions(version, bestVersion) > 0)
            {
                best = bin;
                bestVersion = version;
            }
        }

        return best;
    }

    private static bool HasTools(string folder, string suffix)
    {
        foreach (var tool in RequiredTools)
        {
            if (!File.Exists(Path.Combine(folder, tool + suffix)))
            {
                return false;
            }
        }

        return true;
    }

    private static void SplitVersion(string version, out int[] numbers, out string? label)
    {
        var dash = version.IndexOf('-', StringComparison.Ordinal);
        var plus = version.IndexOf('+', StringComparison.Ordinal);
        var core = version;
        if (plus >= 0)
        {
            core = core.Substring(0, plus);
        }

        label = null;
        if (dash >= 0 && (plus < 0 || dash < plus))
        {
            label = core.Substring(dash + 1);
            core = core.Substring(0, dash);
        }

        var parts = core.Split('.');
        numbers = new int[parts.Length];
        for (var index = 0; index < parts.Length; index++)
        {
            numbers[index] = int.TryParse(parts[index], NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : 0;
        }
    }
}
