// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlScan.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Xaml;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Sundew.GetText.Generator.Model;
using Sundew.GetText.Xaml.Generator.Model;

/// <summary>
/// Reads a WPF or Avalonia XAML file: every markup extension that may be {sgt:Localize}, {sgt:Plural} or a library's {l:Localize} or
/// {l:Plural}, in attribute and element syntax, with its text and arguments. No compilation is needed, so the result caches per file.
/// </summary>
internal static class XamlScan
{
    private const string ArgumentPrefix = "Argument";

    // Argument0 to Argument9, as the extensions declare them.
    private const int ArgumentPropertyCount = 10;

    private const string PluralFromCode = "use {Binding Files.Text} instead of {Plural}";
    private const string FormatFromCode = "a text that is known only at run time gets its arguments in C#, as in SignedIn = manager.Format(Texts.Domain, pattern), and is shown with {Binding SignedIn.Text}";

    private static readonly HashSet<string> ExtensionNames = new HashSet<string>(StringComparer.Ordinal) { "Localize", "LocalizeExtension", "Plural", "PluralExtension" };

    /// <summary>
    /// Scans a XAML file.
    /// </summary>
    /// <param name="path">The file path.</param>
    /// <param name="text">The file's text, or <see langword="null"/> when it could not be read.</param>
    /// <param name="dialect">The dialect.</param>
    /// <returns>The model.</returns>
    public static XamlFileModel Scan(string path, string? text, XamlDialect dialect)
    {
        if (text is null)
        {
            return new XamlFileModel(path, EquatableArray<XamlUsage>.Empty, "the file could not be read", 1, 1);
        }

        XDocument document;
        try
        {
            document = XDocument.Parse(text, LoadOptions.SetLineInfo);
        }
        catch (XmlException exception)
        {
            return new XamlFileModel(path, EquatableArray<XamlUsage>.Empty, exception.Message, exception.LineNumber, exception.LinePosition);
        }

        var usages = new List<XamlUsage>();
        foreach (var element in document.Root!.DescendantsAndSelf())
        {
            if (XamlNamespaces.IsIgnored(element.Name.NamespaceName) || element.Name.LocalName.Contains("."))
            {
                continue;
            }

            if (IsCandidate(element.Name.NamespaceName, element.Name.LocalName))
            {
                usages.Add(ReadElementUsage(element, GetElementContext(element, dialect), dialect) with { Target = GetElementTarget(element, dialect) });

                // Its attributes are its own values, read above; a {sgt:Localize} among them is a usage of its own, nested in this one.
                foreach (var attribute in element.Attributes())
                {
                    if (!attribute.IsNamespaceDeclaration && attribute.Name.NamespaceName.Length == 0 && MarkupExtensionSyntax.IsMarkupExtension(attribute.Value))
                    {
                        AddAttribute(element, attribute, XamlUsageContext.Nested, null, dialect, usages);
                    }
                }

                continue;
            }

            var isSetter = element.Name.NamespaceName == XamlNamespaces.GetPresentation(dialect) && element.Name.LocalName == "Setter";
            foreach (var attribute in element.Attributes())
            {
                if (attribute.IsNamespaceDeclaration || XamlNamespaces.IsIgnored(attribute.Name.NamespaceName) || !MarkupExtensionSyntax.IsMarkupExtension(attribute.Value))
                {
                    continue;
                }

                var context = isSetter && attribute.Name.LocalName == "Value" ? XamlUsageContext.SetterValue : XamlUsageContext.Property;
                AddAttribute(element, attribute, context, GetAttributeTarget(element, attribute, dialect), dialect, usages);
            }
        }

        return new XamlFileModel(path, new EquatableArray<XamlUsage>(usages.ToImmutableArray()), null, 0, 0);
    }

