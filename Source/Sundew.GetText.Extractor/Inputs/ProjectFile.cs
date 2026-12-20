// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProjectFile.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Inputs;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

/// <summary>
/// What sgx reads from a .csproj, as XML and without MSBuild: names, the XAML platform, references and catalog items.
/// </summary>
internal sealed class ProjectFile
{
    private static readonly string[] TestFrameworks = { "TUnit", "xunit", "xunit.v3", "NUnit", "MSTest", "MSTest.TestFramework", "Microsoft.NET.Test.Sdk" };

    private ProjectFile(string path)
    {
        this.Path = path;
        this.Directory = System.IO.Path.GetDirectoryName(path)!;
        this.Name = System.IO.Path.GetFileNameWithoutExtension(path);
    }

    /// <summary>
    /// Gets the full path of the .csproj.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Gets the folder of the .csproj.
    /// </summary>
    public string Directory { get; }

    /// <summary>
    /// Gets the file name without extension.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the assembly name: <c>AssemblyName</c>, else the file name.
    /// </summary>
    public string AssemblyName { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the root namespace: <c>RootNamespace</c>, else the assembly name.
    /// </summary>
    public string RootNamespace { get; private set; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether the project sets <c>UseWPF</c>.
    /// </summary>
    public bool UseWpf { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the project sets <c>UseWinUI</c> or references Microsoft.WindowsAppSDK.
    /// </summary>
    public bool UseWinUI { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the project references Avalonia.
    /// </summary>
    public bool UseAvalonia { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the project references Sundew.GetText (a package or project) or sets a <c>UseSundewGetText*Generator</c>.
    /// </summary>
    public bool UsesSundewGetText { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the project is a test project.
    /// </summary>
    public bool IsTestProject { get; private set; }

    /// <summary>
    /// Gets the <c>Include</c> of every <c>SundewGetTextCatalog</c> and <c>SundewGetTextPo</c> item, in order.
    /// </summary>
    public IReadOnlyList<string> CatalogIncludes { get; private set; } = Array.Empty<string>();

    /// <summary>
    /// Gets a value indicating whether the project sets <c>SundewGetTextExtract</c> to <c>false</c>: sgx skips it unless it is named as an input.
    /// </summary>
    public bool ExtractDisabled { get; private set; }

    /// <summary>
    /// Gets the ids of the project's <c>NoWarn</c>, compared case-insensitively as the C# compiler does.
    /// </summary>
    public IReadOnlySet<string> NoWarn { get; private set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the <c>SundewGetTextAlias</c> items: the user's own wrapper methods, in order.
    /// </summary>
    public IReadOnlyList<ProjectAlias> Aliases { get; private set; } = Array.Empty<ProjectAlias>();

    /// <summary>
    /// Gets a value indicating whether sgx extracts the project: it uses Sundew.GetText, is not a test project and does not set
    /// <c>SundewGetTextExtract</c> to <c>false</c>.
    /// </summary>
    public bool IsInScope => this.UsesSundewGetText && !this.IsTestProject && !this.ExtractDisabled;

    /// <summary>
    /// Reads a .csproj.
    /// </summary>
    /// <param name="path">The full path.</param>
    /// <returns>The project.</returns>
    /// <exception cref="InvalidDataException">The file is not a project file.</exception>
    public static ProjectFile Read(string path)
    {
        XDocument document;
        try
        {
            document = XDocument.Load(path, LoadOptions.SetLineInfo);
        }
        catch (XmlException exception)
        {
            throw new InvalidDataException(path + "(" + exception.LineNumber + "," + exception.LinePosition + "): " + exception.Message, exception);
        }

        var project = new ProjectFile(path);
        var root = document.Root!;
        string? Property(string name) => root.Descendants().LastOrDefault(x => x.Name.LocalName == name && x.Parent?.Name.LocalName == "PropertyGroup")?.Value.Trim();
        bool IsTrue(string? value) => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

        project.AssemblyName = NonEmpty(Property("AssemblyName")) ?? project.Name;
        project.RootNamespace = NonEmpty(Property("RootNamespace")) ?? project.AssemblyName;
        var items = root.Descendants().Where(x => x.Parent?.Name.LocalName == "ItemGroup").ToList();
        var packageReferences = items.Where(x => x.Name.LocalName == "PackageReference").Select(x => (string?)x.Attribute("Include") ?? string.Empty).ToList();
        var projectReferences = items.Where(x => x.Name.LocalName == "ProjectReference")
            .Select(x => System.IO.Path.GetFileNameWithoutExtension(((string?)x.Attribute("Include") ?? string.Empty).Replace('\\', '/')))
            .ToList();
        project.UseWpf = IsTrue(Property("UseWPF"));
        project.UseWinUI = IsTrue(Property("UseWinUI")) || packageReferences.Any(x => x.StartsWith("Microsoft.WindowsAppSDK", StringComparison.OrdinalIgnoreCase));
        project.UseAvalonia = packageReferences.Any(x => x.StartsWith("Avalonia", StringComparison.OrdinalIgnoreCase));
        project.UsesSundewGetText = packageReferences.Concat(projectReferences).Any(x => x.StartsWith("Sundew.GetText", StringComparison.OrdinalIgnoreCase))
            || root.Descendants().Any(x => x.Name.LocalName.StartsWith("UseSundewGetText", StringComparison.Ordinal) && x.Name.LocalName.EndsWith("Generator", StringComparison.Ordinal) && IsTrue(x.Value.Trim()));
        project.IsTestProject = IsTrue(Property("IsTestProject"))
            || packageReferences.Any(x => TestFrameworks.Contains(x, StringComparer.OrdinalIgnoreCase))
            || project.Name.EndsWith(".Tests", StringComparison.Ordinal)
            || project.Name.EndsWith(".Test", StringComparison.Ordinal);
        project.CatalogIncludes = items
            .Where(x => x.Name.LocalName is "SundewGetTextCatalog" or "SundewGetTextPo")
            .Select(x => (string?)x.Attribute("Include"))
            .Where(x => !string.IsNullOrEmpty(x))
            .Select(x => x!)
            .ToList();
        project.ExtractDisabled = string.Equals(NonEmpty(Property("SundewGetTextExtract")), "false", StringComparison.OrdinalIgnoreCase);
        project.NoWarn = ReadNoWarn(root.Descendants().Where(x => x.Name.LocalName == "NoWarn" && x.Parent?.Name.LocalName == "PropertyGroup"));
        project.Aliases = items.Where(x => x.Name.LocalName == "SundewGetTextAlias").SelectMany(ReadAliases).ToList();
        return project;
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return this.Path;
    }

    private static HashSet<string> ReadNoWarn(IEnumerable<XElement> elements)
    {
        // As MSBuild builds NoWarn up: every NoWarn in document order, conditions taken as true. A value with $(NoWarn) adds to the ids
        // before it; an unconditional value without it replaces them; a conditional one adds to them, since sgx cannot tell whether its
        // condition holds. As csc reads the result: ids separated by ';' or ',', compared case-insensitively; a property such as $(NoWarn)
        // is not evaluated, so it is dropped.
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var element in elements)
        {
            var value = element.Value;
            var isConditional = element.Attribute("Condition") != null || element.Parent?.Attribute("Condition") != null;
            if (!isConditional && !value.Contains("$(NoWarn)", StringComparison.OrdinalIgnoreCase))
            {
                ids.Clear();
            }

            foreach (var token in value.Split(new[] { ';', ',', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!token.Contains("$(", StringComparison.Ordinal))
                {
                    ids.Add(token);
                }
            }
        }

        return ids;
    }

    private static IEnumerable<ProjectAlias> ReadAliases(XElement item)
    {
        var include = (string?)item.Attribute("Include") ?? string.Empty;
        var kind = ((string?)item.Attribute("As") ?? item.Elements().LastOrDefault(x => x.Name.LocalName == "As")?.Value)?.Trim();
        var line = ((IXmlLineInfo)item).HasLineInfo() ? ((IXmlLineInfo)item).LineNumber : 1;
        var column = ((IXmlLineInfo)item).HasLineInfo() ? Math.Max(1, ((IXmlLineInfo)item).LinePosition - 1) : 1; // the '<', as MSBuild reports items
        foreach (var name in include.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            yield return new ProjectAlias(name, string.IsNullOrEmpty(kind) ? null : kind, line, column);
        }
    }

    private static string? NonEmpty(string? value)
    {
        return string.IsNullOrEmpty(value) || value.Contains("$(", StringComparison.Ordinal) ? null : value;
    }
}
