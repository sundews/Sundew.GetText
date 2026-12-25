// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlExtractor.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction.Xaml;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Sundew.GetText.Internal;
using Sundew.GetText.Xaml.Generator;
using Sundew.GetText.Xaml.Generator.Model;
using WinUIModel = Sundew.GetText.WinUI.Generator.Model;
using WinUIXaml = Sundew.GetText.WinUI.Generator.Xaml;
using XamlScan = Sundew.GetText.Xaml.Generator.Xaml.XamlScan;
using XamlNamespaces = Sundew.GetText.Xaml.Generator.Xaml.XamlNamespaces;

/// <summary>
/// Extracts the texts of <c>{sgt:Localize}</c>, <c>{sgt:Plural}</c> and a library's <c>{l:Localize}</c> and <c>{l:Plural}</c> from XAML and
/// AXAML, with the scanners the generators use, so sgx sees each file as the generators do. A named text loses its specs, as the run
/// time looks it up (<see cref="NamedHoles.GetCatalogMsgId"/>), and keeps them for the translator's note (<see cref="ExtractedText.Formats"/>). The NullText of a plural is an entry of its own: a plain text in the
/// plural's domain and context, never formatted.
/// </summary>
internal sealed class XamlExtractor
{
    // The numbered argument slots of the run time (ArgumentInput.ArgumentCount: Localizations.Argument0 to Argument9 on WinUI).
    private const int ArgumentSlots = 10;

    private static readonly HashSet<string> LocalizeNames = new HashSet<string>(StringComparer.Ordinal) { "Localize", "LocalizeExtension" };
    private static readonly HashSet<string> PluralNames = new HashSet<string>(StringComparer.Ordinal) { "Plural", "PluralExtension" };

    private readonly Func<string, XamlPlatformKind, ExtensionOwner> findOwner;
    private readonly List<ExtractedText> texts;
    private readonly List<SgxDiagnostic> diagnostics;

    /// <summary>
    /// Initializes a new instance of the <see cref="XamlExtractor"/> class.
    /// </summary>
    /// <param name="findOwner">
    /// Finds the project a library's extension comes from (<see cref="ExtensionOwners.Find"/>), by the extension's XML namespace
    /// (<c>clr-namespace:</c> or <c>using:</c>) and the platform of the file.
    /// </param>
    /// <param name="texts">The list the texts are added to.</param>
    /// <param name="diagnostics">The list the diagnostics are added to.</param>
    public XamlExtractor(Func<string, XamlPlatformKind, ExtensionOwner> findOwner, List<ExtractedText> texts, List<SgxDiagnostic> diagnostics)
    {
        this.findOwner = findOwner;
        this.texts = texts;
        this.diagnostics = diagnostics;
    }

    /// <summary>
    /// Gets the contexts that enums are looked up under with <c>Value=</c> and <c>Context=</c>, with where.
    /// </summary>
    public List<(string Context, string Path, int Line)> EnumLookups { get; } = new List<(string Context, string Path, int Line)>();

    /// <summary>
    /// Chooses the scanner of a file: AXAML is Avalonia; XAML of a WPF or WinUI project is that; otherwise the file's namespaces decide.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="text">The text.</param>
    /// <param name="useWpf">Whether the project sets UseWPF.</param>
    /// <param name="useWinUI">Whether the project uses WinUI.</param>
    /// <returns>The platform.</returns>
    public static XamlPlatformKind GetPlatform(string path, string text, bool useWpf, bool useWinUI)
    {
        if (path.EndsWith(".axaml", StringComparison.OrdinalIgnoreCase))
        {
            return XamlPlatformKind.Avalonia;
        }

        if (useWinUI)
        {
            return XamlPlatformKind.WinUI;
        }

        if (useWpf)
        {
            return XamlPlatformKind.Wpf;
        }

        if (text.Contains(XamlNamespaces.Avalonia, StringComparison.Ordinal))
        {
            return XamlPlatformKind.Avalonia;
        }

        return text.Contains("\"using:", StringComparison.Ordinal) ? XamlPlatformKind.WinUI : XamlPlatformKind.Wpf;
    }