    /// <summary>
    /// Determines whether a type may be one of the markup extensions: its name, from a CLR namespace or the Sundew.GetText URI.
    /// </summary>
    /// <param name="xmlNamespace">The XML namespace.</param>
    /// <param name="name">The local name.</param>
    /// <returns><see langword="true"/> for a candidate.</returns>
    public static bool IsCandidate(string xmlNamespace, string name)
    {
        return ExtensionNames.Contains(name) && (XamlNamespaces.IsSundewGetText(xmlNamespace) || XamlNamespaces.GetClrNamespace(xmlNamespace) != null);
    }

    private static void AddAttribute(XElement element, XAttribute attribute, XamlUsageContext context, XamlTarget? target, XamlDialect dialect, List<XamlUsage> usages)
    {
        var (line, column) = GetPosition(attribute);
        var property = attribute.Name.LocalName;
        if (!MarkupExtensionSyntax.TryParse(attribute.Value, out var syntax, out var error))
        {
            var type = XamlNamespaces.ResolvePrefixed(element, MarkupExtensionSyntax.GetTypeToken(attribute.Value));
            if (IsCandidate(type.XmlNamespace, type.Name))
            {
                usages.Add(Failed(line, column, type, context, property, error ?? "invalid markup"));
            }

            return;
        }

        var resolved = XamlNamespaces.ResolvePrefixed(element, syntax!.Type);
        if (IsCandidate(resolved.XmlNamespace, resolved.Name))
        {
            usages.Add(ReadSyntaxUsage(element, syntax, resolved, context, property, line, column, dialect) with { Target = target });
        }

        AddNested(element, syntax, resolved, target, property, line, column, dialect, usages);
    }

    private static void AddNested(XElement element, MarkupExtensionSyntax outer, XamlTypeName outerType, XamlTarget? outerTarget, string property, int line, int column, XamlDialect dialect, List<XamlUsage> usages)
    {
        var outerKind = XamlValueReader.Classify(outerType, dialect);
        var outerIsBinding = outerKind is XamlValueKind.Binding or XamlValueKind.CompiledBinding or XamlValueKind.ReflectionBinding;
        foreach (var pair in outer.Named.Concat(outer.Positional.Select(x => new KeyValuePair<string, MarkupValue>(string.Empty, x))))
        {
            if (!pair.Value.IsExtension)
            {
                continue;
            }

            var context = outerIsBinding && pair.Key == "Source" ? XamlUsageContext.BindingSource : XamlUsageContext.Nested;
            var target = GetNestedTarget(outerType, outerTarget, pair.Key, dialect);
            if (!MarkupExtensionSyntax.TryParse(pair.Value.Text, out var inner, out var error))
            {
                var type = XamlNamespaces.ResolvePrefixed(element, MarkupExtensionSyntax.GetTypeToken(pair.Value.Text));
                if (IsCandidate(type.XmlNamespace, type.Name))
                {
                    usages.Add(Failed(line, column, type, context, property, error ?? "invalid markup"));
                }

                continue;
            }

            var innerType = XamlNamespaces.ResolvePrefixed(element, inner!.Type);
            if (IsCandidate(innerType.XmlNamespace, innerType.Name))
            {
                var usage = ReadSyntaxUsage(element, inner, innerType, context, property, line, column, dialect);
                if (context != XamlUsageContext.BindingSource)
                {
                    usage = usage with { Target = target };
                }

                if (context == XamlUsageContext.BindingSource
                    && outerKind != XamlValueKind.ReflectionBinding
                    && (outer.Get("Path") != null || outer.Positional.Count != 0)
                    && outer.Get("DataType") is null)
                {
                    usage = usage with { IsSourceWithPathWithoutDataType = true };
                }

                // The extension makes a writing Mode OneWay when the Mode is set first; one written after Source is set after it ran.
                var mode = context == XamlUsageContext.BindingSource ? outer.Get("Mode")?.Text.Trim() : null;
                if (mode is "TwoWay" or "OneWayToSource" && outer.Named.FindIndex(x => x.Key == "Mode") > outer.Named.FindIndex(x => x.Key == "Source"))
                {
                    usage = usage with { WritingSourceMode = mode };
                }

                usages.Add(usage);
            }

            AddNested(element, inner, innerType, target, property, line, column, dialect, usages);
        }
    }

