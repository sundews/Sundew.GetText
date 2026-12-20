// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SundewGetTextFindMsgfmt.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.BuildTask;

using System;
using System.IO;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

/// <summary>
/// Finds GNU gettext's msgfmt for the build target that compiles the .po catalogs: in <see cref="GettextToolsDir"/> when it is set (a folder
/// that does not exist is an error; one without msgfmt for this OS falls back to PATH), else on PATH. Error SGT2003 when there is none.
/// </summary>
public sealed class SundewGetTextFindMsgfmt : Task
{
    private const string How = "On Windows add <PackageReference Include=\"Gettext.Tools\" Version=\"1.0.0\" PrivateAssets=\"all\" />; elsewhere install gettext (apt install gettext, brew install gettext); or set GettextToolsDir to the folder of msgfmt, or SundewGetTextPoCatalogs to None to leave the .po files alone.";

    /// <summary>
    /// Gets or sets the folder of msgfmt (GettextToolsDir, which Gettext.Tools sets), or nothing to look on PATH only.
    /// </summary>
    public string? GettextToolsDir { get; set; }

    /// <summary>
    /// Gets or sets the project file, where SGT2003 is reported.
    /// </summary>
    [Required]
    public string ProjectFile { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the full path of the msgfmt that was found.
    /// </summary>
    [Output]
    public string? Msgfmt { get; set; }

    /// <summary>
    /// Gets or sets the PATH to search; <see langword="null"/> reads the PATH environment variable.
    /// </summary>
    internal string? SearchPath { get; set; }

    /// <summary>
    /// Finds msgfmt.
    /// </summary>
    /// <returns><see langword="true"/> when msgfmt was found.</returns>
    public override bool Execute()
    {
        var name = Path.DirectorySeparatorChar == '\\' ? "msgfmt.exe" : "msgfmt";
        if (!string.IsNullOrEmpty(this.GettextToolsDir))
        {
            if (!Directory.Exists(this.GettextToolsDir))
            {
                this.Log.LogError(null, "SGT2003", null, this.ProjectFile, 0, 0, 0, 0, "msgfmt (GNU gettext) compiles the .po catalogs of this project, but GettextToolsDir is '" + this.GettextToolsDir + "', which does not exist. " + How);
                return false;
            }

            var inFolder = Path.Combine(this.GettextToolsDir, name);
            if (File.Exists(inFolder))
            {
                this.Msgfmt = Path.GetFullPath(inFolder);
                return true;
            }

            this.Log.LogMessage(MessageImportance.Normal, "Sundew.GetText: GettextToolsDir '" + this.GettextToolsDir + "' has no " + name + " for this OS; msgfmt is looked for on PATH.");
        }

        foreach (var folder in (this.SearchPath ?? Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator))
        {
            try
            {
                var candidate = Path.Combine(folder.Trim().Trim('"'), name);
                if (folder.Trim().Length > 0 && File.Exists(candidate))
                {
                    this.Msgfmt = Path.GetFullPath(candidate);
                    return true;
                }
            }
            catch (ArgumentException)
            {
                // A PATH entry with invalid characters is not a folder.
            }
        }

        var where = string.IsNullOrEmpty(this.GettextToolsDir) ? "on PATH (GettextToolsDir is not set)" : "in GettextToolsDir '" + this.GettextToolsDir + "' or on PATH";
        this.Log.LogError(null, "SGT2003", null, this.ProjectFile, 0, 0, 0, 0, "msgfmt (GNU gettext) compiles the .po catalogs of this project, but it was not found " + where + ". " + How);
        return false;
    }
}
