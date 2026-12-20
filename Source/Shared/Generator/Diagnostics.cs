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
        description: "A named hole is filled by the argument with its name: the last segment of a binding path, or the Name of an sgt:Arg. Without one, the hole shows raw.");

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
        "{0} and {1} both derive the name '{2}' in {3}; name one with {{sgt:Arg Name, {{Binding ...}}}}",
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
        "No name for {0} in {1}: {2}; it fills the hole at its position, and translators see the name of that hole, so name it with {{sgt:Arg Name, ...}}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The name of an argument is the last segment of its binding path. A binding without a path, an ElementName binding without a path, an indexer, a function call, a negation, a literal and x:Static give none; the argument then fills the hole at its own position.");

    /// <summary>SGT3008: a markup extension could not be parsed.</summary>
    public static readonly DiagnosticDescriptor InvalidMarkup = new DiagnosticDescriptor(
        "SGT3008",
        "Markup extension could not be parsed",
        "{{{0}}} on '{1}' could not be read: {2}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>SGT3010: {sgt:Localize} in library XAML (decision 25).</summary>
    public static readonly DiagnosticDescriptor ApplicationExtensionInLibrary = new DiagnosticDescriptor(
        "SGT3010",
        "Application extension in library XAML",
        "{{sgt:{0}}} in a library falls back to the domain of the XAML file's assembly; use {{l:{0}}} with xmlns:l=\"{1}\"",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Each library with XAML gets a generated Localize and Plural in its root namespace that translate in the library's own catalog domain (decision 25).");

    /// <summary>SGT3011: a plural has no count.</summary>
    public static readonly DiagnosticDescriptor PluralWithoutCount = new DiagnosticDescriptor(
        "SGT3011",
        "Plural has no count",
        "{0} {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A plural is counted by Count={Binding ...}, by the argument Count= names, or by its only argument.");

    /// <summary>SGT3013: the generated extension's name is taken.</summary>
    public static readonly DiagnosticDescriptor ExtensionNameTaken = new DiagnosticDescriptor(
        "SGT3013",
        "Generated extension name taken",
        "'{0}' already exists, so no per-library {{l:{1}}} is generated; library XAML must set Domain= (decision 25)",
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
        "No name for {0} in {1}: a {2} has no path; it fills the hole at its position, so name it with {{sgt:Arg Name, ...}} or <sgt:Arg Name=\"...\">",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The name of an argument is the last segment of its binding path; a MultiBinding or PriorityBinding has none.");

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
        "The compiled binding with Source={{{0} ...}} names a path, which Avalonia resolves against System.Object and fails to compile; leave the path out (the extension binds Value), or add DataType=core:ILocalized with xmlns:core=\"using:Sundew.GetText\"",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Decision 20: {Binding Source={sgt:Localize ...}} without a path binds the live translation's Value. A compiled binding resolves a written path against the extension's return type, which is object. The sgt namespace maps only the extensions' assembly, so the core's ILocalized, which every translation the extension returns implements, needs a prefix of its own.");

    /// <summary>SGT3016: a bound value on an sgt:Localize that is the Source of a binding.</summary>
    public static readonly DiagnosticDescriptor BoundValueOnLocalizedSource = new DiagnosticDescriptor(
        "SGT3016",
        "Bound value on a translation source",
        "{0} in {{Binding Source={{{1} ...}}}} is not bound, because the Source of a binding keeps no bindings of its own, so it shows nothing, or its NullText; set the property to {{{1} ...}} itself, which binds its values",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Decision 20: {Binding Source={sgt:Localize ...}} gives the binding a live translation. Constant arguments, a constant Value and a constant Count are formatted into it and follow the language; a bound one is not, because nothing binds it.");

    /// <summary>SGT3017: a translation source in a binding that writes back.</summary>
    public static readonly DiagnosticDescriptor WritingBindingOnLocalizedSource = new DiagnosticDescriptor(
        "SGT3017",
        "Translation source in a binding that writes back",
        "{{Binding Source={{{0} ...}}}} has Mode={1} after Source, which the extension cannot make one way, and a translation cannot be written back: {2}; leave Mode out or set Mode=OneWay",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Decision 20: a translation is read only, so a binding with Source={sgt:Localize ...} is one way. The extension makes a Default mode OneWay, and also a TwoWay or OneWayToSource mode written before Source; a mode written after Source is set when the extension has run.");

    /// <summary>SGT3018: a plural's NullText has braces, which it shows as written.</summary>
    public static readonly DiagnosticDescriptor BracesInNullText = new DiagnosticDescriptor(
        "SGT3018",
        "NullText with braces",
        "NullText '{0}' of {1} has braces, which it shows as written: a NullText is a plain text, translated but never formatted, because there is no count to show",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A plural shows its NullText while its count is not set, not bound yet, null or not a whole number. The NullText is looked up as a plain msgid with the plural's Domain and Context and is not formatted, so a hole such as {0} or {Count} would show raw and {{ would show doubled.");

    private static readonly Dictionary<string, DiagnosticDescriptor> ById = new[]
    {
        InvalidXaml, NameWithoutArgument, ArgumentNotInText, SameDerivedName, SameName, ArgumentWithoutName, InvalidMarkup, ApplicationExtensionInLibrary,
        PluralWithoutCount, ExtensionNameTaken, DifferentFormats, PythonFormat, StaticOnBindingProperty, MultiBindingWithoutName, ReflectionBindingUnderAot,
        PathOnLocalizedSource, BoundValueOnLocalizedSource, WritingBindingOnLocalizedSource, BracesInNullText,
    }.ToDictionary(x => x.Id);

    /// <summary>
    /// Gets a descriptor by its id.
    /// </summary>
    /// <param name="id">The id.</param>
    /// <returns>The descriptor.</returns>
    public static DiagnosticDescriptor Get(string id) => ById[id];
}
