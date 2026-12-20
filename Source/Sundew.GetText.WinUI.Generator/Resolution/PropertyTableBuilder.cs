// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PropertyTableBuilder.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Resolution;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Sundew.GetText.WinUI.Generator.Model;

/// <summary>
/// Builds the property table (decision 18): the dependency property, or the CLR setter (decision 19), of each usage's target property.
/// </summary>
internal sealed class PropertyTableBuilder
{
    private const string LocalizablePropertyAttributeName = "Sundew.GetText.LocalizablePropertyAttribute";

    private readonly TypeResolver resolver;
    private readonly List<DiagnosticInfo> diagnostics;
    private readonly Dictionary<(string KeyType, string Property), PropertyEntry> entries = new Dictionary<(string KeyType, string Property), PropertyEntry>();

    /// <summary>
    /// Initializes a new instance of the <see cref="PropertyTableBuilder"/> class.
    /// </summary>
    /// <param name="resolver">The type resolver.</param>
    /// <param name="diagnostics">The diagnostics to add to.</param>
    public PropertyTableBuilder(TypeResolver resolver, List<DiagnosticInfo> diagnostics)
    {
        this.resolver = resolver;
        this.diagnostics = diagnostics;
    }

    /// <summary>
    /// Gets the entries, ordered.
    /// </summary>
    /// <returns>The entries.</returns>
    public IEnumerable<PropertyEntry> GetEntries()
    {
        return this.entries.Values.OrderBy(x => x);
    }

    /// <summary>
    /// Adds the target property of a usage.
    /// </summary>
    /// <param name="filePath">The XAML file.</param>
    /// <param name="usage">The usage.</param>
    public void Add(string filePath, ExtensionUsage usage)
    {
        switch (usage.Kind)
        {
            case UsageKind.Attribute:
                this.AddProperty(filePath, usage, usage.Element!, usage.PropertyName, "attribute", true);
                break;
            case UsageKind.AttachedAttribute:
                this.AddProperty(filePath, usage, usage.Owner!, usage.PropertyName, "attached", false);
                break;
            case UsageKind.PropertyElement:
                this.AddProperty(filePath, usage, usage.Owner!, usage.PropertyName, "property element", true);
                break;
            case UsageKind.ContentProperty:
                var type = this.resolver.Resolve(usage.Element!);
                if (type is null)
                {
                    this.diagnostics.Add(Unresolved(filePath, usage, usage.Element!));
                    return;
                }

                var content = TypeResolver.GetContentPropertyName(type);
                if (content is null)
                {
                    this.diagnostics.Add(DiagnosticInfo.At(Diagnostics.UnknownContentProperty, filePath, usage.Line, usage.Column, type.ToDisplayString(), usage.Extension.Name));
                    return;
                }

                this.AddProperty(filePath, usage, usage.Element!, content, "content property", true);
                break;
        }
    }

    /// <summary>
    /// Adds the properties of [assembly: LocalizableProperty] attributes, for XAML the generator never sees.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public void AddAttributes(Compilation compilation, CancellationToken cancellationToken)
    {
        foreach (var attribute in compilation.Assembly.GetAttributes())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (attribute.AttributeClass?.ToDisplayString() != LocalizablePropertyAttributeName || attribute.ConstructorArguments.Length != 2)
            {
                continue;
            }

            if (attribute.ConstructorArguments[0].Value is not INamedTypeSymbol owner || attribute.ConstructorArguments[1].Value is not string name)
            {
                continue;
            }

            var origin = "[assembly: LocalizableProperty]";
            var member = this.resolver.FindDependencyProperty(owner, name);
            if (member != null)
            {
                this.Add(member, name, origin);
                continue;
            }

            var settable = this.resolver.FindSettableProperty(owner, name);
            if (settable != null)
            {
                this.AddSetter(settable, origin + " (not a dependency property: CLR setter)");
                continue;
            }

            this.diagnostics.Add(DiagnosticInfo.Create(Diagnostics.LocalizablePropertyNotFound, attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation(), owner.ToDisplayString(), name));
        }
    }

    private static DiagnosticInfo Unresolved(string filePath, ExtensionUsage usage, XamlTypeName name)
    {
        return DiagnosticInfo.At(Diagnostics.UnresolvedType, filePath, usage.Line, usage.Column, name.Name, name.XmlNamespace, usage.Extension.Name, usage.PropertyName);
    }

    private void AddProperty(string filePath, ExtensionUsage usage, XamlTypeName ownerName, string property, string origin, bool allowSetter)
    {
        var owner = this.resolver.Resolve(ownerName);
        if (owner is null)
        {
            this.diagnostics.Add(Unresolved(filePath, usage, ownerName));
            return;
        }

        var where = origin + " " + System.IO.Path.GetFileName(filePath) + ":" + usage.Line;
        var member = this.resolver.FindDependencyProperty(owner, property);
        if (member != null)
        {
            this.Add(member, property, where);
            return;
        }

        var settable = allowSetter ? this.resolver.FindSettableProperty(owner, property) : null;
        if (settable is null)
        {
            this.diagnostics.Add(DiagnosticInfo.At(Diagnostics.NotDependencyProperty, filePath, usage.Line, usage.Column, owner.ToDisplayString(), property, usage.Extension.Name));
            return;
        }

        this.AddSetter(settable, where + " (not a dependency property: CLR setter)");
    }

    private void Add(ISymbol member, string property, string origin)
    {
        var keyType = member.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var key = (keyType, property);
        if (!this.entries.ContainsKey(key))
        {
            this.entries[key] = new PropertyEntry(keyType, property, keyType + "." + member.Name, origin, false);
        }
    }

    private void AddSetter(IPropertySymbol property, string origin)
    {
        var type = property.ContainingType;
        var keyType = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var valueType = property.Type.SpecialType == SpecialType.System_String ? "string" : "object";

        // A projected WinRT class can arrive as an RCW of a base class (a Run arrives as an Inline), so it is re-wrapped through FromAbi.
        var isProjected = type.GetMembers("FromAbi").OfType<IMethodSymbol>().Any(x => x.IsStatic && x.Parameters.Length == 1);
        var cast = isProjected
            ? "(target as " + keyType + " ?? " + keyType + ".FromAbi(((global::WinRT.IWinRTObject)target).NativeObject.ThisPtr))"
            : "((" + keyType + ")target)";
        var key = (keyType, property.Name);
        if (!this.entries.ContainsKey(key))
        {
            var value = valueType == "string" ? "value as string ?? string.Empty" : "value!";
            this.entries[key] = new PropertyEntry(keyType, property.Name, "static (target, value) => " + cast + "." + property.Name + " = " + value, origin, true);
        }
    }
}
