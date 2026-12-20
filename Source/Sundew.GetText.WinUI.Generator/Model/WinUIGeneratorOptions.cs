// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WinUIGeneratorOptions.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Model;

using System;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// The MSBuild properties the WinUI generator reads (buildTransitive/Sundew.GetText.WinUI.props makes them compiler visible).
/// </summary>
/// <param name="Xaml">SundewGetTextXaml: whether the XAML is scanned; only <c>false</c> turns it off.</param>
/// <param name="Extensions">SundewGetTextXamlExtensions: whether a library gets its own Localize and Plural (decision 25); only <c>false</c> turns it off.</param>
/// <param name="OutputType">The OutputType property; empty when not visible.</param>
/// <param name="RootNamespace">The RootNamespace property, unsanitized; empty when not set.</param>
/// <param name="ProjectDirectory">The ProjectDir property (visible by default); empty when not visible.</param>
/// <param name="XamlPreCompile">
/// Whether this compilation is WinUI's XamlPreCompile pass, as buildTransitive/Sundew.GetText.WinUI.targets marks it (SundewGetTextXamlPasses
/// is <c>marked</c>, and SundewGetTextXamlPreCompile is <c>true</c> in that pass only); <see langword="null"/> when the passes are not marked.
/// </param>
internal sealed record WinUIGeneratorOptions(bool Xaml, bool Extensions, string OutputType, string RootNamespace, string ProjectDirectory, bool? XamlPreCompile)
{
    private const string Prefix = "build_property.";

    /// <summary>
    /// Gets a value indicating whether the project is a library.
    /// </summary>
    public bool IsLibrary => string.Equals(this.OutputType, "Library", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Gets a value indicating whether the project is an application.
    /// </summary>
    public bool IsApplication => string.Equals(this.OutputType, "WinExe", StringComparison.OrdinalIgnoreCase) || string.Equals(this.OutputType, "Exe", StringComparison.OrdinalIgnoreCase) || string.Equals(this.OutputType, "AppContainerExe", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Reads the options.
    /// </summary>
    /// <param name="options">The global analyzer config options.</param>
    /// <returns>The options.</returns>
    public static WinUIGeneratorOptions From(AnalyzerConfigOptions options)
    {
        return new WinUIGeneratorOptions(
            !IsFalse(Get(options, "SundewGetTextXaml")),
            !IsFalse(Get(options, "SundewGetTextXamlExtensions")),
            Get(options, "OutputType") ?? string.Empty,
            Get(options, "RootNamespace") ?? string.Empty,
            Get(options, "ProjectDir") ?? string.Empty,
            string.Equals(Get(options, "SundewGetTextXamlPasses"), "marked", StringComparison.OrdinalIgnoreCase) ? string.Equals(Get(options, "SundewGetTextXamlPreCompile"), "true", StringComparison.OrdinalIgnoreCase) : null);
    }

    private static string? Get(AnalyzerConfigOptions options, string name)
    {
        return options.TryGetValue(Prefix + name, out var value) ? value.Trim() : null;
    }

    private static bool IsFalse(string? value)
    {
        return string.Equals(value, "false", StringComparison.OrdinalIgnoreCase);
    }
}
