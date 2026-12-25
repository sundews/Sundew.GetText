// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Diagnostics.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator;

using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

/// <summary>
/// The diagnostics of the WPF and Avalonia generators, located in the XAML file: SGT30xx for the checks that do not depend on the platform,
/// with the IDs and meanings of the WinUI generator's, SGT32xx for WPF and SGT33xx for Avalonia.
/// </summary>
internal static class Diagnostics
{
    /// <summary>The category of every Sundew.GetText diagnostic.</summary>
    public const string Category = "Sundew.GetText";

    /// <summary>SGT3001: a XAML file could not be parsed.</summary>
    public static readonly DiagnosticDescriptor InvalidXaml = new DiagnosticDescriptor(
        "SGT3001",
        "XAML file could not be parsed",
        "'{0}' could not be read as XML: {1}; its {{sgt:...}} usages are not checked",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The generator reads each XAML file to check the texts and arguments of its markup extensions.");

    /// <summary>SGT3002: a name in the text has no argument.</summary>
    public static readonly DiagnosticDescriptor NameWithoutArgument = new DiagnosticDescriptor(
        "SGT3002",
        "Name in the text has no argument",
        "{{{0}}} in {1} has no argument; add {{Binding ...{0}}}, or {{sgt:Arg {0}, {{Binding ...}}}} for a value whose path ends in another name (names match case-sensitively)",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A named hole is filled by the argument with its name: the last segment of a binding path, or the Placeholder of an sgt:Arg. Without one, the hole shows raw.");

    /// <summary>SGT3003: an argument's name is not in the text.</summary>
    public static readonly DiagnosticDescriptor ArgumentNotInText = new DiagnosticDescriptor(
        "SGT3003",
        "Argument name is not in the text",
        "{0} is named '{1}', which is not in {2} (it has {3})",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "An argument whose name the text does not have is a typo or a stale argument. Names match case-sensitively.");

    /// <summary>SGT3004: two arguments derive the same name.</summary>
    public static readonly DiagnosticDescriptor SameDerivedName = new DiagnosticDescriptor(
        "SGT3004",
        "Two arguments derive the same name",
        "{0} and {1} both derive the name '{2}' in {3}; name one with {{sgt:Arg Placeholder, {{Binding ...}}}}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A derived name is the last segment of the binding path, so Source.Name and Target.Name are both Name.");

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
        description: "The name of an argument is the last segment of its binding path. A binding without a path, an ElementName binding without a path, an indexer, a function call, a negation, a literal and x:Static give none. Such an argument has only its number: it fills {0}, {1} and so on, where translators see a number instead of a name, and never a named hole. An sgt:Arg whose Placeholder is a markup extension is named at run time only, so the build cannot check it.");

    /// <summary>SGT3008: a markup extension could not be parsed.</summary>
    public static readonly DiagnosticDescriptor InvalidMarkup = new DiagnosticDescriptor(
        "SGT3008",
        "Markup extension could not be parsed",
        "{0} could not be read: {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>SGT3010: {sgt:Localize} in library XAML.</summary>
    public static readonly DiagnosticDescriptor ApplicationExtensionInLibrary = new DiagnosticDescriptor(
        "SGT3010",
        "Application extension in library XAML",
        "{{sgt:{0}}} in a library falls back to the domain of the XAML file's assembly; use {{l:{0}}} with xmlns:l=\"{1}\"",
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
        description: "A plural is counted by Count={Binding ...}, by the argument Count= names, or by a number such as Count=2.");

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
        "{{{0}}} is written with different formats ({1}) in {2}; every {{{0}}} is formatted with the first, in the source text and in every translation without a format of its own, so give the other a name of its own",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The alignment and format a XAML msgid writes for a name act as the code's: they apply to every hole of that name, in every language. A translation that writes an alignment or a format of its own uses that instead.");

    /// <summary>SGT3015: a Python format spec in a XAML msgid.</summary>
    public static readonly DiagnosticDescriptor PythonFormat = new DiagnosticDescriptor(
        "SGT3015",
        "Python format spec in a XAML text",
        "{{{0}:{1}}} in {2} looks like a Python format spec, but the format of a XAML text is a .NET format string, so it prints literally (write, for example, {{{0}:F2}} for .2f)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The msgid is flagged python-brace-format for translation tools, but the run time formats with .NET format strings; '.2f' is a .NET custom format that prints '2f' after the number.");

    /// <summary>SGT3201: {x:Static} on a property WPF types as BindingBase.</summary>
    public static readonly DiagnosticDescriptor StaticOnBindingProperty = new DiagnosticDescriptor(
        "SGT3201",
        "x:Static on a binding property",
        "{0}={1} fails when the XAML loads, because WPF passes {2} only bindings and text; write {0}={{Binding Source={1}}}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Value, Argument0 to Argument9, Count and the Arguments content of the WPF extensions are bindings, so they keep the text live; a literal text is turned into a constant, an x:Static value is not.");

    /// <summary>SGT3202: a MultiBinding or PriorityBinding argument gives no name.</summary>
    public static readonly DiagnosticDescriptor MultiBindingWithoutName = new DiagnosticDescriptor(
        "SGT3202",
        "MultiBinding argument has no name",
        "No name for {0} in {1}: a {2} has no path; it fills only the hole {{{3}}}, and a named hole without its argument stays visible, so name it with <sgt:Arg Placeholder=\"...\">",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The name of an argument is the last segment of its binding path; a MultiBinding or PriorityBinding has none. Such an argument has only its number: it fills {0}, {1} and so on, and never a named hole.");

    /// <summary>SGT3203: a {TemplateBinding} on a property WPF types as BindingBase.</summary>
    public static readonly DiagnosticDescriptor TemplateBindingOnBindingProperty = new DiagnosticDescriptor(
        "SGT3203",
        "TemplateBinding on a binding property",
        "{0} fails when the XAML loads, because WPF passes {1} no TemplateBinding there; write {2}{3}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Value, Argument0 to Argument9, Count and the Arguments content of the WPF extensions are bindings, and a TemplateBinding is none. A positional argument takes any value, a TemplateBinding too, and a plural is counted by it with Count=<its name>. A Binding to the templated parent works everywhere.");

    /// <summary>SGT3301: a ReflectionBinding value in a NativeAOT project.</summary>
    public static readonly DiagnosticDescriptor ReflectionBindingUnderAot = new DiagnosticDescriptor(
        "SGT3301",
        "Reflection binding under NativeAOT",
        "{0}={1} in {2} is empty under NativeAOT, because a reflection binding reads its path by reflection; use {{Binding ...}} or {{CompiledBinding ...}} with x:DataType",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Reported when PublishAot or IsAotCompatible is true. Compiled bindings are generated at build time and work under NativeAOT; a ReflectionBinding is trimmed away and gives no value.");

    /// <summary>SGT3302: a binding path on an sgt:Localize Source without DataType.</summary>
    public static readonly DiagnosticDescriptor PathOnLocalizedSource = new DiagnosticDescriptor(
        "SGT3302",
        "Binding path on a translation source",
        "The compiled binding with Source={{{0} ...}} names a path, which Avalonia resolves against System.Object and fails to compile; leave the path out (the extension binds Text), or add DataType=core:ILocalized with xmlns:core=\"using:Sundew.GetText\"",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "{Binding Source={sgt:Localize ...}} without a path binds the live translation's Text. A compiled binding resolves a written path against the extension's return type, which is object. The sgt namespace maps only the extensions' assembly, so the core's ILocalized, which every translation the extension returns implements, needs a prefix of its own.");

    /// <summary>SGT3016: a bound value on an sgt:Localize that is the Source of a binding.</summary>
    public static readonly DiagnosticDescriptor BoundValueOnLocalizedSource = new DiagnosticDescriptor(
        "SGT3016",
        "Bound value on a translation source",
        "{0} in {{Binding Source={{{1} ...}}}} is not bound, because the Source of a binding keeps no bindings of its own, so it shows nothing, or its NullText; set the property to {{{1} ...}} itself, which binds its values",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "{Binding Source={sgt:Localize ...}} gives the binding a live translation. Constant arguments, a constant Value and a constant Count are formatted into it and follow the language; a bound one is not, because nothing binds it.");

    /// <summary>SGT3017: a translation source in a binding that writes back.</summary>
    public static readonly DiagnosticDescriptor WritingBindingOnLocalizedSource = new DiagnosticDescriptor(
        "SGT3017",
        "Translation source in a binding that writes back",
        "{{Binding Source={{{0} ...}}}} has Mode={1} after Source, which the extension cannot make one way, and a translation cannot be written back: {2}; leave Mode out or set Mode=OneWay",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A translation is read only, so a binding with Source={sgt:Localize ...} is one way. The extension makes a Default mode OneWay, and also a TwoWay or OneWayToSource mode written before Source; a mode written after Source is set when the extension has run.");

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

    /// <summary>SGT3022: a Converter or ConverterParameter that is not an object the extension can use.</summary>
    public static readonly DiagnosticDescriptor ConverterNotAnObject = new DiagnosticDescriptor(
        "SGT3022",
        "Converter that is not a converter object",
        "{0}={1} of {2} is {3}; write {{StaticResource ...}} or {{x:Static ...}}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The Converter and ConverterParameter of {sgt:Localize} are plain properties of the extension, not bound like its Value: a binding there is not evaluated, and a text is not a converter. On WPF a binding or a {DynamicResource} there makes the XAML fail when it loads. A converter is a resource or a static object, which the extension calls with its Value.");

    /// <summary>SGT3023: a target that cannot be bound, so its text is translated once.</summary>
    public static readonly DiagnosticDescriptor TranslatedOnce = new DiagnosticDescriptor(
        "SGT3023",
        "Text does not follow the language",
        "{{{0}}} on {1} is translated once, when the XAML is loaded, and does not follow a change of the language: {1} is {2}, so it cannot be bound",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A translation follows the language through a binding, so its target must be a property that can be bound: a dependency property on WPF, an AvaloniaProperty on Avalonia. The FallbackValue, TargetNullValue, StringFormat and ConverterParameter of a binding, and the Value of a WPF trigger or Condition, are not. Set a property that can be bound, declare the property of your own control as one, or compare a trigger with a value that is not translated. Suppress the warning where once is enough.");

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
        description: "A numbered hole takes the argument with its number, counted from 0, or the Value for {0}. Without one it shows nothing, and when that argument also has the name of another hole, both show the same value. The count of a plural is {0} only when the plural has no arguments and no named holes; otherwise name its hole.");

    /// <summary>SGT3026: arguments of a translation that has no text.</summary>
    public static readonly DiagnosticDescriptor ArgumentsWithoutText = new DiagnosticDescriptor(
        "SGT3026",
        "Arguments without a text",
        "{0} has arguments but no Text, so they are not shown; write the text with their placeholders, or, for a text that is known only at run time, set its arguments in C#, as in SignedIn = manager.Format(Texts.Domain, pattern), and show it with {{Binding SignedIn.Text}}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Arguments fill the placeholders of the Text that is written in the XAML. Without a Text the extension shows its Value alone: a string is looked up as the text, but its placeholders stay unfilled.");

    private static readonly Dictionary<string, DiagnosticDescriptor> ById = new[]
    {
        InvalidXaml, NameWithoutArgument, ArgumentNotInText, SameDerivedName, SameName, ArgumentWithoutName, InvalidMarkup, ApplicationExtensionInLibrary,
        PluralWithoutCount, ExtensionNameTaken, DifferentFormats, PythonFormat, StaticOnBindingProperty, MultiBindingWithoutName, TemplateBindingOnBindingProperty, ReflectionBindingUnderAot,
        PathOnLocalizedSource, BoundValueOnLocalizedSource, WritingBindingOnLocalizedSource, BracesInNullText, ConverterOnPlural, ConverterWithoutValue,
        ConverterParameterWithoutConverter, ConverterNotAnObject, TranslatedOnce, MisplacedNumber, NumberWithoutArgument, ArgumentsWithoutText,
    }.ToDictionary(x => x.Id);

    /// <summary>
    /// Gets a descriptor by its id.
    /// </summary>
    /// <param name="id">The id.</param>
    /// <returns>The descriptor.</returns>
    public static DiagnosticDescriptor Get(string id) => ById[id];
}
