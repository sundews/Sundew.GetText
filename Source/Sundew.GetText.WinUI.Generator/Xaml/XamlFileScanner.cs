// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlFileScanner.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Xaml;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Sundew.GetText.Generator.Model;
using Sundew.GetText.WinUI.Generator.Model;

/// <summary>
/// Reads a XAML file: every markup extension from a CLR namespace with the element it sits on, the attached arguments and the element form
/// arguments of that element, and the root as the run time identifies it. No compilation is needed, so the result caches per file.
/// </summary>
internal static class XamlFileScanner
{
    private const string ArgumentPrefix = "Argument";

    /// <summary>
    /// Scans a XAML file.
    /// </summary>
    /// <param name="path">The file path.</param>
    /// <param name="text">The file's text, or <see langword="null"/> when it could not be read.</param>
    /// <param name="uri">The ms-appx URI, or <see langword="null"/>.</param>
    /// <param name="isApplication">Whether the file is the ApplicationDefinition.</param>
    /// <returns>The scan.</returns>
    public static XamlFileScan Scan(string path, string? text, string? uri, bool isApplication)
    {
        if (text is null)
        {
            return new XamlFileScan(path, uri, isApplication, null, EquatableArray<XamlElementScan>.Empty, "the file could not be read", 1, 1);
        }

        XDocument document;
        try
        {
            document = XDocument.Parse(text, LoadOptions.SetLineInfo);
        }
        catch (XmlException exception)
        {
            return new XamlFileScan(path, uri, isApplication, null, EquatableArray<XamlElementScan>.Empty, exception.Message, exception.LineNumber, exception.LinePosition);
        }

        var root = document.Root!;
        var rootInfo = GetRoot(root);
        var elements = new List<XamlElementScan>();
        foreach (var element in root.DescendantsAndSelf())
        {
            var xmlNamespace = XamlNamespaces.StripCondition(element.Name.NamespaceName);
            if (XamlNamespaces.IsIgnored(xmlNamespace) || element.Name.LocalName.Contains("."))
            {
                continue;
            }

            var scan = ScanElement(element, new XamlTypeName(xmlNamespace, element.Name.LocalName));
            if (scan != null)
            {
                elements.Add(scan);
            }
        }

        return new XamlFileScan(path, uri, isApplication || rootInfo.IsApplication, rootInfo, ToArray(elements), null, 0, 0);
    }

    private static XamlRootInfo GetRoot(XElement root)
    {
        var xClass = root.Attribute(XName.Get("Class", XamlNamespaces.Xaml))?.Value;
        var rootNamespace = XamlNamespaces.StripCondition(root.Name.NamespaceName);
        var isApplication = rootNamespace == XamlNamespaces.Presentation && root.Name.LocalName == "Application";
        var isDictionary = rootNamespace == XamlNamespaces.Presentation && root.Name.LocalName == "ResourceDictionary";
        var keys = new List<string>();
        var styleTypes = new List<XamlTypeName>();
        var complete = isDictionary;
        if (isDictionary)
        {
            foreach (var child in root.Elements())
            {
                if (child.Name.LocalName.Contains("."))
                {
                    // ResourceDictionary.MergedDictionaries and ThemeDictionaries are not entries of the dictionary.
                    continue;
                }

                var key = child.Attribute(XName.Get("Key", XamlNamespaces.Xaml))?.Value ?? child.Attribute(XName.Get("Name", XamlNamespaces.Xaml))?.Value;
                if (key != null)
                {
                    if (MarkupExtensionSyntax.IsMarkupExtension(key))
                    {
                        complete = false;
                    }
                    else
                    {
                        keys.Add(key);
                    }

                    continue;
                }

                var childNamespace = XamlNamespaces.StripCondition(child.Name.NamespaceName);
                var targetType = child.Attribute("TargetType")?.Value;
                if (childNamespace == XamlNamespaces.Presentation && child.Name.LocalName == "Style" && targetType != null && !MarkupExtensionSyntax.IsMarkupExtension(targetType))
                {
                    styleTypes.Add(XamlNamespaces.ResolvePrefixed(child, targetType.Trim()));
                    continue;
                }

                complete = false;
            }
        }

        return new XamlRootInfo(xClass, isApplication, isDictionary, ToArray(keys), ToArray(styleTypes), complete);
    }

