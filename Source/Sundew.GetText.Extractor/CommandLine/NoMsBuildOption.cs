// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NoMsBuildOption.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.CommandLine;

/// <summary>
/// The option <c>--no-msbuild</c>, which every verb that reads projects has.
/// </summary>
internal static class NoMsBuildOption
{
    /// <summary>The long name.</summary>
    public const string Name = "no-msbuild";

    /// <summary>The help text.</summary>
    public const string HelpText = "Reads only the project files. Normally sgx asks MSBuild for each project's name and settings, which is exact but slower; with this option, names and aliases set in Directory.Build.props or imported files are missed, without a warning";
}
