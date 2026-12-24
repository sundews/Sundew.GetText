// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlGeneratorOptions.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Model;

using System;
using Microsoft.CodeAnalysis.Diagnostics;
using Sundew.GetText.Generator.Naming;

/// <summary>
/// The MSBuild properties the WPF and Avalonia generators read (the packages' buildTransitive props make them compiler visible).
/// </summary>
/// <param name="Xaml">SundewGetTextXaml: whether the XAML is scanned; only <c>false</c> turns it off.</param>
/// <param name="Extensions">SundewGetTextXamlExtensions: whether a library gets its own Localize and Plural; only <c>false</c> turns it off.</param>
/// <param name="OutputType">The OutputType property; empty when not visible.</param>
/// <param name="RootNamespace">The RootNamespace property, unsanitized; empty when not set.</param>
/// <param name="ProjectName">The MSBuildProjectName property; empty when not visible.</param>
/// <param name="TargetAssemblyProjectName">The _TargetAssemblyProjectName property, the real project name in WPF's temporary project; empty when not visible.</param>
/// <param name="IsAot">Whether PublishAot or IsAotCompatible is true (visible on Avalonia only), so a reflection binding is empty at run time.</param>
internal sealed record XamlGeneratorOptions(bool Xaml, bool Extensions, string OutputType, string RootNamespace, string ProjectName, string TargetAssemblyProjectName, bool IsAot)
{
    private const string Prefix = "build_property.";

    /// <summary>
    /// Gets a value indicating whether the project is a library.
    /// </summary>
    public bool IsLibrary => string.Equals(this.OutputType, "Library", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Gets a value indicating whether the project is an application.
    /// </summary>
    public bool IsApplication => string.Equals(this.OutputType, "WinExe", StringComparison.OrdinalIgnoreCase) || string.Equals(this.OutputType, "Exe", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Gets a value indicating whether this compilation is the temporary assembly WPF compiles before its second markup pass when XAML uses
    /// a type of its own project (<c>&lt;Project&gt;_&lt;random&gt;_wpftmp</c>), whose diagnostics would repeat those of the real compilation.
    /// </summary>
    public bool IsWpfTemporaryPass => ProjectNamespace.IsWpfTemporaryProject(this.ProjectName);

    /// <summary>
    /// Reads the options.
    /// </summary>
    /// <param name="options">The global analyzer config options.</param>
    /// <returns>The options.</returns>
    public static XamlGeneratorOptions From(AnalyzerConfigOptions options)
    {
        return new XamlGeneratorOptions(
            !IsFalse(Get(options, "SundewGetTextXaml")),
            !IsFalse(Get(options, "SundewGetTextXamlExtensions")),
            Get(options, "OutputType") ?? string.Empty,
            Get(options, "RootNamespace") ?? string.Empty,
            Get(options, "MSBuildProjectName") ?? string.Empty,
            Get(options, "_TargetAssemblyProjectName") ?? string.Empty,
            IsTrue(Get(options, "PublishAot")) || IsTrue(Get(options, "IsAotCompatible")));
    }

    private static string? Get(AnalyzerConfigOptions options, string name)
    {
        return options.TryGetValue(Prefix + name, out var value) ? value.Trim() : null;
    }

    private static bool IsTrue(string? value)
    {
        return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsFalse(string? value)
    {
        return string.Equals(value, "false", StringComparison.OrdinalIgnoreCase);
    }
}