    private static XamlElementScan? ScanElement(XElement element, XamlTypeName type)
    {
        var usages = new List<ExtensionUsage>();
        var arguments = new List<ArgumentUse>();
        var isSetter = type.XmlNamespace == XamlNamespaces.Presentation && type.Name == "Setter";

        // The Source of a <Binding> object element is scanned with the element whose property the binding sets, as {Binding Source={...}} is.
        var sourceScannedByParent = IsSourceScannedByParent(element);
        foreach (var attribute in element.Attributes())
        {
            if (attribute.IsNamespaceDeclaration || (sourceScannedByParent && attribute.Name == "Source"))
            {
                continue;
            }

            var attributeNamespace = attribute.Name.NamespaceName;
            if (XamlNamespaces.IsIgnored(XamlNamespaces.StripCondition(attributeNamespace)))
            {
                continue;
            }

            var name = attribute.Name.LocalName;
            var dot = name.IndexOf('.');
            var (line, column) = GetPosition(attribute);
            XamlTypeName? owner = null;
            var property = name;
            if (dot > 0)
            {
                var ownerNamespace = attributeNamespace.Length == 0 ? element.GetDefaultNamespace().NamespaceName : attributeNamespace;
                owner = new XamlTypeName(XamlNamespaces.StripCondition(ownerNamespace), name.Substring(0, dot));
                property = name.Substring(dot + 1);
                var index = GetArgumentIndex(property);
                if (index != null)
                {
                    var derived = ArgumentNameDeriver.Derive(element, attribute.Value, out var error);
                    arguments.Add(new ArgumentUse(property, index.Value, owner, attribute.Value, derived, error, line, column));
                }
            }

            if (!MarkupExtensionSyntax.IsMarkupExtension(attribute.Value))
            {
                continue;
            }

            var inSetter = isSetter && owner is null && property == "Value";
            AddUsages(element, attribute.Value, line, column, usages, owner is null ? (inSetter ? UsageKind.SetterValue : UsageKind.Attribute) : UsageKind.AttachedAttribute, type, owner, property, inSetter);
        }

        var elementArguments = new List<ElementArgument>();
        foreach (var child in element.Elements())
        {
            var childNamespace = XamlNamespaces.StripCondition(child.Name.NamespaceName);
            var local = child.Name.LocalName;
            var dot = local.IndexOf('.');
            if (dot > 0)
            {
                var owner = new XamlTypeName(childNamespace, local.Substring(0, dot));
                var property = local.Substring(dot + 1);
                if (sourceScannedByParent && owner.XmlNamespace == XamlNamespaces.Presentation && owner.Name == "Binding" && property == "Source")
                {
                    continue;
                }

                if (owner.Name == "Localizations" && GetArgumentIndex(property) is { } index)
                {
                    // <sgt:Localizations.Value>, .ArgumentN or .Count sets the value as an attribute does, so a Converter has a Value to convert
                    // (SGT3020), a hole has its argument and sgx sees a formatted text; no name is derived from the elements in it.
                    var (valueLine, valueColumn) = GetPosition(child);
                    arguments.Add(new ArgumentUse(property, index, owner, "<" + local + ">", null, "a name is only derived from an attribute", valueLine, valueColumn));
                }

                foreach (var value in child.Elements())
                {
                    if (IsPresentationBinding(value))
                    {
                        AddBindingSource(value, type, owner, property, isSetter && property == "Value", usages);
                        continue;
                    }

                    var (line, column) = GetPosition(value);
                    var valueType = new XamlTypeName(XamlNamespaces.StripCondition(value.Name.NamespaceName), value.Name.LocalName);
                    if (property == "Arguments")
                    {
                        var placeholder = ReadPlaceholder(value, out var hasUnknownName);
                        elementArguments.Add(new ElementArgument(owner, valueType, placeholder, hasUnknownName, line, column));
                        continue;
                    }

                    if (IsObjectElementInClrNamespace(value))
                    {
                        var inSetter = isSetter && property == "Value";
                        usages.Add(new ExtensionUsage(line, column, inSetter ? UsageKind.SetterValue : UsageKind.PropertyElement, valueType, type, owner, property, null, null, inSetter, GetElementValues(value), null));
                    }
                }

                continue;
            }

            if (IsObjectElementInClrNamespace(child))
            {
                var (line, column) = GetPosition(child);
                usages.Add(new ExtensionUsage(line, column, UsageKind.ContentProperty, new XamlTypeName(childNamespace, local), type, null, string.Empty, null, null, false, GetElementValues(child), null));
            }
        }

        if (usages.Count == 0)
        {
            return null;
        }

        var elementName = element.Attribute(XName.Get("Name", XamlNamespaces.Xaml))?.Value ?? element.Attribute("Name")?.Value;
        return new XamlElementScan(type, string.IsNullOrEmpty(elementName) ? null : elementName, ToArray(usages), ToArray(arguments), ToArray(elementArguments));
    }

