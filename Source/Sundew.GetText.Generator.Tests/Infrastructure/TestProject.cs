// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestProject.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// The input of a generator run: sources, MSBuild properties, additional files and the target.
/// </summary>
public sealed class TestProject
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TestProject"/> class with the values of the package's build/Sundew.GetText.props.
    /// </summary>
    /// <param name="sources">The C# sources.</param>
    public TestProject(params string[] sources)
    {
        this.Sources.AddRange(sources);
        this.Properties["SundewGetTextTexts"] = "true";
        this.Properties["SundewGetTextGlobalUsing"] = "true";
        this.Properties["SundewGetTextEnumTexts"] = "true";
        this.Properties["SundewGetTextPluralRules"] = "false";
        this.Properties["SundewGetTextReferencedCatalogs"] = "true";
        this.Properties["SundewGetTextModuleInitializerPolyfill"] = "auto";
        this.Properties["SundewGetTextCallerArgumentExpressionPolyfill"] = "auto";
        this.Properties["RootNamespace"] = "Probe";
    }

    public List<string> Sources { get; } = new();

    /// <summary>
    /// Gets or sets the assembly name, which is also the default domain. Unique by default, so registrations of parallel tests do not meet.
    /// </summary>
    public string AssemblyName { get; set; } = "Gen" + Guid.NewGuid().ToString("N");

    public LanguageVersion LanguageVersion { get; set; } = LanguageVersion.Latest;

    /// <summary>
    /// Gets the MSBuild properties without the build_property. prefix; remove a key to simulate a project without the package's props.
    /// </summary>
    public Dictionary<string, string> Properties { get; } = new();

    public List<(string Path, string Text)> AdditionalFiles { get; } = new();

    public TargetKind Target { get; set; } = TargetKind.Net10;

    /// <summary>
    /// Gets or sets a value indicating whether PolySharp's generators run in the driver and its compiler-visible properties are present.
    /// </summary>
    public bool WithPolySharp { get; set; }

    public bool WithoutCore { get; set; }

    public List<Microsoft.CodeAnalysis.MetadataReference> References { get; } = new();
}
