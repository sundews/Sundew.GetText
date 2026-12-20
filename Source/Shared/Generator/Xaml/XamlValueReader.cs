// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlValueReader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Xaml;

using System;
using System.Linq;
using System.Xml.Linq;
using Sundew.GetText.Internal;
using Sundew.GetText.Xaml.Generator.Model;

/// <summary>
/// Reads a value given to a markup extension and the argument name a run time derives from it (named placeholders, rule 3): the last
/// segment of a binding path, the property of a TemplateBinding, or the Name of an sgt:Arg.
/// </summary>
internal static class XamlValueReader
{
    private const string ArgName = "Arg";
    private const string ArgExtensionName = "ArgExtension";

    /// <summary>
    /// Reads a value written in an attribute or in a markup extension.
    /// </summary>
    /// <param name="scope">The element whose namespace prefixes apply.</param>
    /// <param name="value">The value as written.</param>
    /// <param name="dialect">The dialect.</param>
    /// <returns>The value.</returns>
    public static XamlValue Read(XElement scope, MarkupValue value, XamlDialect dialect)
    {
        if (!value.IsExtension)
        {
            return new XamlValue(XamlValueKind.Literal, value.Text, null, false, "a literal value has no name");
        }

        if (!MarkupExtensionSyntax.TryParse(value.Text, out var syntax, out var error))
        {
            return new XamlValue(XamlValueKind.OtherExtension, value.Text, null, false, error);
        }

        var type = XamlNamespaces.ResolvePrefixed(scope, syntax!.Type);
        var kind = Classify(type, dialect);
        switch (kind)
        {
            case XamlValueKind.Binding:
            case XamlValueKind.CompiledBinding:
            case XamlValueKind.ReflectionBinding:
                return FromPath(kind, dialect, value.Text, (syntax.Get("Path") ?? First(syntax))?.Text, syntax.Get("ElementName")?.Text) with { IsBound = true };
            case XamlValueKind.TemplateBinding:
                return FromPath(kind, dialect, value.Text, (syntax.Get("Property") ?? First(syntax))?.Text, null) with { IsBound = true };
            case XamlValueKind.Arg:
                var name = syntax.Get("Name") ?? First(syntax);
                var argValue = syntax.Get("Value") ?? (syntax.Positional.Count > 1 ? syntax.Positional[1] : null);
                var argument = name is null || name.IsExtension || name.Text.Trim().Length == 0
                    ? new XamlValue(kind, value.Text, null, true, "it has no literal Name")
                    : new XamlValue(kind, value.Text, name.Text.Trim(), true, null);
                return argument with { IsBound = argValue != null && IsBoundExtension(scope, argValue, dialect) };
            case XamlValueKind.Static:
                return new XamlValue(kind, value.Text, null, false, "an x:Static value has no name");
            default:
                return new XamlValue(kind, value.Text, null, false, "{" + syntax.Type + "} gives no name");
        }
    }

    /// <summary>
    /// Reads a value written as an object element, such as <c>&lt;Binding Path="Done"/&gt;</c> or <c>&lt;sgt:Arg Name="Who" .../&gt;</c>.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="dialect">The dialect.</param>
    /// <returns>The value.</returns>
    public static XamlValue ReadElement(XElement element, XamlDialect dialect)
    {
        var type = new XamlTypeName(element.Name.NamespaceName, element.Name.LocalName);
        var kind = Classify(type, dialect);
        var raw = Describe(element);
        switch (kind)
        {
            case XamlValueKind.Binding:
            case XamlValueKind.CompiledBinding:
            case XamlValueKind.ReflectionBinding:
                return FromPath(kind, dialect, raw, element.Attribute("Path")?.Value, element.Attribute("ElementName")?.Value) with { IsBound = true };
            case XamlValueKind.TemplateBinding:
                return FromPath(kind, dialect, raw, element.Attribute("Property")?.Value, null) with { IsBound = true };
            case XamlValueKind.Arg:
                var name = element.Attribute("Name")?.Value;
                var argument = name is null || MarkupExtensionSyntax.IsMarkupExtension(name) || name.Trim().Length == 0
                    ? new XamlValue(kind, raw, null, true, "it has no literal Name")
                    : new XamlValue(kind, raw, name.Trim(), true, null);
                return argument with { IsBound = IsBoundArgElement(element, dialect) };
            case XamlValueKind.MultiBinding:
            case XamlValueKind.PriorityBinding:
                return new XamlValue(kind, raw, null, false, "a " + element.Name.LocalName + " has no path") { IsBound = true };
            case XamlValueKind.Static:
                return new XamlValue(kind, raw, null, false, "an x:Static value has no name");
            default:
                return new XamlValue(kind, raw, null, false, "<" + element.Name.LocalName + "> gives no name");
        }
    }

