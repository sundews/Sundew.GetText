// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlValueReader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Xaml;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Sundew.GetText.Internal;
using Sundew.GetText.Xaml.Generator.Model;

/// <summary>
/// Reads a value given to a markup extension and the argument name a run time derives from it: the last
/// segment of a binding path, the property of a TemplateBinding, or the Placeholder of an sgt:Arg.
/// </summary>
internal static class XamlValueReader
{
    private const string ArgName = "Arg";
    private const string ArgExtensionName = "ArgExtension";
    private const string ExtensionSuffix = "Extension";

    private static readonly char[] AttachedProperty = { '.', ':' };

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
                var name = syntax.Get("Placeholder") ?? First(syntax);
                var argValue = syntax.Get("Value") ?? (syntax.Positional.Count > 1 ? syntax.Positional[1] : null);
                return ReadPlaceholder(kind, value.Text, name) with { IsBound = argValue != null && IsBoundExtension(scope, argValue, dialect) };
            case XamlValueKind.Static:
                return new XamlValue(kind, value.Text, null, false, "an x:Static value has no name");
            default:
                return new XamlValue(kind, value.Text, null, false, "{" + syntax.Type + "} gives no name") { IsDynamicResource = IsDynamicResource(type, dialect) };
        }
    }

    /// <summary>
    /// Reads a value written as an object element, such as <c>&lt;Binding Path="Done"/&gt;</c> or <c>&lt;sgt:Arg Placeholder="Who" .../&gt;</c>.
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
                return ReadPlaceholder(kind, raw, GetPlaceholder(element)) with { IsBound = IsBoundArgElement(element, dialect) };
            case XamlValueKind.MultiBinding:
            case XamlValueKind.PriorityBinding:
                return new XamlValue(kind, raw, null, false, "a " + element.Name.LocalName + " has no path") { IsBound = true };
            case XamlValueKind.Static:
                return new XamlValue(kind, raw, null, false, "an x:Static value has no name");
            default:
                return new XamlValue(kind, raw, null, false, "<" + element.Name.LocalName + "> gives no name") { IsDynamicResource = IsDynamicResource(type, dialect) };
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

    /// <summary>
    /// Determines whether a value is a markup extension that is known as one, such as <c>{Binding Files}</c>, rather than a text that starts
    /// with a brace, such as <c>{0} files</c> or <c>{Files}</c>.
    /// </summary>
    /// <param name="scope">The element whose namespace prefixes apply.</param>
    /// <param name="value">The value as written.</param>
    /// <param name="dialect">The dialect.</param>
    /// <returns><see langword="true"/> for a known markup extension.</returns>
    public static bool IsKnownExtension(XElement scope, MarkupValue value, XamlDialect dialect)
    {
        return IsKnownExtension(scope, value, dialect, out var type)

            // An extension of a library or the application, such as {local:Title}.
            || (type != null && XamlNamespaces.GetClrNamespace(type.XmlNamespace) != null);
    }

    /// <summary>
    /// Finds the markup extensions that are written inside a text, such as <c>{Binding UserName}</c> in <c>Hello {Binding UserName}</c>, where XAML
    /// reads them as text. One of a CLR namespace is not found: <c>{local:0.0 kg}</c> may be a placeholder with a format.
    /// </summary>
    /// <param name="scope">The element whose namespace prefixes apply.</param>
    /// <param name="text">The text.</param>
    /// <param name="dialect">The dialect.</param>
    /// <returns>The extensions as written, in order.</returns>
    public static List<string> FindExtensionsInText(XElement scope, string text, XamlDialect dialect)
    {
        var found = new List<string>();
        var start = text.IndexOf('{');
        while (start >= 0)
        {
            var next = start + 1;
            if (next < text.Length && text[next] == '{')
            {
                // An escaped brace.
                next++;
            }
            else if (GetEnd(text, start) is var end && end > 0)
            {
                var extension = text.Substring(start, end - start);
                if (extension.Any(char.IsWhiteSpace) && IsKnownExtension(scope, MarkupValue.Extension(extension), dialect, out _))
                {
                    found.Add(extension);
                    next = end;
                }
            }

            start = text.IndexOf('{', next);
        }

        return found;
    }

    private static int GetEnd(string text, int start)
    {
        var depth = 0;
        for (var index = start; index < text.Length; index++)
        {
            depth += text[index] == '{' ? 1 : text[index] == '}' ? -1 : 0;
            if (depth == 0)
            {
                return index + 1;
            }
        }

        return -1;
    }

    private static bool IsKnownExtension(XElement scope, MarkupValue value, XamlDialect dialect, out XamlTypeName? type)
    {
        type = null;
        if (!value.IsExtension || !MarkupExtensionSyntax.TryParse(value.Text, out var syntax, out _))
        {
            return false;
        }

        type = XamlNamespaces.ResolvePrefixed(scope, syntax!.Type);
        var name = type.Name.EndsWith(ExtensionSuffix, StringComparison.Ordinal) ? type.Name.Substring(0, type.Name.Length - ExtensionSuffix.Length) : type.Name;
        if (type.XmlNamespace == XamlNamespaces.Xaml)
        {
            return name is "Bind" or "Static" or "Null" or "Type" or "Reference" or "Array" or "True" or "False";
        }

        if (type.XmlNamespace == XamlNamespaces.GetPresentation(dialect))
        {
            return Classify(type, dialect) != XamlValueKind.OtherExtension
                || name is "StaticResource" or "DynamicResource" or "ThemeResource" or "RelativeSource" or "OnPlatform" or "OnFormFactor";
        }

        return XamlNamespaces.IsSundewGetText(type.XmlNamespace);
    }

    /// <summary>
    /// Gets the path of the binding to the templated parent that does what a TemplateBinding does.
    /// </summary>
    /// <param name="value">The TemplateBinding.</param>
    /// <returns>The path, or <c>...</c> when it is not known.</returns>
    public static string GetTemplatedParentPath(XamlValue value)
    {
        // The path of an attached property is written in another way than its name.
        return value.Name is null || value.Raw.IndexOfAny(AttachedProperty) >= 0 ? "..." : value.Name;
    }

    private static bool IsDynamicResource(XamlTypeName type, XamlDialect dialect)
    {
        return type.XmlNamespace == XamlNamespaces.GetPresentation(dialect) && type.Name is "DynamicResource" or "DynamicResourceExtension";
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

    private static XamlValue ReadPlaceholder(XamlValueKind kind, string raw, MarkupValue? placeholder)
    {
        if (placeholder is { IsExtension: true })
        {
            return new XamlValue(kind, raw, null, true, "its Placeholder is not a text") { HasUnknownName = true };
        }

        var name = placeholder?.Text.Trim();
        return string.IsNullOrEmpty(name) ? new XamlValue(kind, raw, null, true, "it has no Placeholder") : new XamlValue(kind, raw, name, true, null);
    }

    private static MarkupValue? GetPlaceholder(XElement element)
    {
        if (element.Attribute("Placeholder") is { } attribute)
        {
            return MarkupValue.FromAttribute(attribute.Value);
        }

        // <sgt:Arg.Placeholder>Who</sgt:Arg.Placeholder>, or an object element such as <x:Static>.
        if (element.Element(element.Name + ".Placeholder") is not { } property)
        {
            return null;
        }

        return property.Elements().FirstOrDefault() is { } value ? MarkupValue.Extension(value.ToString()) : MarkupValue.Literal(property.Value);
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

        // <sgt:Arg Placeholder="Who"><sgt:Arg.Value><Binding Path="UserName"/></sgt:Arg.Value></sgt:Arg>, or the value as content.
        foreach (var child in element.Elements().Where(x => !x.Name.LocalName.EndsWith(".Placeholder", StringComparison.Ordinal)))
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