    /// <summary>
    /// Extracts the texts of a file.
    /// </summary>
    /// <param name="path">The full path.</param>
    /// <param name="text">The text.</param>
    /// <param name="platform">The platform.</param>
    public void Extract(string path, string text, XamlPlatformKind platform)
    {
        XDocument document;
        try
        {
            document = XDocument.Parse(text, LoadOptions.SetLineInfo);
        }
        catch (XmlException exception)
        {
            this.diagnostics.Add(SgxDiagnostics.Create(SgxDiagnostics.InvalidXaml, path, exception.LineNumber, exception.LinePosition, "the XAML does not parse (" + exception.Message + "); the file is skipped"));
            return;
        }

        var positions = ElementPositions.Create(document);
        if (platform == XamlPlatformKind.WinUI)
        {
            this.ExtractWinUI(path, text, positions);
        }
        else
        {
            this.ExtractXaml(path, text, platform, positions);
        }
    }

    private static bool IsLocalize(string name) => LocalizeNames.Contains(name);

    private static bool IsPlural(string name) => PluralNames.Contains(name);

    private static string? AsRead(string? value, XamlDialect dialect)
    {
        // WPF drops every carriage return of a property value (&#13;&#10; reads as \n, a lone &#13; as nothing), so its run time looks the
        // text up without them.
        return dialect == XamlDialect.Wpf ? value?.Replace("\r", string.Empty, StringComparison.Ordinal) : value;
    }

    private void ExtractXaml(string path, string text, XamlPlatformKind platform, ElementPositions positions)
    {
        var dialect = platform == XamlPlatformKind.Avalonia ? XamlDialect.Avalonia : XamlDialect.Wpf;
        var model = XamlScan.Scan(path, text, dialect);
        foreach (var usage in model.Usages)
        {
            var name = usage.Extension.Name;
            if (!IsLocalize(name) && !IsPlural(name))
            {
                continue;
            }

            var domain = this.GetDomain(usage.Extension.XmlNamespace, usage.Domain, platform, path, usage.Line, usage.Column);
            if (domain is null)
            {
                continue;
            }

            if (usage.Error != null)
            {
                this.Report(SgxDiagnostics.InvalidUsage, path, usage.Line, usage.Column, "the markup extension cannot be read (" + usage.Error + "); it is skipped");
                continue;
            }

            var isPlural = IsPlural(name);
            if (usage.Text is null)
            {
                this.AddValueOnly(path, usage.Line, usage.Column, usage.Value != null, usage.TextContext);
                continue;
            }

            var isFormatted = usage.Arguments.Count > 0 || usage.Value != null || isPlural;
            var pluralText = isPlural ? usage.PluralText ?? string.Empty : null;
            var element = positions.Find(usage.Line, usage.Column);
            this.Add(domain.Value.Name, AsRead(usage.TextContext, dialect), AsRead(usage.Text, dialect)!, AsRead(pluralText, dialect), isFormatted, HoleSource.Extension, path, usage.Line, usage.Column, element);
            if (isPlural && usage.NullText != null)
            {
                this.AddNullText(domain.Value.Name, AsRead(usage.TextContext, dialect), AsRead(usage.NullText, dialect)!, AsRead(usage.Text, dialect)!, AsRead(pluralText, dialect), path, usage.Line, usage.Column, element);
            }
        }
    }

