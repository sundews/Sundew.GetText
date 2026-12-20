// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AvaloniaTestProject.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------
namespace Sundew.GetText.Avalonia.Generator.Tests.Infrastructure;

using System.Collections.Generic;

/// <summary>
/// The input of an Avalonia generator run: sources, MSBuild properties and XAML files.
/// </summary>
public sealed class AvaloniaTestProject
{
    public const string Sgt = "https://github.com/sundews/Sundew.GetText";

    /// <summary>
    /// Initializes a new instance of the <see cref="AvaloniaTestProject"/> class with the values of the package's buildTransitive props, as an app.
    /// </summary>
    /// <param name="sources">The C# sources.</param>
    public AvaloniaTestProject(params string[] sources)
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
    /// Gets or sets a value indicating whether Sundew.GetText.Avalonia is left out of the references.
    /// </summary>
    public bool WithoutRuntime { get; set; }

    public AvaloniaTestProject AsLibrary(string rootNamespace = "Probe.Library")
    {
        this.Properties["OutputType"] = "Library";
        this.Properties["RootNamespace"] = rootNamespace;
        this.Properties["MSBuildProjectName"] = rootNamespace;
        this.AssemblyName = rootNamespace;
        return this;
    }

    /// <summary>
    /// Marks the project as compiled for NativeAOT, as PublishAot or IsAotCompatible does.
    /// </summary>
    /// <param name="property">The property that says so.</param>
    /// <returns>This project.</returns>
    public AvaloniaTestProject AsAot(string property = "PublishAot")
    {
        this.Properties[property] = "true";
        return this;
    }

    /// <summary>
    /// Adds a file whose root is a UserControl with the given body, at Views/{name}.axaml.
    /// </summary>
    /// <param name="name">The control name.</param>
    /// <param name="body">The XAML inside the UserControl.</param>
    /// <param name="extraNamespaces">More xmlns declarations.</param>
    /// <returns>This project.</returns>
    public AvaloniaTestProject AddControl(string name, string body, string extraNamespaces = "")
    {
        this.XamlFiles.Add(new XamlFile("C:/Probe/Views/" + name + ".axaml", CreateControl(name, body, extraNamespaces)));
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
            + "      xmlns=\"https://github.com/avaloniaui\"" + "\n"
            + "      xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"" + "\n"
            + "      xmlns:sgt=\"" + Sgt + "\"" + (extraNamespaces.Length == 0 ? string.Empty : " " + extraNamespaces) + ">" + "\n"
            + body + "\n"
            + "</UserControl>";
    }
}
