// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OnceTargetResolver.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Resolution;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Sundew.GetText.Generator.Model;
using Sundew.GetText.Xaml.Generator.Model;
using Sundew.GetText.Xaml.Generator.Xaml;

/// <summary>
/// Finds the targets whose text the run time translates once, because WPF or Avalonia cannot bind them: a plain CLR property and, on WPF, the
/// Value of a trigger or a Condition.
/// </summary>
/// <remarks>
/// A target is only in the result when the compilation proves it. A type or property that is not found, an attached property, a collection, or
/// a property that another tool may turn into a bindable one is left out, so nothing is reported for it.
/// </remarks>
internal sealed class OnceTargetResolver
{
    private const string PropertySuffix = "Property";
    private static readonly string[] BindablePropertyAttributes = { "DependencyProperty", "StyledProperty", "DirectProperty", "AvaloniaProperty" };
    private static readonly string[] PackageExtensions = { "Sundew.GetText.LocalizeExtension", "Sundew.GetText.PluralExtension", "Sundew.GetText.ArgExtension" };

    private readonly Compilation compilation;
    private readonly XamlTypeResolver types;
    private readonly XamlDialect dialect;
    private readonly INamedTypeSymbol? bindableObject;
    private readonly INamedTypeSymbol? bindableProperty;
    private readonly INamedTypeSymbol? setterBase;
    private readonly INamedTypeSymbol? bindingBase;
    private readonly INamedTypeSymbol? triggerBase;
    private readonly INamedTypeSymbol? condition;

    private OnceTargetResolver(Compilation compilation, XamlDialect dialect)
    {
        this.compilation = compilation;
        this.types = new XamlTypeResolver(compilation, dialect);
        this.dialect = dialect;
        if (dialect == XamlDialect.Avalonia)
        {
            this.bindableObject = compilation.GetTypeByMetadataName("Avalonia.AvaloniaObject");
            this.bindableProperty = compilation.GetTypeByMetadataName("Avalonia.AvaloniaProperty");
            this.setterBase = compilation.GetTypeByMetadataName("Avalonia.Styling.SetterBase");
            this.bindingBase = compilation.GetTypeByMetadataName("Avalonia.Data.BindingBase");
            return;
        }

        this.bindableObject = compilation.GetTypeByMetadataName("System.Windows.DependencyObject");
        this.bindableProperty = compilation.GetTypeByMetadataName("System.Windows.DependencyProperty");
        this.setterBase = compilation.GetTypeByMetadataName("System.Windows.SetterBase");
        this.bindingBase = compilation.GetTypeByMetadataName("System.Windows.Data.BindingBase");
        this.triggerBase = compilation.GetTypeByMetadataName("System.Windows.TriggerBase");
        this.condition = compilation.GetTypeByMetadataName("System.Windows.Condition");
    }

    /// <summary>
    /// Finds the targets of the scanned files that are translated once.
    /// </summary>
    /// <param name="files">The files.</param>
    /// <param name="compilation">The compilation.</param>
    /// <param name="dialect">The dialect.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The targets, in the order of the files.</returns>
    public static EquatableArray<OnceTarget> Resolve(ImmutableArray<XamlFileModel> files, Compilation compilation, XamlDialect dialect, CancellationToken cancellationToken)
    {
        var resolver = new OnceTargetResolver(compilation, dialect);
        if (resolver.bindableObject is null || resolver.bindableProperty is null || resolver.setterBase is null || resolver.bindingBase is null)
        {
            return EquatableArray<OnceTarget>.Empty;
        }

        var targets = ImmutableArray.CreateBuilder<OnceTarget>();
        foreach (var target in files.SelectMany(x => x.Usages).Select(x => x.Target).Distinct())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (target != null && resolver.Resolve(target) is { } once)
            {
                targets.Add(once);
            }
        }

