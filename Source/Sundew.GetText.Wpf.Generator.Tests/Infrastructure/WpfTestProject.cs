// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WpfTestProject.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Generator.Tests.Infrastructure;

using System;
using System.Collections.Generic;

/// <summary>
/// The input of a WPF generator run: sources, MSBuild properties and XAML files.
/// </summary>
public sealed class WpfTestProject
{
    public const string Sgt = "https://github.com/sundews/Sundew.GetText";

    /// <summary>
    /// Initializes a new instance of the <see cref="WpfTestProject"/> class with the values of the package's buildTransitive props, as an app.
    /// </summary>
    /// <param name="sources">The C# sources.</param>
    public WpfTestProject(params string[] sources)
    {
        this.Sources.AddRange(sources);
        this.Properties["SundewGetTextXaml"] = "true";
        this.Properties["SundewGetTextXamlExtensions"] = "true";
        this.Properties["OutputType"] = "WinExe";
        this.Properties["RootNamespace"] = "Probe";
        this.Properties["MSBuildProjectName"] = "Probe";
    }

    public List<string> Sources { get; } = new();

    /// <summary>
    /// Gets or sets the assembly name, which is also the default domain.
    /// </summary>
    public string AssemblyName { get; set; } = "Probe";

    /// <summary>
    /// Gets the MSBuild properties without the build_property. prefix.
    /// </summary>
    public Dictionary<string, string> Properties { get; } = new();

    public List<XamlFile> XamlFiles { get; } = new();

    /// <summary>
    /// Gets or sets a value indicating whether Sundew.GetText.Wpf is left out of the references.
    /// </summary>
    public bool WithoutRuntime { get; set; }

    public WpfTestProject AsLibrary(string rootNamespace = "Probe.Library")
    {
        this.Properties["OutputType"] = "Library";
        this.Properties["RootNamespace"] = rootNamespace;
        this.Properties["MSBuildProjectName"] = rootNamespace;
        this.AssemblyName = rootNamespace;
        return this;
    }

    /// <summary>
    /// Makes this the temporary compilation WPF builds before its second markup pass.
    /// </summary>
    /// <returns>This project.</returns>
    public WpfTestProject AsTemporaryPass()
    {
        this.Properties["MSBuildProjectName"] += "_ab12cd34_wpftmp";
        return this;
    }

    /// <summary>
    /// Adds a file whose root is a UserControl with the given body, at Views/{name}.xaml.
    /// </summary>
    /// <param name="name">The control name.</param>
    /// <param name="body">The XAML inside the UserControl.</param>
    /// <param name="extraNamespaces">More xmlns declarations.</param>
    /// <returns>This project.</returns>
    public WpfTestProject AddControl(string name, string body, string extraNamespaces = "")
    {
        this.XamlFiles.Add(new XamlFile("C:/Probe/Views/" + name + ".xaml", CreateControl(name, body, extraNamespaces)));
        return this;
    }

    /// <summary>
    /// Creates the text of a UserControl whose body starts on line 5, column 1.
    /// </summary>
    /// <param name="name">The control name.</param>
    /// <param name="body">The XAML inside the UserControl.</param>
    /// <param name="extraNamespaces">More xmlns declarations.</param>
    /// <returns>The XAML.</returns>
    public static string CreateControl(string name, string body, string extraNamespaces = "")
    {
        return "<UserControl x:Class=\"Probe.Views." + name + "\"" + "\n"
            + "      xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"" + "\n"
            + "      xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"" + "\n"
            + "      xmlns:sgt=\"" + Sgt + "\"" + (extraNamespaces.Length == 0 ? string.Empty : " " + extraNamespaces) + ">" + "\n"
            + body + "\n"
            + "</UserControl>";
    }
}
