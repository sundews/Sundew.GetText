// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtensionOwners.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction.Xaml;

using System;
using System.Collections.Generic;
using System.Linq;
using Sundew.GetText.Extractor.Inputs;
using XamlNamespaces = Sundew.GetText.Xaml.Generator.Xaml.XamlNamespaces;

/// <summary>
/// Decides which input project a library's <c>{l:Localize}</c> and <c>{l:Plural}</c> come from, the way XAML finds the type of an XML
/// namespace. The WPF, Avalonia and WinUI generators emit these extensions into a project's root namespace when the project is a library
/// with XAML files that references the platform's Sundew.GetText package and does not set <c>SundewGetTextXaml</c> or
/// <c>SundewGetTextXamlExtensions</c> to <c>false</c>; only such a project owns them.
/// </summary>
internal sealed class ExtensionOwners
{
    private readonly List<Input> inputs;
    private readonly Dictionary<string, ProjectFile> projectsByPath = new Dictionary<string, ProjectFile>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, HashSet<string>> referencesByPath = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new instance of the <see cref="ExtensionOwners"/> class.
    /// </summary>
    /// <param name="inputs">The projects in scope, each with its domain and whether it has XAML or AXAML files.</param>
    /// <param name="allProjects">Every project the inputs name, so the projects a project references can be followed.</param>
    public ExtensionOwners(IEnumerable<(ProjectFile Project, string Domain, bool HasXaml)> inputs, IEnumerable<ProjectFile> allProjects)
    {
        var list = inputs.ToList();
        foreach (var project in allProjects.Concat(list.Select(x => x.Project)))
        {
            this.projectsByPath.TryAdd(project.Path, project);
        }

        this.inputs = list.Select(x => new Input(x.Project, x.Domain, x.HasXaml && this.GeneratesExtensions(x.Project))).ToList();
    }

    /// <summary>
    /// Gets the assembly of a <c>clr-namespace:X;assembly=A</c> XML namespace.
    /// </summary>
    /// <param name="xmlNamespace">The XML namespace.</param>
    /// <returns>The assembly, or <see langword="null"/> when it names none.</returns>
    public static string? GetAssembly(string xmlNamespace)
    {
        if (!xmlNamespace.StartsWith("clr-namespace:", StringComparison.Ordinal))
        {
            return null;
        }

        foreach (var part in xmlNamespace.Split(';').Skip(1))
        {
            var separator = part.IndexOf('=', StringComparison.Ordinal);
            if (separator > 0 && string.Equals(part.Substring(0, separator).Trim(), "assembly", StringComparison.Ordinal))
            {
                var assembly = part.Substring(separator + 1).Trim();
                return assembly.Length == 0 ? null : assembly;
            }
        }

        return null;
    }

    /// <summary>
    /// Finds the project whose extension an XML namespace maps, for a XAML file of a project:
    /// <list type="bullet">
    /// <item>WPF <c>clr-namespace:X</c> without <c>;assembly=</c>: the file's own assembly, so the project itself.</item>
    /// <item><c>clr-namespace:X;assembly=A</c>: the input project whose assembly name is A.</item>
    /// <item>Avalonia and WinUI <c>using:X</c> (and Avalonia <c>clr-namespace:X</c>): the project itself when it owns X; else the owner of X
    /// among the projects it references, directly or through others; else the owner of X among the input projects. Several owners are
    /// ambiguous: sgx does not choose.</item>
    /// </list>
    /// </summary>
    /// <param name="project">The project of the XAML file.</param>
    /// <param name="xmlNamespace">The XML namespace of the extension: <c>clr-namespace:</c> or <c>using:</c>.</param>
    /// <param name="platform">The platform of the file.</param>
    /// <returns>The owner.</returns>
    public ExtensionOwner Find(ProjectFile project, string xmlNamespace, XamlPlatformKind platform)
    {
        var clrNamespace = XamlNamespaces.GetClrNamespace(xmlNamespace) ?? string.Empty;
        var self = this.inputs.FirstOrDefault(x => x.Project == project);
        var assembly = GetAssembly(xmlNamespace);
        if (assembly != null)
        {
            if (string.Equals(assembly, project.AssemblyName, StringComparison.OrdinalIgnoreCase))
            {
                return ExtensionOwner.Own;
            }

            var named = this.inputs.FirstOrDefault(x => string.Equals(x.Project.AssemblyName, assembly, StringComparison.OrdinalIgnoreCase));
            return named is null ? ExtensionOwner.Unknown : ToOwner(named, self);
        }

        if (platform == XamlPlatformKind.Wpf && xmlNamespace.StartsWith("clr-namespace:", StringComparison.Ordinal))
        {
            return ExtensionOwner.Own;
        }

        var owners = this.inputs.Where(x => x.GeneratesExtensions && x.Project.ExtensionNamespace == clrNamespace).ToList();
        if (self != null && owners.Contains(self))
        {
            return ExtensionOwner.Own;
        }

        var references = this.GetReferences(project);
        var referenced = owners.Where(x => references.Contains(x.Project.Path)).ToList();
        var candidates = referenced.Count != 0 ? referenced : owners;
        return candidates.Count switch
        {
            0 => ExtensionOwner.Unknown,
            1 => ToOwner(candidates[0], self),
            _ => ExtensionOwner.Ambiguous(candidates.Select(x => x.Project.Name).ToList()),
        };
    }

    private static ExtensionOwner ToOwner(Input owner, Input? self)
    {
        return owner == self || (self != null && owner.Domain == self.Domain) ? ExtensionOwner.Own : ExtensionOwner.Library(owner.Domain);
    }

    private bool GeneratesExtensions(ProjectFile project)
    {
        // The Sundew.GetText package of the platform may come through a referenced project, as NuGet passes packages on.
        return project.IsLibrary
            && project.XamlExtensionsEnabled
            && (project.ReferencesXamlRuntime || this.GetReferences(project).Any(x => this.projectsByPath.TryGetValue(x, out var referenced) && referenced.ReferencesXamlRuntime));
    }

    private HashSet<string> GetReferences(ProjectFile project)
    {
        // The projects a project references, directly or through the input projects it references.
        if (this.referencesByPath.TryGetValue(project.Path, out var references))
        {
            return references;
        }

        references = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<string>(project.ProjectReferences);
        while (pending.Count != 0)
        {
            var path = pending.Pop();
            if (!references.Add(path) || !this.projectsByPath.TryGetValue(path, out var referenced))
            {
                continue;
            }

            foreach (var next in referenced.ProjectReferences)
            {
                pending.Push(next);
            }
        }

        references.Remove(project.Path);
        this.referencesByPath.Add(project.Path, references);
        return references;
    }

    private sealed record Input(ProjectFile Project, string Domain, bool GeneratesExtensions);
}