    private static XamlUsage ReadSyntaxUsage(XElement scope, MarkupExtensionSyntax syntax, XamlTypeName type, XamlUsageContext context, string property, int line, int column, XamlDialect dialect)
    {
        var isPlural = IsPlural(type);
        var values = new UsageValues(isPlural, scope, dialect, isElement: false);
        var firstArgument = isPlural ? 2 : 1;
        for (var index = 0; index < syntax.Positional.Count; index++)
        {
            var value = syntax.Positional[index];
            if (index < firstArgument)
            {
                values.SetLiteral(index == 0 ? "Text" : "PluralText", value);
                continue;
            }

            values.Arguments.Add(new XamlArgument(index - firstArgument, XamlArgumentSource.Positional, XamlValueReader.Read(scope, value, dialect), line, column));
        }

        foreach (var pair in syntax.Named)
        {
            values.SetNamed(pair.Key, pair.Value, () => XamlValueReader.Read(scope, pair.Value, dialect), line, column);
        }

        return values.ToUsage(line, column, type, context, property);
    }

    private static XamlUsage ReadElementUsage(XElement element, XamlUsageContext context, XamlDialect dialect)
    {
        var (line, column) = GetPosition(element);
        var type = new XamlTypeName(element.Name.NamespaceName, element.Name.LocalName);
        var values = new UsageValues(IsPlural(type), element, dialect, isElement: true);
        foreach (var attribute in element.Attributes())
        {
            if (attribute.IsNamespaceDeclaration || attribute.Name.NamespaceName.Length != 0)
            {
                continue;
            }

            var (attributeLine, attributeColumn) = GetPosition(attribute);
            var value = MarkupValue.FromAttribute(attribute.Value);
            values.SetNamed(attribute.Name.LocalName, value, () => XamlValueReader.Read(element, value, dialect), attributeLine, attributeColumn);
        }

        var content = 0;
        foreach (var child in element.Elements())
        {
            var (childLine, childColumn) = GetPosition(child);
            var local = child.Name.LocalName;
            var dot = local.IndexOf('.');
            if (dot < 0)
            {
                values.Arguments.Add(new XamlArgument(content++, XamlArgumentSource.Content, XamlValueReader.ReadElement(child, dialect), childLine, childColumn));
                continue;
            }

            var member = local.Substring(dot + 1);
            if (member == "Arguments")
            {
                foreach (var argument in child.Elements())
                {
                    var (argumentLine, argumentColumn) = GetPosition(argument);
                    values.Arguments.Add(new XamlArgument(content++, XamlArgumentSource.Content, XamlValueReader.ReadElement(argument, dialect), argumentLine, argumentColumn));
                }

                continue;
            }

            var valueElement = child.Elements().FirstOrDefault();
            if (valueElement is null)
            {
                var text = MarkupValue.Literal(child.Value);
                values.SetNamed(member, text, () => XamlValueReader.Read(element, text, dialect), childLine, childColumn);
                continue;
            }

            var elementValue = XamlValueReader.ReadElement(valueElement, dialect);
            values.SetNamed(member, null, () => elementValue, childLine, childColumn);
        }

        // The property is known when a property element, such as TextBlock.Text, holds the extension.
        var parent = element.Parent?.Name.LocalName ?? string.Empty;
        var propertyDot = parent.IndexOf('.');
        return values.ToUsage(line, column, type, context, propertyDot < 0 ? string.Empty : parent.Substring(propertyDot + 1));
    }

    private static XamlUsageContext GetElementContext(XElement element, XamlDialect dialect)
    {
        var parent = element.Parent;
        if (parent is null)
        {
            return XamlUsageContext.Property;
        }

        var local = parent.Name.LocalName;
        var dot = local.IndexOf('.');
        var owner = dot < 0 ? local : local.Substring(0, dot);
        if (IsCandidate(parent.Name.NamespaceName, owner))
        {
            return XamlUsageContext.Nested;
        }

        return parent.Name.NamespaceName == XamlNamespaces.GetPresentation(dialect) && local == "Setter.Value" ? XamlUsageContext.SetterValue : XamlUsageContext.Property;
    }

