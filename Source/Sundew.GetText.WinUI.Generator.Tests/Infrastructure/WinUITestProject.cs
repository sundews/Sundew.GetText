// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WinUITestProject.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Tests.Infrastructure;

using System;
using System.Collections.Generic;

/// <summary>
/// The input of a WinUI generator run: sources, MSBuild properties and XAML files.
/// </summary>
public sealed class WinUITestProject
{
    public const string Sgt = "using:Sundew.GetText";

    /// <summary>
    /// Initializes a new instance of the <see cref="WinUITestProject"/> class with the values of the package's buildTransitive props, as an app.
    /// </summary>
    /// <param name="sources">The C# sources.</param>
    public WinUITestProject(params string[] sources)
    {
        this.Sources.AddRange(sources);
        this.Properties["SundewGetTextXaml"] = "true";
        this.Properties["SundewGetTextXamlExtensions"] = "true";
        this.Properties["OutputType"] = "WinExe";
        this.Properties["RootNamespace"] = "Probe";
        this.Properties["SundewGetTextXamlPasses"] = "marked";
        this.Properties["ProjectDir"] = "C:\\Probe\\";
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
    /// Gets or sets a value indicating whether the compilation has the empty XamlTypeInfo.g.cs of WinUI's XamlPreCompile pass and, when the
    /// passes are marked and the test sets no SundewGetTextXamlPreCompile, the mark of that pass.
    /// </summary>
    public bool XamlPass1 { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether Sundew.GetText.WinUI is left out of the references.
    /// </summary>
    public bool WithoutRuntime { get; set; }

    public WinUITestProject AsLibrary(string rootNamespace = "Probe.Library")
    {
        this.Properties["OutputType"] = "Library";
        this.Properties["RootNamespace"] = rootNamespace;
        this.AssemblyName = rootNamespace;
        return this;
    }

    /// <summary>
    /// Adds a page file whose root is a Page with the given body, at Views/{name}.xaml with the app's ms-appx URI.
    /// </summary>
    /// <param name="name">The page name.</param>
    /// <param name="body">The XAML inside the Page.</param>
    /// <param name="extraNamespaces">More xmlns declarations.</param>
    /// <returns>This project.</returns>
    public WinUITestProject AddPage(string name, string body, string extraNamespaces = "")
    {
        var text = "<Page x:Class=\"Probe.Views." + name + "\"" + Environment.NewLine
            + "      xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"" + Environment.NewLine
            + "      xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"" + Environment.NewLine
            + "      xmlns:sgt=\"" + Sgt + "\"" + (extraNamespaces.Length == 0 ? string.Empty : " " + extraNamespaces) + ">" + Environment.NewLine
            + body + Environment.NewLine
            + "</Page>";
        this.XamlFiles.Add(new XamlFile("C:/Probe/Views/" + name + ".xaml", text, "ms-appx:///Views/" + name + ".xaml"));
        return this;
    }
}