    private static void AddUsages(XElement element, string value, int line, int column, List<ExtensionUsage> usages, UsageKind kind, XamlTypeName type, XamlTypeName? owner, string property, bool inSetter)
    {
        if (!MarkupExtensionSyntax.TryParse(value, out var syntax, out var error))
        {
            var extension = XamlNamespaces.ResolvePrefixed(element, MarkupExtensionSyntax.GetTypeToken(value));
            if (XamlNamespaces.IsClrNamespace(extension.XmlNamespace))
            {
                usages.Add(new ExtensionUsage(line, column, kind, extension, type, owner, property, null, null, inSetter, null, error));
            }

            return;
        }

        var resolved = XamlNamespaces.ResolvePrefixed(element, syntax!.Type);
        if (XamlNamespaces.IsClrNamespace(resolved.XmlNamespace))
        {
            usages.Add(new ExtensionUsage(line, column, kind, resolved, type, owner, property, null, null, inSetter, GetValues(element, syntax), null));
        }

        AddNested(element, syntax, resolved, line, column, usages, type, owner, property, inSetter);
    }

    private static void AddNested(XElement element, MarkupExtensionSyntax outer, XamlTypeName outerType, int line, int column, List<ExtensionUsage> usages, XamlTypeName type, XamlTypeName? owner, string property, bool inSetter)
    {
        foreach (var pair in outer.Named.Concat(outer.Positional.Select(x => new KeyValuePair<string, string>(string.Empty, x))))
        {
            if (!MarkupExtensionSyntax.IsMarkupExtension(pair.Value))
            {
                continue;
            }

            if (!MarkupExtensionSyntax.TryParse(pair.Value, out var inner, out var error))
            {
                var extension = XamlNamespaces.ResolvePrefixed(element, MarkupExtensionSyntax.GetTypeToken(pair.Value));
                if (XamlNamespaces.IsClrNamespace(extension.XmlNamespace))
                {
                    usages.Add(new ExtensionUsage(line, column, UsageKind.Nested, extension, type, owner, property, outerType, pair.Key, inSetter, null, error));
                }

                continue;
            }

            var innerType = XamlNamespaces.ResolvePrefixed(element, inner!.Type);
            if (XamlNamespaces.IsClrNamespace(innerType.XmlNamespace))
            {
                usages.Add(new ExtensionUsage(line, column, UsageKind.Nested, innerType, type, owner, property, outerType, pair.Key, inSetter, GetValues(element, inner), null));
            }

            AddNested(element, inner, innerType, line, column, usages, type, owner, property, inSetter);
        }
    }