    /// <summary>
    /// Classifies a markup extension or object element type.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="dialect">The dialect.</param>
    /// <returns>The kind.</returns>
    public static XamlValueKind Classify(XamlTypeName type, XamlDialect dialect)
    {
        if (type.XmlNamespace == XamlNamespaces.Xaml)
        {
            return type.Name is "Static" or "StaticExtension" ? XamlValueKind.Static : XamlValueKind.OtherExtension;
        }

        if (XamlNamespaces.IsSundewGetText(type.XmlNamespace))
        {
            return type.Name is ArgName or ArgExtensionName ? XamlValueKind.Arg : XamlValueKind.OtherExtension;
        }

        if (type.XmlNamespace != XamlNamespaces.GetPresentation(dialect))
        {
            return XamlValueKind.OtherExtension;
        }

        return (dialect, type.Name) switch
        {
            (_, "Binding") => XamlValueKind.Binding,
            (_, "TemplateBinding") => XamlValueKind.TemplateBinding,
            (XamlDialect.Wpf, "MultiBinding") => XamlValueKind.MultiBinding,
            (XamlDialect.Wpf, "PriorityBinding") => XamlValueKind.PriorityBinding,
            (XamlDialect.Avalonia, "CompiledBinding") => XamlValueKind.CompiledBinding,
            (XamlDialect.Avalonia, "ReflectionBinding") => XamlValueKind.ReflectionBinding,
            (XamlDialect.Avalonia, "MultiBinding") => XamlValueKind.MultiBinding,
            _ => XamlValueKind.OtherExtension,
        };
    }

    private static XamlValue FromPath(XamlValueKind kind, XamlDialect dialect, string raw, string? path, string? elementName)
    {
        if (string.IsNullOrWhiteSpace(path) && elementName != null)
        {
            return new XamlValue(kind, raw, null, false, "an ElementName binding without a path has no name");
        }

        // Avalonia paths may stream a value (Done^), which is not part of its name; the run time reads them the same way.
        string? error;
        var name = dialect == XamlDialect.Avalonia ? BindingPathName.DeriveAvalonia(path, out error) : BindingPathName.Derive(path, out error);
        return new XamlValue(kind, raw, name, false, error);
    }

    private static bool IsBoundExtension(XElement scope, MarkupValue value, XamlDialect dialect)
    {
        return value.IsExtension
            && MarkupExtensionSyntax.TryParse(value.Text, out var syntax, out _)
            && IsBoundKind(Classify(XamlNamespaces.ResolvePrefixed(scope, syntax!.Type), dialect));
    }

    private static bool IsBoundArgElement(XElement element, XamlDialect dialect)
    {
        var value = element.Attribute("Value");
        if (value != null)
        {
            return IsBoundExtension(element, MarkupValue.FromAttribute(value.Value), dialect);
        }

        // <sgt:Arg Name="Who"><sgt:Arg.Value><Binding Path="UserName"/></sgt:Arg.Value></sgt:Arg>, or the value as content.
        foreach (var child in element.Elements())
        {
            var valueElement = child.Name.LocalName.EndsWith(".Value", StringComparison.Ordinal) ? child.Elements().FirstOrDefault() : child;
            if (valueElement != null)
            {
                return IsBoundKind(Classify(new XamlTypeName(valueElement.Name.NamespaceName, valueElement.Name.LocalName), dialect));
            }
        }

        return false;
    }

    private static bool IsBoundKind(XamlValueKind kind)
    {
        return kind is XamlValueKind.Binding or XamlValueKind.CompiledBinding or XamlValueKind.ReflectionBinding or XamlValueKind.TemplateBinding
            or XamlValueKind.MultiBinding or XamlValueKind.PriorityBinding;
    }

    private static MarkupValue? First(MarkupExtensionSyntax syntax)
    {
        return syntax.Positional.Count > 0 ? syntax.Positional[0] : null;
    }

    private static string Describe(XElement element)
    {
        var text = "<" + element.Name.LocalName;
        foreach (var attribute in element.Attributes())
        {
            if (!attribute.IsNamespaceDeclaration)
            {
                text += " " + attribute.Name.LocalName + "=\"" + attribute.Value + "\"";
            }
        }

        return text + (element.HasElements ? ">" : "/>");
    }
}