    private void ExtractWinUI(string path, string text, ElementPositions positions)
    {
        var scan = WinUIXaml.XamlFileScanner.Scan(path, text, null, false);
        foreach (var element in scan.Elements)
        {
            var hasArguments = element.Arguments.Any(x => x.Index >= 0) || element.ElementArguments.Count > 0;
            var hasValue = element.Arguments.Any(x => x.Index == WinUIModel.ArgumentUse.ValueIndex);
            foreach (var usage in element.Usages)
            {
                var name = usage.Extension.Name;
                if (!IsLocalize(name) && !IsPlural(name))
                {
                    continue;
                }

                var values = usage.Values;
                var domain = this.GetDomain(usage.Extension.XmlNamespace, values?.Domain, XamlPlatformKind.WinUI, path, usage.Line, usage.Column);
                if (domain is null)
                {
                    continue;
                }

                if (values is null)
                {
                    this.Report(SgxDiagnostics.InvalidUsage, path, usage.Line, usage.Column, "the markup extension cannot be read (" + usage.ParseError + "); it is skipped");
                    continue;
                }

                // A binding written inside the extension (Value={Binding X}) is reported by the WinUI generator, which does not support it;
                // the text is still formatted.
                var hasBoundValue = hasValue || values.BoundProperties.Any(x => x.StartsWith("Value=", StringComparison.Ordinal));
                var hasBoundArguments = hasArguments || values.BoundProperties.Any(x => x.StartsWith("Argument", StringComparison.Ordinal));
                var isPlural = IsPlural(name);
                if (values.Text is null)
                {
                    if (values.BoundProperties.FirstOrDefault(x => x.StartsWith("Text=", StringComparison.Ordinal) || x.StartsWith('=')) is { } boundText)
                    {
                        this.Report(SgxDiagnostics.InvalidUsage, path, usage.Line, usage.Column, "the markup extension cannot be read (" + WinUIXaml.WrittenText.DescribeBound(isPlural, boundText.Substring(0, boundText.IndexOf('=', StringComparison.Ordinal))) + "); it is skipped");
                        continue;
                    }

                    if (values.TextIsMarkup)
                    {
                        this.Report(SgxDiagnostics.InvalidUsage, path, usage.Line, usage.Column, "the Text is given by another markup extension, so sgx cannot see it; nothing is extracted");
                        continue;
                    }

                    // In a Setter the Value is on each styled element, such as the Value a Converter maps to the text to translate.
                    this.AddValueOnly(path, usage.Line, usage.Column, hasBoundValue || usage.Kind == WinUIModel.UsageKind.SetterValue, values.Context);
                    continue;
                }

                var isFormatted = hasBoundArguments || hasBoundValue || isPlural;
                var holes = usage.Kind == WinUIModel.UsageKind.SetterValue ? HoleSource.WinUISetter : HoleSource.WinUIElement;
                var xmlElement = positions.Find(usage.Line, usage.Column);
                this.Add(domain.Value.Name, values.Context, values.Text, isPlural ? values.PluralText ?? string.Empty : null, isFormatted, holes, path, usage.Line, usage.Column, xmlElement);
                if (isPlural && values.NullText != null)
                {
                    this.AddNullText(domain.Value.Name, values.Context, values.NullText, values.Text, values.PluralText, path, usage.Line, usage.Column, xmlElement);
                }
            }
        }
    }

    private DomainChoice? GetDomain(string xmlNamespace, string? domain, XamlPlatformKind platform, string path, int line, int column)
    {
        if (XamlNamespaces.IsSundewGetText(xmlNamespace))
        {
            return new DomainChoice(domain);
        }

        var clrNamespace = XamlNamespaces.GetClrNamespace(xmlNamespace);
        if (clrNamespace is null)
        {
            return null;
        }

        // A library's own {l:Localize}, generated into its root namespace: the domain of the project it comes from. The run
        // time looks its texts up in the library's domain, so a library that is not an input project (a package) cannot be filed.
        if (domain != null)
        {
            return new DomainChoice(domain);
        }

        var owner = this.findOwner(xmlNamespace, platform);
        switch (owner.Kind)
        {
            case ExtensionOwnerKind.Own:
                return new DomainChoice(null);
            case ExtensionOwnerKind.Library:
                return new DomainChoice(owner.Domain);
            case ExtensionOwnerKind.Ambiguous:
                var hint = platform == XamlPlatformKind.Avalonia
                    ? "write xmlns:l=\"clr-namespace:" + clrNamespace + ";assembly=...\" with the library's assembly, or set Domain="
                    : "reference only the library it comes from, or set Domain=";
                this.Report(SgxDiagnostics.AmbiguousLibrary, path, line, column, "'" + clrNamespace + "' is the root namespace of several input projects that generate the extensions (" + string.Join(", ", owner.Candidates) + "), so the domain its extension looks texts up in is not known; it is skipped (" + hint + ")");
                return null;
            default:
                var assembly = ExtensionOwners.GetAssembly(xmlNamespace);
                var what = assembly is null
                    ? "'" + clrNamespace + "' is the root namespace of no input project that generates the extensions"
                    : "'" + assembly + "' is the assembly of no input project";
                this.Report(SgxDiagnostics.UnknownLibrary, path, line, column, what + ", so the domain its extension looks texts up in is not known; it is skipped (pass the library's project too, or set Domain=)");
                return null;
        }
    }

