// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Diagnostics.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator;

using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

/// <summary>
/// The diagnostics of the WinUI generator: SGT30xx for XAML checks that do not depend on the platform (the WPF and Avalonia generators use the same ids and meanings),
/// SGT31xx for WinUI-specific ones. They are located in the XAML file.
/// </summary>
internal static class Diagnostics
{
    /// <summary>The category of every Sundew.GetText diagnostic.</summary>
    public const string Category = "Sundew.GetText";

    /// <summary>SGT3001: a XAML file could not be parsed.</summary>
    public static readonly DiagnosticDescriptor InvalidXaml = new DiagnosticDescriptor(
        "SGT3001",
        "XAML file could not be parsed",
        "'{0}' could not be read as XML: {1}; its {{sgt:...}} usages are not live",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The generator reads each XAML file to build the table of properties the markup extensions keep live and the argument names of its texts.");

    /// <summary>SGT3002: a name in the text has no argument on the element.</summary>
    public static readonly DiagnosticDescriptor NameWithoutArgument = new DiagnosticDescriptor(
        "SGT3002",
        "Name in the text has no argument",
        "{{{0}}} in {1} has no argument on <{2}>; add sgt:Localizations.ArgumentN=\"{{x:Bind ...{0}}}\" or <sgt:Arg Placeholder=\"{0}\" .../> (names match case-sensitively)",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A named hole is filled by the argument with its name: the last segment of the binding path of an sgt:Localizations.ArgumentN, the Placeholder of an sgt:Arg in the element form, or for a plural the path of sgt:Localizations.Count. Without one, the hole shows raw.");

    /// <summary>SGT3003: an argument's name is not in any text on the element.</summary>
    public static readonly DiagnosticDescriptor ArgumentNotInText = new DiagnosticDescriptor(
        "SGT3003",
        "Argument name is not in the text",
        "{0} is named '{1}', which is not in {2} (the texts on the element have {3})",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The attached arguments belong to the element, so every translation on it sees them; a name no text of the element has is a typo or a stale argument. Names match case-sensitively.");

    /// <summary>SGT3004: two arguments derive the same name.</summary>
    public static readonly DiagnosticDescriptor SameDerivedName = new DiagnosticDescriptor(
        "SGT3004",
        "Two arguments derive the same name",
        "{0} and {1} both derive the name '{2}' in {3}; name one with <sgt:Arg Placeholder=\"...\" Value=\"...\"/>",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A derived name is the last segment of the binding path, so ViewModel.Source.Name and ViewModel.Target.Name are both Name.");

    /// <summary>SGT3005: two arguments have the same name.</summary>
    public static readonly DiagnosticDescriptor SameName = new DiagnosticDescriptor(
        "SGT3005",
        "Two arguments have the same name",
        "{0} and {1} have the same name '{2}' in {3}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>SGT3006: no name can be derived for an argument.</summary>
    public static readonly DiagnosticDescriptor ArgumentWithoutName = new DiagnosticDescriptor(
        "SGT3006",
        "Argument has no name",
        "No name for {0} in {1}: {2}; {3}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The name of an argument is the last segment of its x:Bind or Binding path. A binding without a path, an ElementName binding without a path, an indexer, a function call, a negation and a literal value give none. Such an argument has only its number: it fills {0}, {1} and so on, where translators see a number instead of a name, as SGT0008 reports for C#, and never a named hole. An sgt:Arg whose Placeholder is a markup extension is named at run time only, so the build cannot check it.");

    /// <summary>SGT3007: one file uses a text with different argument names.</summary>
    public static readonly DiagnosticDescriptor DifferentNamesInFile = new DiagnosticDescriptor(
        "SGT3007",
        "Same text with different argument names in one file",
        "{0} is used with different argument names in this XAML file ({1}); {2}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The run time finds the names of a text by its XAML file, and within a file by the element's x:Name only where the file uses the text with different names.");

    /// <summary>SGT3008: a markup extension could not be parsed.</summary>
    public static readonly DiagnosticDescriptor InvalidMarkup = new DiagnosticDescriptor(
        "SGT3008",
        "Markup extension could not be parsed",
        "{{{0}}} on '{1}' could not be parsed: {2}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>SGT3009: a binding inside the extension.</summary>
    public static readonly DiagnosticDescriptor BindingInExtension = new DiagnosticDescriptor(
        "SGT3009",
        "Binding inside the extension",
        "{{{0}}} on {{{1}}}.{2} compiles but fails at startup; put bound values on sgt:Localizations.Value, ArgumentN or Count",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "WinUI markup extensions take no bindings: an x:Bind inside one compiles and crashes at startup.");

    /// <summary>SGT3010: {sgt:Localize} in library XAML.</summary>
    public static readonly DiagnosticDescriptor ApplicationExtensionInLibrary = new DiagnosticDescriptor(
        "SGT3010",
        "Application extension in library XAML",
        "{{sgt:{0}}} in a library uses the application's catalog domain; use {{l:{0}}} with xmlns:l=\"using:{1}\"",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Each library with XAML gets a generated Localize and Plural in its root namespace that translate in the library's own catalog domain.");

    /// <summary>SGT3011: a plural has no count.</summary>
    public static readonly DiagnosticDescriptor PluralWithoutCount = new DiagnosticDescriptor(
        "SGT3011",
        "Plural has no count",
        "{0} {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A plural is counted by sgt:Localizations.Count on its element, or by the argument Count= names.");

    /// <summary>SGT3012: two XAML files have the same URI.</summary>
    public static readonly DiagnosticDescriptor SameUri = new DiagnosticDescriptor(
        "SGT3012",
        "Two XAML files have the same URI",
        "'{0}' and '{1}' are both loaded from {2}; the argument names of one may be applied to the other",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>SGT3013: the generated extension's name is taken.</summary>
    public static readonly DiagnosticDescriptor ExtensionNameTaken = new DiagnosticDescriptor(
        "SGT3013",
        "Generated extension name taken",
        "'{0}' already exists, so no per-library {{l:{1}}} is generated; library XAML must set Domain=",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>SGT3014: one name is written with different formats.</summary>
    public static readonly DiagnosticDescriptor DifferentFormats = new DiagnosticDescriptor(
        "SGT3014",
        "One name with different formats",
        "{{{0}}} is written with different formats ({1}) in {2}; every {{{0}}} is formatted with the first, in the source text and in every translation, so give the other a name of its own",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The alignment and format a XAML msgid writes for a name act as the code's: they apply to every hole of that name, in every language. A translator's own formats are dropped.");

    /// <summary>SGT3015: a Python format spec in a XAML msgid.</summary>
    public static readonly DiagnosticDescriptor PythonFormat = new DiagnosticDescriptor(
        "SGT3015",
        "Python format spec in a XAML text",
        "{{{0}:{1}}} in {2} looks like a Python format spec, but the format of a XAML text is a .NET format string, so it prints literally (write, for example, {{{0}:F2}} for .2f)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The msgid is flagged python-brace-format for translation tools, but the run time formats with .NET format strings; '.2f' is a .NET custom format that prints '2f' after the number.");

    /// <summary>SGT3016: a translation source that needs values of the element, which never reach it.</summary>
    public static readonly DiagnosticDescriptor ElementValuesOnLocalizedSource = new DiagnosticDescriptor(
        "SGT3016",
        "Translation source without the element's values",
        "{{Binding Source={{{0} ...}}}} {1} gets no {2}: on WinUI the Source of a binding has no element, so the sgt:Localizations values of <{3}> never reach it and {4}; set the property to {{{0} ...}} itself, which reads the element's values",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "{Binding Source={sgt:Localize Text=...}} gives the binding a live translation of a constant text. A WinUI markup extension takes no bindings, so a translation's values are on its element (sgt:Localizations.Count, Value, ArgumentN, Arguments), and the Source of a binding has none: a plural never gets its count, a text never gets its arguments and {sgt:Localize} without a Text never gets its Value, whatever the element sets. The same holds for <Binding Source=\"{sgt:Localize ...}\"/> and <Binding.Source> in a property element. This is SGT3016 of WPF and Avalonia, where the values are bound on the extension itself.");

    /// <summary>SGT3101: an unresolved XAML type.</summary>
    public static readonly DiagnosticDescriptor UnresolvedType = new DiagnosticDescriptor(
        "SGT3101",
        "Unresolved XAML type",
        "Cannot resolve the XAML type '{0}' in '{1}'; {{{2}}} on '{3}' will not update on a language change",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>SGT3102: not a dependency property.</summary>
    public static readonly DiagnosticDescriptor NotDependencyProperty = new DiagnosticDescriptor(
        "SGT3102",
        "Not a dependency property",
        "'{0}.{1}' has no public static DependencyProperty '{1}Property' and no settable string or object property; {{{2}}} sets it once",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>SGT3103: nested in another markup extension.</summary>
    public static readonly DiagnosticDescriptor NestedExtension = new DiagnosticDescriptor(
        "SGT3103",
        "Nested in another markup extension",
        "{{{0}}} inside {{{1}}} targets the outer extension, so it is translated once; inside a binding use {{Binding Source={{sgt:Localize Text=...}}}}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>SGT3104: unknown content property.</summary>
    public static readonly DiagnosticDescriptor UnknownContentProperty = new DiagnosticDescriptor(
        "SGT3104",
        "Unknown content property",
        "'{0}' has no [ContentProperty], so the property {{{1}}} sets is unknown",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>SGT3105: a binding in a WinUI Setter.</summary>
    public static readonly DiagnosticDescriptor BindingInSetter = new DiagnosticDescriptor(
        "SGT3105",
        "Binding in a WinUI Setter",
        "{{Binding Source={{{0}}}}} in a Setter never updates and leaks one object per element; write Value=\"{{{0} ...}}\"",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>SGT3106: [LocalizableProperty] names nothing.</summary>
    public static readonly DiagnosticDescriptor LocalizablePropertyNotFound = new DiagnosticDescriptor(
        "SGT3106",
        "LocalizableProperty names nothing",
        "No DependencyProperty '{1}Property' and no settable string or object property '{1}' on '{0}' or its base types",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>SGT3107: a named text in a Setter.</summary>
    public static readonly DiagnosticDescriptor NamedTextInSetter = new DiagnosticDescriptor(
        "SGT3107",
        "Named text in a WinUI Setter",
        "{0} in a Setter has named holes ({1}), but no argument names are derived for a Setter: the arguments belong to each styled element, which can be in any file; name them with <sgt:Localizations.Arguments><sgt:Arg Placeholder=\"...\" Value=\"...\"/> on the styled elements, else the holes show raw",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A Setter's text is translated for each element its style applies to, with that element's values. Names derived in the Setter's file would belong to other elements, which could swap values, so the run time never uses them for a Setter.");

    /// <summary>SGT3108: a named text of the application's extension in a library's theme dictionary.</summary>
    public static readonly DiagnosticDescriptor ApplicationExtensionInThemeDictionary = new DiagnosticDescriptor(
        "SGT3108",
        "Named text of the application's extension in a library theme dictionary",
        "{{sgt:{0}}} with the named text {1} in a library's theme dictionary stays raw at run time: a theme dictionary is recognised by its keys only for the library's own extension, because a dictionary with the same keys loaded by XamlReader.Load with {{sgt:{0}}} looks the same; use the library's {{l:{0}}}, or name the arguments with <sgt:Localizations.Arguments>",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "WinUI loads a theme dictionary (Themes/Generic.xaml) without Source, so the run time finds its argument names by its keys. Raw holes are acceptable, swapped values never: the names are used only for the library's own {l:Localize} and {l:Plural}.");

    /// <summary>SGT3018: a plural's NullText has braces, which it shows as written.</summary>
    public static readonly DiagnosticDescriptor BracesInNullText = new DiagnosticDescriptor(
        "SGT3018",
        "NullText with braces",
        "NullText '{0}' of {1} has braces, which it shows as written: a NullText is a plain text, translated but never formatted, because there is no count to show",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A plural shows its NullText while its count is not set, not bound yet, null or not a whole number. The NullText is looked up as a plain msgid with the plural's Domain and Context and is not formatted, so a hole such as {0} or {Count} would show raw and {{ would show doubled.");

    /// <summary>SGT3019: a Converter or ConverterParameter on a plural.</summary>
    public static readonly DiagnosticDescriptor ConverterOnPlural = new DiagnosticDescriptor(
        "SGT3019",
        "Converter on a plural",
        "{0} takes no {1}: a plural is counted by a number, so convert the count in its binding instead ({2})",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Only {sgt:Localize} has a Converter, which maps its Value to the text to translate. A plural has no Value, and its count must be a whole number, so a converter for the count belongs in the binding of the count. The plural's texts are still extracted.");

    /// <summary>SGT3020: a Converter that is never called, because there is no Value or the text does not show it.</summary>
    public static readonly DiagnosticDescriptor ConverterWithoutValue = new DiagnosticDescriptor(
        "SGT3020",
        "Converter that is never called",
        "{0} has a Converter, but {1}, so the converter is never called; {2}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The Converter of {sgt:Localize} maps its Value to the text to translate, and it is called only while the Value is set and shown: when the extension has no text, or when {0} of its text takes the Value because no argument 0 is set. Otherwise the extension shows its text, or nothing, as if it had no converter.");

    /// <summary>SGT3021: a ConverterParameter without a Converter.</summary>
    public static readonly DiagnosticDescriptor ConverterParameterWithoutConverter = new DiagnosticDescriptor(
        "SGT3021",
        "ConverterParameter without a Converter",
        "{0} has a ConverterParameter but no Converter, so the parameter is ignored",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The ConverterParameter of {sgt:Localize} is passed to its Converter, so without a Converter nothing reads it.");

    /// <summary>SGT3024: a numbered hole of a named text that is not at its own number.</summary>
    public static readonly DiagnosticDescriptor MisplacedNumber = new DiagnosticDescriptor(
        "SGT3024",
        "Numbered hole out of place in a named text",
        "{0} is shown as written, with its holes unfilled: {{{1}}} is hole {2} of the text, counted from 0; name it, or give it that number for an argument without a name",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A text may mix numbered and named holes only when each number is the hole's place among the different holes, counted from 0, those of a plural's PluralText first: '{0} by {Author}' is filled, '{Title} by {0}' is not, because its arguments would be ambiguous. Name every hole instead, and name an argument without a name with sgt:Arg.");

    /// <summary>SGT3025: a numbered hole without an argument of its own.</summary>
    public static readonly DiagnosticDescriptor NumberWithoutArgument = new DiagnosticDescriptor(
        "SGT3025",
        "Numbered hole without an argument of its own",
        "{{{0}}} in {1} {2}; {3}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A numbered hole takes the sgt:Localizations.ArgumentN with its number, counted from 0, or the Value for {0}. Without one it shows nothing, and when that argument also has the name of another hole, both show the same value. The count of a plural is {0} only when the plural has no arguments and no named holes; otherwise name its hole. An element without any sgt:Localizations value is not checked, because code or a style may set the arguments.");

    private static readonly Dictionary<string, DiagnosticDescriptor> ById = new[]
    {
        InvalidXaml, NameWithoutArgument, ArgumentNotInText, SameDerivedName, SameName, ArgumentWithoutName, DifferentNamesInFile, InvalidMarkup,
        BindingInExtension, ApplicationExtensionInLibrary, PluralWithoutCount, SameUri, ExtensionNameTaken, DifferentFormats, PythonFormat, ElementValuesOnLocalizedSource, UnresolvedType,
        NotDependencyProperty, NestedExtension, UnknownContentProperty, BindingInSetter, LocalizablePropertyNotFound, NamedTextInSetter,
        ApplicationExtensionInThemeDictionary, BracesInNullText, ConverterOnPlural, ConverterWithoutValue, ConverterParameterWithoutConverter, MisplacedNumber, NumberWithoutArgument,
    }.ToDictionary(x => x.Id);

    /// <summary>
    /// Gets a descriptor by its id.
    /// </summary>
    /// <param name="id">The id.</param>
    /// <returns>The descriptor.</returns>
    public static DiagnosticDescriptor Get(string id) => ById[id];
}
