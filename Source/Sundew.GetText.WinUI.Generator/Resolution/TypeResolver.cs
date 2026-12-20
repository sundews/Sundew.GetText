// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TypeResolver.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Resolution;

using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Sundew.GetText.WinUI.Generator.Model;
using Sundew.GetText.WinUI.Generator.Xaml;

/// <summary>
/// Resolves XAML type names and properties against the compilation, caching types per run.
/// </summary>
internal sealed class TypeResolver
{
    /// <summary>The metadata name of DependencyProperty.</summary>
    public const string DependencyPropertyName = "Microsoft.UI.Xaml.DependencyProperty";

    private const string ContentPropertyAttributeName = "Microsoft.UI.Xaml.Markup.ContentPropertyAttribute";

    // The CLR namespaces of WinUI's default XML namespace (the list WinUI's XAML compiler maps it to).
    private static readonly string[] PresentationNamespaces =
    {
        "Microsoft.UI.Xaml", "Microsoft.UI.Xaml.Controls", "Microsoft.UI.Xaml.Controls.Primitives", "Microsoft.UI.Xaml.Documents",
        "Microsoft.UI.Xaml.Media", "Microsoft.UI.Xaml.Media.Animation", "Microsoft.UI.Xaml.Media.Imaging", "Microsoft.UI.Xaml.Media.Media3D",
        "Microsoft.UI.Xaml.Shapes", "Microsoft.UI.Xaml.Automation", "Microsoft.UI.Xaml.Automation.Peers", "Microsoft.UI.Xaml.Input",
        "Microsoft.UI.Xaml.Navigation", "Microsoft.UI.Xaml.Data", "Microsoft.UI.Xaml.Markup", "Microsoft.UI.Xaml.Interop",
    };

    private readonly Compilation compilation;
    private readonly Dictionary<XamlTypeName, INamedTypeSymbol?> cache = new Dictionary<XamlTypeName, INamedTypeSymbol?>();

    /// <summary>
    /// Initializes a new instance of the <see cref="TypeResolver"/> class.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    public TypeResolver(Compilation compilation)
    {
        this.compilation = compilation;
        this.DependencyProperty = compilation.GetTypeByMetadataName(DependencyPropertyName);
    }

    /// <summary>
    /// Gets DependencyProperty, or <see langword="null"/> when WinUI is not referenced.
    /// </summary>
    public INamedTypeSymbol? DependencyProperty { get; }

    /// <summary>
    /// Determines whether a type is or derives from another.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="baseType">The base type.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool DerivesFrom(INamedTypeSymbol? type, INamedTypeSymbol? baseType)
    {
        if (baseType is null)
        {
            return false;
        }

        for (var current = type; current != null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, baseType))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the [ContentProperty] of a type or its base types.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The property name, or <see langword="null"/>.</returns>
    public static string? GetContentPropertyName(INamedTypeSymbol type)
    {
        for (var current = type; current != null; current = current.BaseType)
        {
            foreach (var attribute in current.GetAttributes())
            {
                if (attribute.AttributeClass?.ToDisplayString() != ContentPropertyAttributeName)
                {
                    continue;
                }

                foreach (var argument in attribute.NamedArguments)
                {
                    if (argument.Key == "Name" && argument.Value.Value is string name)
                    {
                        return name;
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Resolves a XAML type name.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The type, or <see langword="null"/>.</returns>
    public INamedTypeSymbol? Resolve(XamlTypeName name)
    {
        if (!this.cache.TryGetValue(name, out var type))
        {
            type = this.ResolveCore(name);
            this.cache[name] = type;
        }

        return type;
    }

    /// <summary>
    /// Resolves a markup extension's XAML type name, which may leave out the Extension suffix.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The type, or <see langword="null"/>.</returns>
    public INamedTypeSymbol? ResolveExtension(XamlTypeName name)
    {
        return this.Resolve(name) ?? this.Resolve(name with { Name = name.Name + "Extension" });
    }

    /// <summary>
    /// Finds the public static <c>NameProperty</c> of type DependencyProperty on a type or its base types.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="property">The property name.</param>
    /// <returns>The field or property, or <see langword="null"/>.</returns>
    public ISymbol? FindDependencyProperty(INamedTypeSymbol type, string property)
    {
        if (this.DependencyProperty is null)
        {
            return null;
        }

        for (var current = type; current != null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers(property + "Property"))
            {
                if (!member.IsStatic || !this.compilation.IsSymbolAccessibleWithin(member, this.compilation.Assembly))
                {
                    continue;
                }

                var memberType = member switch
                {
                    IPropertySymbol propertySymbol when propertySymbol.GetMethod != null => propertySymbol.Type,
                    IFieldSymbol field => field.Type,
                    _ => null,
                };
                if (memberType != null && SymbolEqualityComparer.Default.Equals(memberType, this.DependencyProperty))
                {
                    return member;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Finds a settable instance property that takes a string or an object, on a type or its base types (decision 19, Run.Text).
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="property">The property name.</param>
    /// <returns>The property, or <see langword="null"/>.</returns>
    public IPropertySymbol? FindSettableProperty(INamedTypeSymbol type, string property)
    {
        for (var current = type; current != null; current = current.BaseType)
        {
            foreach (var candidate in current.GetMembers(property).OfType<IPropertySymbol>())
            {
                if (candidate.IsStatic || candidate.SetMethod is null || !this.compilation.IsSymbolAccessibleWithin(candidate.SetMethod, this.compilation.Assembly))
                {
                    continue;
                }

                if (candidate.Type.SpecialType is SpecialType.System_String or SpecialType.System_Object)
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private INamedTypeSymbol? ResolveCore(XamlTypeName name)
    {
        if (name.XmlNamespace == XamlNamespaces.Presentation)
        {
            foreach (var clrNamespace in PresentationNamespaces)
            {
                var type = this.compilation.GetTypeByMetadataName(clrNamespace + "." + name.Name);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        var ns = XamlNamespaces.GetClrNamespace(name.XmlNamespace);
        return ns is null ? null : this.compilation.GetTypeByMetadataName(ns.Length == 0 ? name.Name : ns + "." + name.Name);
    }
}