    private void AddValueOnly(string path, int line, int column, bool hasValue, string? context)
    {
        if (!hasValue)
        {
            this.Report(SgxDiagnostics.InvalidUsage, path, line, column, "the markup extension has no text and no Value; nothing is extracted");
            return;
        }

        if (context != null)
        {
            // An enum Value has its texts from [LocalizedEnum]; under another context sgx cannot see the enum type.
            this.EnumLookups.Add((context, path, line));
            this.Report(SgxDiagnostics.EnumContext, path, line, column, "a Value is looked up under the context '" + context + "'; the texts of every [LocalizedEnum] enum of the project are extracted under it");
        }
    }

    private static string? DescribeHolesWithoutArguments(string text, List<string> names, HoleSource holes)
    {
        // The run time formats every XAML text on every platform (LocalizationRequest.Translate): a numbered hole without a value gets
        // null from its slot ({0} to {9}, ArgumentInput.ArgumentCount slots), which shows empty, and any other hole without a value (a named
        // one, or {10} on, which has no slot) gets its own text, which shows raw (ArgumentAssembler.GetArgument).
        var named = names.Any(x => !IsNumber(x));
        var slotted = names.Any(HasSlot);
        var raw = names.FirstOrDefault(x => !HasSlot(x));
        var shows = !slotted
            ? "a hole without a value shows raw, as {" + raw + "}"
            : raw is null
                ? "a hole without a value shows empty"
                : named && names.All(x => !IsNumber(x) || HasSlot(x))
                    ? "a numbered hole without a value shows empty and a named one shows raw"
                    : "a hole from {0} to {9} without a value shows empty and any other shows raw, as {" + raw + "}";
        return holes switch
        {
            // A Setter's text takes the values of each element its style applies to, which can be in any file: numbered holes are filled by
            // their sgt:Localizations.ArgumentN, so only named holes are reported, as the WinUI generator does (SGT3107).
            HoleSource.WinUISetter when !named => null,
            HoleSource.WinUISetter => "'" + text + "' is in a Setter, whose text takes the values of each element the style applies to: named holes are filled only by an <sgt:Arg Placeholder=\"...\"> on those elements; the run time formats it, so " + shows,
            HoleSource.WinUIElement => "'" + text + "' has holes but its element sets no sgt:Localizations arguments or Value; the run time formats it anyway, so " + shows,
            _ => "'" + text + "' has holes but no arguments or Value; the run time formats it anyway, so " + shows,
        };
    }

    private static bool IsNumber(string name)
    {
        return name.Length != 0 && name.All(x => x >= '0' && x <= '9');
    }

    private static bool HasSlot(string name)
    {
        // The run time has a slot for {0} to {9} (ArgumentInput.ArgumentCount), also written with leading zeros, as {00}.
        return IsNumber(name) && name.Length <= 6 && int.Parse(name, CultureInfo.InvariantCulture) < ArgumentSlots;
    }