    private static void AddBindingSource(XElement binding, XamlTypeName type, XamlTypeName? owner, string property, bool inSetter, List<ExtensionUsage> usages)
    {
        // <Binding Source="{sgt:Localize ...}"/> and <Binding.Source><sgt:LocalizeExtension .../></Binding.Source> in a property element: at run
        // time the extension's target is the Binding and its property Source, as for {Binding Source={sgt:Localize ...}}, so they are
        // nested usages of the element whose property the binding sets.
        var bindingType = new XamlTypeName(XamlNamespaces.Presentation, "Binding");
        var source = binding.Attribute("Source");
        if (source != null && MarkupExtensionSyntax.IsMarkupExtension(source.Value))
        {
            var (line, column) = GetPosition(source);
            if (!MarkupExtensionSyntax.TryParse(source.Value, out var syntax, out var error))
            {
                var extension = XamlNamespaces.ResolvePrefixed(binding, MarkupExtensionSyntax.GetTypeToken(source.Value));
                if (XamlNamespaces.IsClrNamespace(extension.XmlNamespace))
                {
                    usages.Add(new ExtensionUsage(line, column, UsageKind.Nested, extension, type, owner, property, bindingType, "Source", inSetter, null, error));
                }
            }
            else
            {
                var resolved = XamlNamespaces.ResolvePrefixed(binding, syntax!.Type);
                if (XamlNamespaces.IsClrNamespace(resolved.XmlNamespace))
                {
                    usages.Add(new ExtensionUsage(line, column, UsageKind.Nested, resolved, type, owner, property, bindingType, "Source", inSetter, GetValues(binding, syntax), null));
                }

                AddNested(binding, syntax, resolved, line, column, usages, type, owner, property, inSetter);
            }
        }

        foreach (var child in binding.Elements())
        {
            if (XamlNamespaces.StripCondition(child.Name.NamespaceName) != XamlNamespaces.Presentation || child.Name.LocalName != "Binding.Source")
            {
                continue;
            }

            foreach (var value in child.Elements().Where(IsObjectElementInClrNamespace))
            {
                var (line, column) = GetPosition(value);
                var valueType = new XamlTypeName(XamlNamespaces.StripCondition(value.Name.NamespaceName), value.Name.LocalName);
                usages.Add(new ExtensionUsage(line, column, UsageKind.Nested, valueType, type, owner, property, bindingType, "Source", inSetter, GetElementValues(value), null));
            }
        }
    }

    private static bool IsPresentationBinding(XElement element)
    {
        return XamlNamespaces.StripCondition(element.Name.NamespaceName) == XamlNamespaces.Presentation && element.Name.LocalName == "Binding";
    }

    private static bool IsSourceScannedByParent(XElement element)
    {
        // True when the element is a <Binding> in a property element of a scanned element, which then scans its Source (AddBindingSource).
        return IsPresentationBinding(element)
            && element.Parent is { } propertyElement
            && propertyElement.Name.LocalName.IndexOf('.') > 0
            && propertyElement.Parent is { } owner
            && !owner.Name.LocalName.Contains(".")
            && !XamlNamespaces.IsIgnored(XamlNamespaces.StripCondition(owner.Name.NamespaceName));
    }

    private static ExtensionValues GetValues(XElement scope, MarkupExtensionSyntax syntax)
    {
        var bound = new List<string>();
        foreach (var pair in syntax.Named)
        {
            if (MarkupExtensionSyntax.IsMarkupExtension(pair.Value))
            {
                var inner = XamlNamespaces.ResolvePrefixed(scope, MarkupExtensionSyntax.GetTypeToken(pair.Value));
                if (IsBinding(inner))
                {
                    bound.Add(pair.Key + "=" + MarkupExtensionSyntax.GetTypeToken(pair.Value));
                }
            }
        }

        // WinUI takes no positional values, but the binding may be meant as the text, or as the second text of a plural.
        var isPlural = XamlNamespaces.ResolvePrefixed(scope, syntax.Type).Name.StartsWith("Plural", StringComparison.Ordinal);
        var boundText = syntax.Positional.Take(isPlural ? 2 : 1).FirstOrDefault(x => MarkupExtensionSyntax.IsMarkupExtension(x) && IsBinding(XamlNamespaces.ResolvePrefixed(scope, MarkupExtensionSyntax.GetTypeToken(x))));
        if (boundText != null)
        {
            bound.Add("=" + MarkupExtensionSyntax.GetTypeToken(boundText));
        }

        string? Get(string key)
        {
            // WinUI's parser drops a leading {} escape inside a quoted value too ('{}{Done} files' arrives as {Done} files; tester N15).
            var value = syntax.Get(key);
            return value != null && syntax.QuotedKeys.Contains(key) ? (value.StartsWith("{}", StringComparison.Ordinal) ? value.Substring(2) : value) : Literal(value);
        }

        var rawText = syntax.Get("Text") ?? (syntax.Positional.Count > 0 ? syntax.Positional[0] : null);
        var text = syntax.Get("Text") != null ? Get("Text") : Literal(rawText);
        return new ExtensionValues(text, Get("PluralText"), EmptyToNull(Get("Context")), EmptyToNull(Get("Domain")), EmptyToNull(Get("Count")), ToArray(bound), EmptyToNull(Get("NullText")), rawText != null && text is null, syntax.Get("Converter") != null, syntax.Get("ConverterParameter") != null, syntax.Get("Value") != null);
    }

