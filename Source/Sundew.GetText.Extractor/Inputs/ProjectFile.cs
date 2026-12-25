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
using Sundew.GetText.Generator.Naming;

/// <summary>
/// What sgx reads from a project: names, the XAML platform, references and catalog items. MSBuild evaluates the project
/// (<see cref="ProjectEvaluator"/>), so values from Directory.Build.props, imports and properties are seen; without an evaluation the
/// .csproj is read as XML.
/// </summary>
internal sealed class ProjectFile
{
    private static readonly string[] TestFrameworks = { "TUnit", "xunit", "xunit.v3", "NUnit", "MSTest", "MSTest.TestFramework", "Microsoft.NET.Test.Sdk" };
    private static readonly string[] XamlRuntimes = { "Sundew.GetText.Wpf", "Sundew.GetText.Avalonia", "Sundew.GetText.WinUI" };
    private static readonly string[] XamlGeneratorSwitches = { "UseSundewGetTextWpfGenerator", "UseSundewGetTextAvaloniaGenerator", "UseSundewGetTextWinUIGenerator" };
    private static readonly string[] GeneratorSwitches = new[] { "UseSundewGetTextGenerator" }.Concat(XamlGeneratorSwitches).ToArray();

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
    /// Gets a value indicating whether MSBuild evaluated the project; otherwise the .csproj was read as XML.
    /// </summary>
    public bool IsEvaluated { get; private set; }