    /// <summary>
    /// Determines whether a type is Avalonia's OnPlatform, OnFormFactor or On. Its compiler replaces them by the value they select, so a value
    /// in one sets the property that the outermost of them is set on.
    /// </summary>
    private static bool IsConditional(XamlTypeName type, XamlDialect dialect)
    {
        return dialect == XamlDialect.Avalonia
            && type.XmlNamespace == XamlNamespaces.GetPresentation(dialect)
            && type.Name is "On" or "OnPlatform" or "OnPlatformExtension" or "OnFormFactor" or "OnFormFactorExtension";
    }

    private static XamlTarget? GetNestedTarget(XamlTypeName outer, XamlTarget? outerTarget, string property, XamlDialect dialect)
    {
        if (IsConditional(outer, dialect))
        {
            return outerTarget;
        }

        return property.Length == 0 || IsCandidate(outer.XmlNamespace, outer.Name) ? null : new XamlTarget(outer, null, property, true);
    }

    private static XamlTarget? GetAttributeTarget(XElement element, XAttribute attribute, XamlDialect dialect)
    {
        var type = new XamlTypeName(element.Name.NamespaceName, element.Name.LocalName);
        if (IsConditional(type, dialect))
        {
            return GetElementTarget(element, dialect);
        }

        var name = attribute.Name.LocalName;
        var dot = name.IndexOf('.');
        if (dot < 0)
        {
            return attribute.Name.NamespaceName.Length == 0 ? new XamlTarget(type, null, name, false) : null;
        }

        var ownerNamespace = attribute.Name.NamespaceName.Length == 0 ? element.GetDefaultNamespace().NamespaceName : attribute.Name.NamespaceName;
        return new XamlTarget(type, new XamlTypeName(ownerNamespace, name.Substring(0, dot)), name.Substring(dot + 1), false);
    }

    private static XamlTarget? GetElementTarget(XElement element, XamlDialect dialect)
    {
        // An element with an x:Key is a resource, whatever its parent is.
        var parent = element.Parent;
        if (parent is null || element.Attribute(XName.Get("Key", XamlNamespaces.Xaml)) != null)
        {
            return null;
        }

        var name = parent.Name.LocalName;
        var dot = name.IndexOf('.');
        if (dot < 0)
        {
            var type = new XamlTypeName(parent.Name.NamespaceName, name);
            if (IsConditional(type, dialect))
            {
                return GetElementTarget(parent, dialect);
            }

            return IsCandidate(parent.Name.NamespaceName, name) ? null : new XamlTarget(type, null, null, false);
        }

        var owner = new XamlTypeName(parent.Name.NamespaceName, name.Substring(0, dot));
        if (parent.Parent is not { } target || IsCandidate(target.Name.NamespaceName, target.Name.LocalName))
        {
            return null;
        }

        var targetType = new XamlTypeName(target.Name.NamespaceName, target.Name.LocalName);
        return IsConditional(targetType, dialect) ? GetElementTarget(target, dialect) : new XamlTarget(targetType, owner, name.Substring(dot + 1), false);
    }

    private static XamlUsage Failed(int line, int column, XamlTypeName type, XamlUsageContext context, string property, string error)
    {
        return new XamlUsage(line, column, type, context, property, null, null, null, null, null, null, EquatableArray<XamlArgument>.Empty, error);
    }

    private static bool IsPlural(XamlTypeName type)
    {
        return type.Name.StartsWith("Plural", StringComparison.Ordinal);
    }

    private static (int Line, int Column) GetPosition(IXmlLineInfo info)
    {
        return info.HasLineInfo() ? (info.LineNumber, info.LinePosition) : (1, 1);
    }

