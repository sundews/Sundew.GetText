// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlTypeResolver.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Resolution;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Sundew.GetText.Xaml.Generator.Model;
using Sundew.GetText.Xaml.Generator.Xaml;

/// <summary>
/// Resolves the XAML type names of WPF and Avalonia against the compilation: by the XmlnsDefinition attributes of the assemblies, or by a
/// CLR namespace. A name that is not exactly one type stays unresolved.
/// </summary>
internal sealed class XamlTypeResolver
{
    private readonly Compilation compilation;
    private readonly XamlDialect dialect;
    private readonly string xmlnsDefinitionName;
    private readonly Dictionary<XamlTypeName, INamedTypeSymbol?> types = new Dictionary<XamlTypeName, INamedTypeSymbol?>();
    private Dictionary<string, List<(IAssemblySymbol Assembly, string Namespace)>>? namespaces;

    /// <summary>
    /// Initializes a new instance of the <see cref="XamlTypeResolver"/> class.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="dialect">The dialect.</param>
    public XamlTypeResolver(Compilation compilation, XamlDialect dialect)
    {
        this.compilation = compilation;
        this.dialect = dialect;
        this.xmlnsDefinitionName = dialect == XamlDialect.Avalonia ? "Avalonia.Metadata.XmlnsDefinitionAttribute" : "System.Windows.Markup.XmlnsDefinitionAttribute";
    }

    /// <summary>
    /// Resolves the type of a target. A markup extension is written with or without the Extension suffix, and the one with it goes first.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="isExtension">Whether it is written as a markup extension, in braces.</param>
    /// <returns>The type, or <see langword="null"/>.</returns>
    public INamedTypeSymbol? Resolve(XamlTypeName name, bool isExtension)
    {
        var suffixed = name with { Name = name.Name + "Extension" };
        return isExtension ? this.Resolve(suffixed) ?? this.Resolve(name) : this.Resolve(name) ?? this.Resolve(suffixed);
    }

    private INamedTypeSymbol? Resolve(XamlTypeName name)
    {
        if (!this.types.TryGetValue(name, out var type))
        {
            type = this.ResolveCore(name);
            this.types[name] = type;
        }

        return type;
    }

    private INamedTypeSymbol? ResolveCore(XamlTypeName name)
    {
        var clrNamespace = XamlNamespaces.GetClrNamespace(name.XmlNamespace);
        if (clrNamespace != null)
        {
            var metadataName = clrNamespace.Length == 0 ? name.Name : clrNamespace + "." + name.Name;
            var assemblyName = GetAssemblyName(name.XmlNamespace);
            if (assemblyName is null)
            {
                // WPF looks in the project's own assembly only, Avalonia in every one.
                return this.dialect == XamlDialect.Avalonia ? this.compilation.GetTypeByMetadataName(metadataName) : this.compilation.Assembly.GetTypeByMetadataName(metadataName);
            }

            return this.GetAssemblies().FirstOrDefault(x => string.Equals(x.Name, assemblyName, StringComparison.OrdinalIgnoreCase))?.GetTypeByMetadataName(metadataName);
        }

        this.namespaces ??= this.ReadNamespaces();
        if (!this.namespaces.TryGetValue(name.XmlNamespace, out var candidates))
        {
            return null;
        }

        INamedTypeSymbol? found = null;
        foreach (var (assembly, @namespace) in candidates)
        {
            var type = assembly.GetTypeByMetadataName(@namespace + "." + name.Name);
            if (type is null || type.DeclaredAccessibility != Accessibility.Public || SymbolEqualityComparer.Default.Equals(type, found))
            {
                continue;
            }

            if (found != null)
            {
                return null;
            }

            found = type;
        }

        return found;
    }

    private static string? GetAssemblyName(string xmlNamespace)
    {
        const string Key = "assembly=";
        var index = xmlNamespace.IndexOf(Key, StringComparison.OrdinalIgnoreCase);
        var name = index < 0 ? string.Empty : xmlNamespace.Substring(index + Key.Length).Trim();
        return name.Length == 0 ? null : name;
    }

    private IEnumerable<IAssemblySymbol> GetAssemblies()
    {
        return this.compilation.SourceModule.ReferencedAssemblySymbols.Prepend(this.compilation.Assembly);
    }

    private Dictionary<string, List<(IAssemblySymbol Assembly, string Namespace)>> ReadNamespaces()
    {
        var definitions = new Dictionary<string, List<(IAssemblySymbol Assembly, string Namespace)>>(StringComparer.Ordinal);
        foreach (var assembly in this.GetAssemblies())
        {
            foreach (var attribute in assembly.GetAttributes())
            {
                if (attribute.ConstructorArguments.Length != 2
                    || attribute.AttributeClass?.ToDisplayString() != this.xmlnsDefinitionName
                    || attribute.ConstructorArguments[0].Value is not string xmlNamespace
                    || attribute.ConstructorArguments[1].Value is not string clrNamespace)
                {
                    continue;
                }

                if (!definitions.TryGetValue(xmlNamespace, out var list))
                {
                    list = new List<(IAssemblySymbol Assembly, string Namespace)>();
                    definitions[xmlNamespace] = list;
                }

                list.Add((assembly, clrNamespace));
            }
        }

        return definitions;
    }
}