    /// <summary>
    /// Gets the assembly name: <c>AssemblyName</c>, else the file name.
    /// </summary>
    public string AssemblyName { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the root namespace: <c>RootNamespace</c>, else the assembly name.
    /// </summary>
    public string RootNamespace { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the namespace the XAML generators emit a library's <c>Localize</c> and <c>Plural</c> extensions into: the root namespace as a
    /// C# namespace name, without <c>@</c>.
    /// </summary>
    public string ExtensionNamespace => IdentifierSanitizer.SanitizeNamespace(this.RootNamespace).Replace("@", string.Empty, StringComparison.Ordinal);

    /// <summary>
    /// Gets the output type: <c>OutputType</c>, else <c>Library</c>.
    /// </summary>
    public string OutputType { get; private set; } = "Library";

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
    /// Gets a value indicating whether the project references Sundew.GetText.Wpf, Sundew.GetText.Avalonia or Sundew.GetText.WinUI, or MSBuild
    /// imported their build files (as NuGet does for a package that comes through a reference).
    /// </summary>
    public bool ReferencesXamlRuntime { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the XAML generators may emit the project's own <c>Localize</c> and <c>Plural</c> extensions: it does not
    /// set <c>SundewGetTextXaml</c> or <c>SundewGetTextXamlExtensions</c> to <c>false</c>.
    /// </summary>
    public bool XamlExtensionsEnabled { get; private set; } = true;

    /// <summary>
    /// Gets a value indicating whether the project is a test project.
    /// </summary>
    public bool IsTestProject { get; private set; }

    /// <summary>
    /// Gets the full paths of the projects the project references.
    /// </summary>
    public IReadOnlyList<string> ProjectReferences { get; private set; } = Array.Empty<string>();

    /// <summary>
    /// Gets the <c>Include</c> of every <c>SundewGetTextCatalog</c> and <c>SundewGetTextPo</c> item of the .csproj, in order, then, of an
    /// evaluated project, one path per item defined in another file (such as Directory.Build.props) whose folder is that of the item's
    /// wildcard. The <c>.po</c> items Sundew.GetText adds for every <c>.po</c> below the project are not among them.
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
    /// Gets a value indicating whether the project is a library, the only kind the XAML generators emit its own extensions for.
    /// </summary>
    public bool IsLibrary => string.Equals(this.OutputType, "Library", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Reads a .csproj as XML.
    /// </summary>
    /// <param name="path">The full path.</param>
    /// <returns>The project.</returns>
    /// <exception cref="InvalidDataException">The file is not a project file.</exception>
    public static ProjectFile Read(string path)
    {
        return Read(path, null);
    }

    /// <summary>
    /// Reads a project from its evaluation; the .csproj gives the lines of its alias items and the catalog items as written.
    /// </summary>
    /// <param name="path">The full path.</param>
    /// <param name="evaluation">The evaluation, or <see langword="null"/> to read the .csproj as XML alone.</param>
    /// <returns>The project.</returns>
    /// <exception cref="InvalidDataException">The file is not a project file.</exception>
    public static ProjectFile Read(string path, ProjectEvaluation? evaluation)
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
        var xmlItems = root.Descendants().Where(x => x.Parent?.Name.LocalName == "ItemGroup").ToList();
        var xmlCatalogIncludes = xmlItems
            .Where(x => x.Name.LocalName is "SundewGetTextCatalog" or "SundewGetTextPo")
            .Select(x => (string?)x.Attribute("Include"))
            .Where(x => !string.IsNullOrEmpty(x))
            .Select(x => x!)
            .ToList();
        var xmlAliases = xmlItems.Where(x => x.Name.LocalName == "SundewGetTextAlias").SelectMany(x => ReadAliases(x, path)).ToList();
        if (evaluation != null)
        {
            project.ReadEvaluation(evaluation, xmlCatalogIncludes, xmlAliases);
            return project;
        }

        string? Property(string name) => NonEmpty(root.Descendants().LastOrDefault(x => x.Name.LocalName == name && x.Parent?.Name.LocalName == "PropertyGroup")?.Value.Trim());
        var packageReferences = xmlItems.Where(x => x.Name.LocalName == "PackageReference").Select(x => (string?)x.Attribute("Include") ?? string.Empty).ToList();
        var projectReferences = xmlItems.Where(x => x.Name.LocalName == "ProjectReference")
            .Select(x => ((string?)x.Attribute("Include") ?? string.Empty).Replace('\\', '/'))
            .Where(x => x.Length != 0)
            .Select(x => System.IO.Path.GetFullPath(System.IO.Path.Combine(project.Directory, x)))
            .ToList();
        var switches = root.Descendants()
            .Where(x => x.Name.LocalName.StartsWith("UseSundewGetText", StringComparison.Ordinal) && x.Name.LocalName.EndsWith("Generator", StringComparison.Ordinal) && IsTrue(x.Value.Trim()))
            .Select(x => x.Name.LocalName)
            .ToList();
        project.Set(
            Property,
            name => IsTrue(Property(name)),
            packageReferences,
            projectReferences,
            switches,
            false);
        project.CatalogIncludes = xmlCatalogIncludes;
        project.NoWarn = ReadNoWarn(root.Descendants().Where(x => x.Name.LocalName == "NoWarn" && x.Parent?.Name.LocalName == "PropertyGroup"));
        project.Aliases = xmlAliases;
        return project;
    }

    /// <summary>
    /// Determines whether an evaluation shows that a project may use Sundew.GetText: it references a package or project whose name starts
    /// with Sundew.GetText, or sets a <c>UseSundewGetText*Generator</c>.
    /// </summary>
    /// <param name="evaluation">The evaluation.</param>
    /// <returns><see langword="true"/> when it may.</returns>
    public static bool MayUseSundewGetText(ProjectEvaluation evaluation)
    {
        return GetReferenceNames(evaluation).Any(IsSundewGetText) || GeneratorSwitches.Any(evaluation.IsTrue);
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return this.Path;
    }

    private static bool IsTrue(string? value) => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

    private static bool IsFalse(string? value) => string.Equals(value, "false", StringComparison.OrdinalIgnoreCase);

    private static bool IsSundewGetText(string name) => name.StartsWith("Sundew.GetText", StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<string> GetReferenceNames(ProjectEvaluation evaluation)
    {
        return evaluation.GetItems("PackageReference").Select(x => x.Identity)
            .Concat(evaluation.GetItems("ProjectReference").Select(x => System.IO.Path.GetFileNameWithoutExtension(x.Identity.Replace('\\', '/'))));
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

            AddNoWarn(ids, value);
        }

        return ids;
    }

    private static void AddNoWarn(HashSet<string> ids, string value)
    {
        foreach (var token in value.Split(new[] { ';', ',', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (!token.Contains("$(", StringComparison.Ordinal))
            {
                ids.Add(token);
            }
        }
    }

    private static IEnumerable<ProjectAlias> ReadAliases(XElement item, string path)
    {
        var include = (string?)item.Attribute("Include") ?? string.Empty;
        string? GetMetadata(string name)
        {
            var value = ((string?)item.Attribute(name) ?? item.Elements().LastOrDefault(x => x.Name.LocalName == name)?.Value)?.Trim();
            return string.IsNullOrEmpty(value) ? null : value;
        }

        var line = ((IXmlLineInfo)item).HasLineInfo() ? ((IXmlLineInfo)item).LineNumber : 1;
        var column = ((IXmlLineInfo)item).HasLineInfo() ? Math.Max(1, ((IXmlLineInfo)item).LinePosition - 1) : 1; // the '<', as MSBuild reports items
        foreach (var name in include.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            yield return new ProjectAlias(name, GetMetadata("As"), GetMetadata("Generate"), path, line, column);
        }
    }

    private static string? NonEmpty(string? value)
    {
        return string.IsNullOrEmpty(value) || value.Contains("$(", StringComparison.Ordinal) ? null : value;
    }

    private void Set(Func<string, string?> property, Func<string, bool> isTrue, IReadOnlyList<string> packageReferences, IReadOnlyList<string> projectReferences, IReadOnlyList<string> generatorSwitches, bool hasXamlBuildFiles)
    {
        var referenceNames = packageReferences.Concat(projectReferences.Select(System.IO.Path.GetFileNameWithoutExtension)).Select(x => x ?? string.Empty).ToList();
        this.AssemblyName = property("AssemblyName") ?? this.Name;
        this.RootNamespace = property("RootNamespace") ?? this.AssemblyName;
        this.OutputType = property("OutputType") ?? "Library";
        this.UseWpf = isTrue("UseWPF");
        this.UseWinUI = isTrue("UseWinUI") || packageReferences.Any(x => x.StartsWith("Microsoft.WindowsAppSDK", StringComparison.OrdinalIgnoreCase));
        this.UseAvalonia = packageReferences.Any(x => x.StartsWith("Avalonia", StringComparison.OrdinalIgnoreCase));
        this.UsesSundewGetText = referenceNames.Any(IsSundewGetText) || generatorSwitches.Count != 0;
        this.ReferencesXamlRuntime = hasXamlBuildFiles
            || referenceNames.Any(x => XamlRuntimes.Contains(x, StringComparer.OrdinalIgnoreCase))
            || generatorSwitches.Any(x => XamlGeneratorSwitches.Contains(x, StringComparer.Ordinal));
        this.XamlExtensionsEnabled = !IsFalse(property("SundewGetTextXaml")) && !IsFalse(property("SundewGetTextXamlExtensions"));
        this.IsTestProject = isTrue("IsTestProject")
            || packageReferences.Any(x => TestFrameworks.Contains(x, StringComparer.OrdinalIgnoreCase))
            || this.Name.EndsWith(".Tests", StringComparison.Ordinal)
            || this.Name.EndsWith(".Test", StringComparison.Ordinal);
        this.ExtractDisabled = IsFalse(property("SundewGetTextExtract"));
        this.ProjectReferences = projectReferences;
    }

    private void ReadEvaluation(ProjectEvaluation evaluation, List<string> xmlCatalogIncludes, List<ProjectAlias> xmlAliases)
    {
        this.IsEvaluated = true;
        var projectReferences = evaluation.GetItems("ProjectReference")
            .Select(x => x.GetMetadata("FullPath") ?? System.IO.Path.GetFullPath(System.IO.Path.Combine(this.Directory, x.Identity)))
            .ToList();

        // The XAML packages' build files set SundewGetTextXamlExtensions, so it has a value when NuGet imported them, also for a package that
        // comes through a reference.
        this.Set(
            evaluation.GetProperty,
            evaluation.IsTrue,
            evaluation.GetItems("PackageReference").Select(x => x.Identity).ToList(),
            projectReferences,
            GeneratorSwitches.Where(evaluation.IsTrue).ToList(),
            evaluation.GetProperty("SundewGetTextXamlExtensions") != null);
        var catalogIncludes = new List<string>(xmlCatalogIncludes);
        foreach (var item in evaluation.GetItems("SundewGetTextCatalog").Concat(evaluation.GetItems("SundewGetTextPo")))
        {
            var definingFile = item.GetMetadata("DefiningProjectFullPath");
            if (definingFile is null || this.IsDefinedHere(definingFile) || string.Equals(System.IO.Path.GetFileName(definingFile), "Sundew.GetText.targets", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // The folder of the item's wildcard: its full path without the part ** matched.
            var fullPath = item.GetMetadata("FullPath");
            if (fullPath != null)
            {
                var folder = System.IO.Path.GetDirectoryName(fullPath)!;
                var recursive = (item.GetMetadata("RecursiveDir") ?? string.Empty).TrimEnd('\\', '/');
                if (recursive.Length != 0 && folder.EndsWith(recursive, StringComparison.OrdinalIgnoreCase))
                {
                    folder = folder.Substring(0, folder.Length - recursive.Length).TrimEnd('\\', '/');
                }

                catalogIncludes.Add(System.IO.Path.Combine(folder, System.IO.Path.GetFileName(fullPath)));
            }
        }

        this.CatalogIncludes = catalogIncludes;
        var noWarn = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        AddNoWarn(noWarn, evaluation.GetProperty("NoWarn") ?? string.Empty);
        this.NoWarn = noWarn;
        this.Aliases = this.GetAliases(evaluation, xmlAliases);
    }

    private List<ProjectAlias> GetAliases(ProjectEvaluation evaluation, List<ProjectAlias> xmlAliases)
    {
        // An item of the .csproj keeps its line: the n-th evaluated item with an Include and an As is the n-th written one, or with the Include
        // alone when its As is written with a property. An item of another file, such as Directory.Build.props, is reported in that file, at its
        // start.
        var aliases = new List<ProjectAlias>();
        var used = new HashSet<ProjectAlias>(ReferenceEqualityComparer.Instance);
        foreach (var item in evaluation.GetItems("SundewGetTextAlias"))
        {
            var include = item.Identity.Trim();
            var kind = item.GetMetadata("As");
            var generate = item.GetMetadata("Generate");
            var definingFile = item.GetMetadata("DefiningProjectFullPath") ?? this.Path;
            if (!this.IsDefinedHere(definingFile))
            {
                aliases.Add(new ProjectAlias(include, kind, generate, definingFile, 1, 1));
                continue;
            }

            var candidates = xmlAliases.Where(x => x.Include == include && !used.Contains(x)).ToList();
            var written = candidates.FirstOrDefault(x => x.As == kind) ?? candidates.FirstOrDefault();
            if (written != null)
            {
                used.Add(written);
            }

            aliases.Add(new ProjectAlias(include, kind, generate, this.Path, written?.Line ?? 1, written?.Column ?? 1));
        }

        return aliases;
    }

    private bool IsDefinedHere(string definingFile)
    {
        return string.Equals(System.IO.Path.GetFullPath(definingFile), this.Path, StringComparison.OrdinalIgnoreCase);
    }
}