    private static ExtensionValues GetElementValues(XElement element)
    {
        var bound = new List<string>();
        foreach (var attribute in element.Attributes())
        {
            if (!attribute.IsNamespaceDeclaration && attribute.Name.NamespaceName.Length == 0 && MarkupExtensionSyntax.IsMarkupExtension(attribute.Value))
            {
                var inner = XamlNamespaces.ResolvePrefixed(element, MarkupExtensionSyntax.GetTypeToken(attribute.Value));
                if (IsBinding(inner))
                {
                    bound.Add(attribute.Name.LocalName + "=" + MarkupExtensionSyntax.GetTypeToken(attribute.Value));
                }
            }
        }

        string? Get(string name)
        {
            var value = element.Attribute(name)?.Value;
            return value is null || MarkupExtensionSyntax.IsMarkupExtension(value) ? null : (value.StartsWith("{}", StringComparison.Ordinal) ? value.Substring(2) : value);
        }

        var text = Get("Text");
        return new ExtensionValues(text, Get("PluralText"), EmptyToNull(Get("Context")), EmptyToNull(Get("Domain")), EmptyToNull(Get("Count")), ToArray(bound), EmptyToNull(Get("NullText")), element.Attribute("Text") != null && text is null, HasMember(element, "Converter"), HasMember(element, "ConverterParameter"), HasMember(element, "Value"));
    }

    private static bool HasMember(XElement element, string name)
    {
        // An attribute, or a property element such as <sgt:LocalizeExtension.Converter> of any extension type.
        return element.Attribute(name) != null || element.Elements().Any(x => x.Name.LocalName.EndsWith("." + name, StringComparison.Ordinal));
    }

    private static string? EmptyToNull(string? value)
    {
        // The run time reads an empty Context or Count as none (LocalizationRequest), so the table must key it the same way.
        return string.IsNullOrEmpty(value) ? null : value;
    }

    private static string? ReadPlaceholder(XElement argument, out bool hasUnknownName)
    {
        // An attribute, or <sgt:Arg.Placeholder> with a text or an element.
        var attribute = argument.Attribute("Placeholder");
        var property = attribute is null ? argument.Elements().FirstOrDefault(x => x.Name.LocalName == argument.Name.LocalName + ".Placeholder") : null;
        hasUnknownName = attribute != null ? MarkupExtensionSyntax.IsMarkupExtension(attribute.Value) : property is { HasElements: true };
        var name = hasUnknownName ? null : (attribute?.Value ?? property?.Value)?.Trim();
        return string.IsNullOrEmpty(name) ? null : name;
    }

    private static string? Literal(string? value)
    {
        if (value is null)
        {
            return null;
        }

        if (value.StartsWith("{}", StringComparison.Ordinal))
        {
            return value.Substring(2);
        }

        return MarkupExtensionSyntax.IsMarkupExtension(value) ? null : value;
    }

    private static bool IsBinding(XamlTypeName type)
    {
        return (type.XmlNamespace == XamlNamespaces.Xaml && type.Name == "Bind") || (type.XmlNamespace == XamlNamespaces.Presentation && type.Name == "Binding");
    }

    private static bool IsObjectElementInClrNamespace(XElement element)
    {
        return XamlNamespaces.IsClrNamespace(XamlNamespaces.StripCondition(element.Name.NamespaceName)) && !element.Name.LocalName.Contains(".");
    }

    private static int? GetArgumentIndex(string member)
    {
        if (member == "Value")
        {
            return ArgumentUse.ValueIndex;
        }

        if (member == "Count")
        {
            return ArgumentUse.CountIndex;
        }

        if (member.Length > ArgumentPrefix.Length
            && member.StartsWith(ArgumentPrefix, StringComparison.Ordinal)
            && int.TryParse(member.Substring(ArgumentPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var index))
        {
            return index;
        }

        return null;
    }

    private static (int Line, int Column) GetPosition(IXmlLineInfo info)
    {
        return info.HasLineInfo() ? (info.LineNumber, info.LinePosition) : (1, 1);
    }

    private static EquatableArray<T> ToArray<T>(IEnumerable<T> items)
        where T : IEquatable<T>
    {
        return new EquatableArray<T>(items.ToImmutableArray());
    }
}