        return new EquatableArray<OnceTarget>(targets.ToImmutable());
    }

    private static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol? baseType)
    {
        return baseType != null && GetTypes(type).Any(x => SymbolEqualityComparer.Default.Equals(x, baseType));
    }

    private static IEnumerable<INamedTypeSymbol> GetTypes(INamedTypeSymbol type)
    {
        for (var current = type; current != null; current = current.BaseType)
        {
            yield return current;
        }
    }

    private static IPropertySymbol? FindProperty(INamedTypeSymbol type, string name)
    {
        return GetTypes(type).SelectMany(x => x.GetMembers(name)).OfType<IPropertySymbol>().FirstOrDefault(x => !x.IsStatic);
    }

    private static bool IsConditional(INamedTypeSymbol type)
    {
        // Avalonia's OnPlatform, OnFormFactor and On, written with a prefix of their own: the scan passes those of the default namespace through
        // to the property they set.
        return type.Name is "On" or "OnPlatformExtension" or "OnFormFactorExtension" && type.ContainingNamespace.ToDisplayString() == "Avalonia.Markup.Xaml.MarkupExtensions";
    }

    private static bool MayBeCompleted(INamedTypeSymbol type)
    {
        // A partial class without a base class may get one from the source of another generator, which this one does not see.
        return type.BaseType?.SpecialType == SpecialType.System_Object
            && type.DeclaringSyntaxReferences.Any(x => x.GetSyntax() is TypeDeclarationSyntax declaration && declaration.Modifiers.Any(SyntaxKind.PartialKeyword));
    }

    private static bool MayBeMadeBindable(IPropertySymbol property)
    {
        // Another generator or a weaver may turn the property into a bindable one: it implements a partial property, or an attribute asks for it.
        return property.DeclaringSyntaxReferences.Any(x => x.GetSyntax() is PropertyDeclarationSyntax declaration && declaration.Modifiers.Any(SyntaxKind.PartialKeyword))
            || property.GetAttributes().Concat(property.ContainingType.GetAttributes()).Any(x => BindablePropertyAttributes.Any(name => x.AttributeClass?.Name.IndexOf(name, StringComparison.Ordinal) >= 0));
    }

    private static bool UsesPropertyStore(IPropertySymbol property)
    {
        return property.DeclaringSyntaxReferences.Any(x => x.GetSyntax().DescendantTokens().Any(y => y.ValueText is "GetValue" or "SetValue" or "SetCurrentValue"));
    }

    private OnceTarget? Resolve(XamlTarget target)
    {
        var type = this.types.Resolve(target.Type, target.IsExtension);
        if (type is null || GetTypes(type).Any(x => x.TypeKind == TypeKind.Error) || !this.IsOwner(target.Owner, type))
        {
            return null;
        }

        var name = target.Member ?? this.GetContentPropertyName(type);
        var property = name is null ? null : FindProperty(type, name);

        // The run time gives a text only to a string or an object; a collection takes it as an item, and a property of a binding type a binding.
        if (property is null || property.Type.SpecialType is not (SpecialType.System_String or SpecialType.System_Object))
        {
            return null;
        }

        if (DerivesFrom(type, this.triggerBase) || SymbolEqualityComparer.Default.Equals(type, this.condition))
        {
            return property.Name == "Value" ? new OnceTarget(target, type.Name + "." + property.Name, true) : null;
        }

        if (this.IsLive(type, property))
        {
            return null;
        }

        return new OnceTarget(target, type.Name + "." + property.Name, false);
    }

    private bool IsOwner(XamlTypeName? owner, INamedTypeSymbol type)
    {
        // Card.Title on a Card is its property; Grid.Row on a Card is an attached one.
        return owner is null || (this.types.Resolve(owner, false) is { } ownerType && DerivesFrom(type, ownerType));
    }

    private string? GetContentPropertyName(INamedTypeSymbol type)
    {
        foreach (var current in GetTypes(type))
        {
            if (this.dialect == XamlDialect.Avalonia)
            {
                var content = current.GetMembers().OfType<IPropertySymbol>().FirstOrDefault(x => x.GetAttributes().Any(y => y.AttributeClass?.ToDisplayString() == "Avalonia.Metadata.ContentAttribute"));
                if (content != null)
                {
                    return content.Name;
                }

                continue;
            }

            var attribute = current.GetAttributes().FirstOrDefault(x => x.AttributeClass?.ToDisplayString() == "System.Windows.Markup.ContentPropertyAttribute");
            if (attribute != null)
            {
                return attribute.ConstructorArguments.Length == 1 ? attribute.ConstructorArguments[0].Value as string : null;
            }
        }

        return null;
    }

    /// <summary>
    /// Determines whether the property is live, or may be: only when it is not, the text is known to be translated once.
    /// </summary>
    private bool IsLive(INamedTypeSymbol type, IPropertySymbol property)
    {
        // A setter binds each element it styles, the package's own extensions take a binding, and a binding's Source a live text.
        if (DerivesFrom(type, this.setterBase)
            || GetTypes(type).Any(x => PackageExtensions.Contains(x.ToDisplayString()))
            || (property.Name == "Source" && DerivesFrom(type, this.bindingBase))
            || GetTypes(type).Any(IsConditional)
            || MayBeMadeBindable(property))
        {
            return true;
        }

        if (!DerivesFrom(type, this.bindableObject))
        {
            return GetTypes(type).Any(MayBeCompleted);
        }

        if (GetTypes(type).Any(x => x.GetMembers(property.Name + PropertySuffix).Any(y => y.IsStatic)))
        {
            return true;
        }

        // Avalonia finds an AvaloniaProperty by that name only, so there is none.
        return this.dialect == XamlDialect.Wpf && this.MayHaveDependencyProperty(type, property);
    }

    private bool MayHaveDependencyProperty(INamedTypeSymbol type, IPropertySymbol property)
    {
        // WPF finds a DependencyProperty by the name it is registered with, whatever its field is called and whoever can see it. A reference
        // does not show private fields, so only a property of the project itself, whose types have no field left to explain and whose accessors
        // use no dependency property from elsewhere, is known to have none.
        if (!SymbolEqualityComparer.Default.Equals(property.ContainingAssembly, this.compilation.Assembly) || UsesPropertyStore(property))
        {
            return true;
        }

        foreach (var current in GetTypes(type))
        {
            if (!SymbolEqualityComparer.Default.Equals(current.ContainingAssembly, this.compilation.Assembly))
            {
                if (current.GetMembers(property.Name).Length != 0)
                {
                    return true;
                }

                continue;
            }

            foreach (var member in current.GetMembers().Where(x => x.IsStatic && !x.IsImplicitlyDeclared && this.IsBindableProperty(x)))
            {
                var name = member.Name.EndsWith(PropertySuffix, StringComparison.Ordinal) ? member.Name.Substring(0, member.Name.Length - PropertySuffix.Length) : string.Empty;
                if (name.Length == 0 || (FindProperty(current, name) is null && current.GetMembers("Get" + name).Length == 0))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool IsBindableProperty(ISymbol member)
    {
        var type = member switch
        {
            IFieldSymbol field => field.Type,
            IPropertySymbol property => property.Type,
            _ => null,
        };
        return type is INamedTypeSymbol named && DerivesFrom(named, this.bindableProperty);
    }
}