    private void Add(string? domain, string? context, string text, string? pluralText, bool isFormatted, HoleSource holes, string path, int line, int column, XElement? element)
    {
        var names = new List<string>();
        var layout = NamedHoles.GetArgumentNames(text, pluralText, names);
        if (layout == NamedLayout.Malformed && isFormatted)
        {
            this.Report(SgxDiagnostics.MalformedBraces, path, line, column, "the braces of '" + text + "' are malformed; it has no format flag");
        }

        if (!isFormatted && names.Count > 0 && layout != NamedLayout.Malformed)
        {
            // The run time formats every XAML text (LocalizationRequest.Translate), so the .pot says so too.
            var message = DescribeHolesWithoutArguments(text, names, holes);
            if (message != null)
            {
                this.Report(SgxDiagnostics.HolesWithoutArguments, path, line, column, message);
            }

            isFormatted = true;
        }

        var msgId = layout == NamedLayout.Malformed ? text : NamedHoles.GetCatalogMsgId(text, layout);
        if (msgId.Length == 0)
        {
            this.Report(SgxDiagnostics.EmptyMsgId, path, line, column, "the text is empty; an empty msgid is the catalog's header");
            return;
        }

        var msgIdPlural = pluralText is null ? null : (layout == NamedLayout.Malformed ? pluralText : NamedHoles.GetCatalogMsgId(pluralText, layout));
        var comments = element is null ? (IReadOnlyList<string>)Array.Empty<string>() : GetComments(element);
        this.texts.Add(new ExtractedText(domain, context, msgId, msgIdPlural, isFormatted, path, line, comments)
        {
            // Any other text is the msgid as written, formats and all.
            Formats = layout == NamedLayout.Named ? ExtractedText.GetFormats(names, NamedHoles.GetSuffixes(text, pluralText, names)) : Array.Empty<KeyValuePair<string, string>>(),
        });
    }

    private void AddNullText(string? domain, string? context, string nullText, string text, string? pluralText, string path, int line, int column, XElement? element)
    {
        // The run time looks the NullText up as written (LocalizationRequest.TranslateNullText): a plain msgid, never formatted. One that
        // reads as empty (WPF drops a lone &#13;) is no NullText at run time either, and an empty msgid would be the catalog's header.
        if (nullText.Length == 0)
        {
            return;
        }

        if (nullText.IndexOfAny(new[] { '{', '}' }) >= 0)
        {
            // What the generators' SGT3018 says; the entry is still extracted, because the run time looks it up as written.
            var where = "'" + text + "'" + (pluralText is null ? string.Empty : "/'" + pluralText + "'") + (context is null ? string.Empty : " (Context '" + context + "')");
            this.Report(SgxDiagnostics.NullTextBraces, path, line, column, "NullText '" + nullText + "' of " + where + " has braces, which it shows as written: a NullText is a plain text, translated but never formatted, because there is no count to show");
        }

        var comments = element is null ? (IReadOnlyList<string>)Array.Empty<string>() : GetComments(element);
        this.texts.Add(new ExtractedText(domain, context, nullText, null, false, path, line, comments));
    }

    private static List<string> GetComments(XElement element)
    {
        var comments = TranslatorComments.Get(element);
        if (comments.Count == 0 && (IsLocalize(element.Name.LocalName) || IsPlural(element.Name.LocalName)))
        {
            // An extension in element syntax: the comment may precede the element whose property it sets.
            for (var parent = element.Parent; parent != null && comments.Count == 0; parent = parent.Parent)
            {
                if (!parent.Name.LocalName.Contains('.', StringComparison.Ordinal))
                {
                    comments = TranslatorComments.Get(parent);
                    break;
                }
            }
        }

        return comments;
    }

    private void Report(string id, string path, int line, int column, string message)
    {
        this.diagnostics.Add(SgxDiagnostics.Create(id, path, line, column, message));
    }

    /// <summary>
    /// Where the values of a usage's holes come from, which decides what SGX0018 says.
    /// </summary>
    private enum HoleSource
    {
        /// <summary>WPF and Avalonia: the extension's own arguments and Value.</summary>
        Extension,

        /// <summary>WinUI: the sgt:Localizations values of the usage's element.</summary>
        WinUIElement,

        /// <summary>WinUI Setter: the sgt:Localizations values of each element the style applies to.</summary>
        WinUISetter,
    }

    /// <summary>
    /// The domain a usage names, or <see langword="null"/> for the project's.
    /// </summary>
    /// <param name="Name">The domain.</param>
    private readonly record struct DomainChoice(string? Name);
}