    private static int? GetArgumentIndex(string member)
    {
        if (member.Length > ArgumentPrefix.Length
            && member.StartsWith(ArgumentPrefix, StringComparison.Ordinal)
            && int.TryParse(member.Substring(ArgumentPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var index))
        {
            return index;
        }

        return null;
    }

    /// <summary>
    /// Collects the values of one usage.
    /// </summary>
    private sealed class UsageValues
    {
        private readonly bool isPlural;
        private readonly XElement scope;
        private readonly XamlDialect dialect;
        private readonly bool isElement;
        private readonly List<string> extensionsInText = new List<string>();
        private readonly List<string> correctedTexts = new List<string>();
        private string? valueAdvice;
        private string? text;
        private string? pluralText;
        private string? context;
        private string? domain;
        private string? nullText;
        private XamlValue? count;
        private XamlValue? value;
        private XamlValue? converter;
        private XamlValue? converterParameter;
        private string? error;

        public UsageValues(bool isPlural, XElement scope, XamlDialect dialect, bool isElement)
        {
            this.isPlural = isPlural;
            this.scope = scope;
            this.dialect = dialect;
            this.isElement = isElement;
        }

        public List<XamlArgument> Arguments { get; } = new List<XamlArgument>();

        public void SetLiteral(string name, MarkupValue value)
        {
            if (XamlValueReader.IsKnownExtension(this.scope, value, this.dialect))
            {
                this.AddNotAText(name, XamlValueReader.Read(this.scope, value, this.dialect), false);
                return;
            }

            if (name is "Text" or "PluralText" && XamlValueReader.FindExtensionsInText(this.scope, value.Text, this.dialect) is { Count: > 0 } extensions)
            {
                this.AddExtensionsInText(value.Text, extensions);
                return;
            }

            if (value.IsExtension)
            {
                this.AddError(name + " '" + value.Text + "' starts with '{', which XAML reads as a markup extension; write '{}" + value.Text + "' for a text");
                return;
            }

            switch (name)
            {
                case "Text":
                    this.text = value.Text;
                    break;
                case "PluralText":
                    this.pluralText = value.Text;
                    break;
                case "Context":
                    this.context = value.Text.Length == 0 ? null : value.Text;
                    break;
                case "NullText":
                    this.nullText = value.Text.Length == 0 ? null : value.Text;
                    break;
                default:
                    this.domain = value.Text.Length == 0 ? null : value.Text;
                    break;
            }
        }

        public void SetNamed(string name, MarkupValue? literal, Func<XamlValue> read, int line, int column)
        {
            switch (name)
            {
                case "Text":
                case "Context":
                case "Domain":
                case "PluralText" when this.isPlural:
                case "NullText" when this.isPlural:
                    if (literal is null)
                    {
                        this.AddNotAText(name, read(), true);
                    }
                    else
                    {
                        this.SetLiteral(name, literal);
                    }

                    return;
                case "Count" when this.isPlural:
                    this.count = read();
                    return;
                case "Value" when !this.isPlural:
                    this.value = read();
                    return;
                case "Value":
                    this.AddError("a plural has no Value; write Count={Binding FileCount} for the number, or, for a finished plural from C#, " + PluralFromCode);
                    return;
                case "Converter":
                    // Also on a plural, which has no Converter: the checks report it (SGT3019) and sgx still extracts the plural.
                    this.converter = read();
                    return;
                case "ConverterParameter":
                    this.converterParameter = read();
                    return;
            }

            var index = GetArgumentIndex(name);
            if (index is null || index >= ArgumentPropertyCount)
            {
                this.AddError("it has no property '" + name + "'");
                return;
            }

            this.Arguments.Add(new XamlArgument(index.Value, XamlArgumentSource.Property, read(), line, column));
        }

        public XamlUsage ToUsage(int line, int column, XamlTypeName type, XamlUsageContext usageContext, string property)
        {
            // The advice depends on the other values, which may be written after the text.
            if (this.extensionsInText.Count != 0)
            {
                var isCount = this.extensionsInText.TrueForAll(x => x == this.count?.Raw);
                this.AddError(string.Join(", ", this.extensionsInText) + " cannot stand inside a text; write " + string.Join(" and ", this.correctedTexts)
                    + (isCount ? string.Empty : (this.correctedTexts.Count == 1 ? " and add " : ", and add ") + string.Join(", ", this.extensionsInText.Select(x => this.GetPlaceholder(x).Argument)) + (this.extensionsInText.Count == 1 ? " as an argument" : " as arguments")));
            }

            if (this.valueAdvice != null)
            {
                this.AddError(this.value is null && this.Arguments.Count == 0 ? this.valueAdvice : FormatFromCode);
            }

            return new XamlUsage(
                line,
                column,
                type,
                usageContext,
                property,
                this.text,
                this.pluralText,
                this.context,
                this.domain,
                this.count,
                this.value,
                new EquatableArray<XamlArgument>(this.Arguments.ToImmutableArray()),
                this.error)
            {
                NullText = this.nullText,
                Converter = this.converter,
                ConverterParameter = this.converterParameter,
            };
        }

        private void AddNotAText(string name, XamlValue value, bool isElement)
        {
            var isSourceText = name is "Text" or "PluralText";
            var isBinding = value.IsBound && value.Kind != XamlValueKind.Arg;
            this.AddError(name + (isSourceText ? " is the source text and " : " takes a written text and ")
                + (isBinding ? "cannot be bound" : isElement ? "cannot be an element" : "cannot be " + value.Raw));
            if (!isSourceText)
            {
                return;
            }

            if (!this.isPlural)
            {
                this.valueAdvice = this.GetValueAdvice(value, isBinding, isElement);
            }
            else if (isBinding && !this.error!.Contains(PluralFromCode))
            {
                // Once, also when both texts are bound.
                this.AddError("for a finished plural from C#, " + PluralFromCode);
            }
        }

        private string? GetValueAdvice(XamlValue value, bool isBinding, bool isElement)
        {
            if (isElement)
            {
                return isBinding ? "give the binding as the Value instead" : null;
            }

            // WPF passes the Value only bindings and texts, and no TemplateBinding.
            var isWpf = this.dialect == XamlDialect.Wpf;
            string? written;
            if (isBinding)
            {
                written = isWpf && value.Kind == XamlValueKind.TemplateBinding
                    ? "{Binding " + XamlValueReader.GetTemplatedParentPath(value) + ", RelativeSource={RelativeSource TemplatedParent}}"
                    : value.Raw;
            }
            else if (value.IsDynamicResource)
            {
                // WPF sets no dynamic resource on a property of a markup extension.
                written = isWpf ? null : value.Raw;
            }
            else if (value.Kind == XamlValueKind.Static || MarkupExtensionSyntax.GetTypeToken(value.Raw) is "StaticResource" or "StaticResourceExtension")
            {
                written = isWpf ? "{Binding Source=" + value.Raw + "}" : value.Raw;
            }
            else
            {
                written = null;
            }

            return written is null ? null : "write Value=" + written + " instead";
        }

        private void AddExtensionsInText(string text, List<string> extensions)
        {
            foreach (var extension in extensions)
            {
                text = text.Replace(extension, "{" + this.GetPlaceholder(extension).Name + "}");
                if (!this.extensionsInText.Contains(extension))
                {
                    this.extensionsInText.Add(extension);
                }
            }

            var escaped = (text.StartsWith("{", StringComparison.Ordinal) ? "{}" : string.Empty) + text;
            this.correctedTexts.Add(this.isElement ? "\"" + escaped + "\"" : "'" + escaped.Replace("\\", "\\\\").Replace("'", "\\'") + "'");
        }

        // The placeholder that shows an extension, and the argument that fills it: a binding names it by its path, another value needs an sgt:Arg.
        private (string Name, string Argument) GetPlaceholder(string extension)
        {
            var value = XamlValueReader.Read(this.scope, MarkupValue.Extension(extension), this.dialect);
            return value.Name is { } name ? (name, extension) : ("Value", "{sgt:Arg Value, " + extension + "}");
        }

        private void AddError(string message)
        {
            this.error = this.error is null ? message : this.error + "; " + message;
        }
    }
}
