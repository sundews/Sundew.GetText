// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Diagnostics.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

/// <summary>
/// The diagnostics of the Sundew.GetText analyzer (SGT0xxx) and generator (SGT1xxx).
/// </summary>
internal static class Diagnostics
{
    /// <summary>The category of every Sundew.GetText diagnostic.</summary>
    public const string Category = "Sundew.GetText";

    /// <summary>SGT0001: a text argument of a localization method is not a constant string or an interpolated string written in the call.</summary>
    public static readonly DiagnosticDescriptor NonConstantText = new DiagnosticDescriptor(
        "SGT0001",
        "Localized text is not a constant",
        "'{0}' of '{1}' is not a constant string or an interpolated string written in the call: it cannot be extracted, and its msgid may differ at run time",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The texts passed to L, LC, LN, LNC and Localizable are the msgids an extractor writes to the catalog template, so they must be visible in the source. An interpolated string added to a string ($\"...\" + x, x + $\"...\") or chosen by a conditional (c ? $\"...\" : $\"...\") is a string built at run time, not an interpolated text with named holes. A method of your own that passes its parameters on to one of these is declared in the project with <SundewGetTextAlias Include=\"Tr\" As=\"L\" />: then its calls are checked instead of its body.");

    /// <summary>SGT0002: a localization method used as a method group.</summary>
    public static readonly DiagnosticDescriptor MethodGroup = new DiagnosticDescriptor(
        "SGT0002",
        "Localization method used as a method group",
        "'{0}' is used as a method group: its texts cannot be extracted; call it with a constant text instead",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A method group or delegate hides the texts it is called with from the extractor.");

    /// <summary>SGT0003: a plural text is not a valid composite format for the arguments it is formatted with.</summary>
    public static readonly DiagnosticDescriptor PluralPlaceholders = new DiagnosticDescriptor(
        "SGT0003",
        "Plural text does not fit its arguments",
        "'{0}' \"{1}\" is always formatted with {2} argument(s): {3}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Plurals are always formatted: with the arguments of the plural's interpolation holes, or with the count when the plural has none. A constant singular of an interpolated plural may name the plural's arguments, such as {n}, or number them, such as {0}, as the runtime converts it. A text that cannot be formatted is shown as written, so users see its placeholders. Not reported when the text may be right as it is: when its braces come from an interpolated string (SGT0010), when the values of the plural are not known, and when the result, or a wrapper method declared as an alias, may format the text with values of its own.");

    /// <summary>SGT0004: no hole of the plural is written like the count.</summary>
    public static readonly DiagnosticDescriptor CountNotAnArgument = new DiagnosticDescriptor(
        "SGT0004",
        "Count is not written like any hole of the plural",
        "'{0}' {1}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A translation can only show the values the plural is formatted with, and setting Count replaces the holes written like the count: a name path with the count's name, ignoring this., base., !, ?. against ., parentheses, whitespace, the @ of a verbatim identifier and a cast to an integral type, or else the same text, ignoring whitespace, parentheses around the whole expression, a cast to an integral type and the @. Only the first 64 arguments (distinct holes) follow Count: a count written like a later argument is shown, but setting Count does not change it. A hole with the count's name that binds another value, such as this.n and a parameter n that shadows the field, is reported too: the form follows the count while the text shows the hole's value. Only the count text the compiler fills in is checked: one written in the call is an error (SGT0011), and one passed on from a [CallerArgumentExpression] parameter of the calling method is known only at run time.");

    /// <summary>SGT0005: the singular has a hole that is not an argument of the plural.</summary>
    public static readonly DiagnosticDescriptor SingularArguments = new DiagnosticDescriptor(
        "SGT0005",
        "Singular has a value the plural lacks",
        "The singular has {0}, which the plural [{1}] does not have with the same name (or expression), cast, alignment and format; write every value of the singular in the plural too",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The holes of a plural form one argument list, the plural's first (msgid_plural's names come first), and every plural form is formatted with it. A hole of the singular is the same argument as a hole of the plural when both are name paths with the same name and the same cast to an integral type (or none), such as {this.n} and {n}, or when an expression that is no name path is written alike, ignoring whitespace, parentheses around the whole expression and the @ of a verbatim identifier (a cast counts); either way with the same alignment and format. The singular may use the plural's arguments in any order, but a value only in the singular is missing from the plural forms, which translators write from the plural.");

    /// <summary>SGT0006: a static field or auto-property holds a live translation.</summary>
    public static readonly DiagnosticDescriptor StaticLiveTranslation = new DiagnosticDescriptor(
        "SGT0006",
        "Static live translation",
        "Static '{0}' holds a live translation: it belongs to the localization manager of whichever scope first initializes '{1}'; use Localizable(...) and call L(...) where it is shown",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A live translation captures the localization manager that is current when it is created.");

    /// <summary>SGT0007: a using static directive imports another assembly's generated Texts.</summary>
    public static readonly DiagnosticDescriptor ForeignTexts = new DiagnosticDescriptor(
        "SGT0007",
        "Using static of another assembly's Texts",
        "'using static {0}' imports the localization domain '{1}' of another assembly; call {0}.L(...) explicitly instead",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Inside a namespace the imported L silently wins over the project's own global import, so texts are looked up in the wrong catalog.");

    /// <summary>SGT0008: a hole of an interpolated msgid is not a name path, so it is named by its argument index.</summary>
    public static readonly DiagnosticDescriptor UnnamedHole = new DiagnosticDescriptor(
        "SGT0008",
        "Hole has no name",
        "The hole {0} is not a name path, so translators see it as {{{1}}} in the msgid \"{2}\"; {3}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A hole of L, LC, LN and LNC is named by its expression when it is a name path: identifiers joined by . or ?., such as {done}, {files.Count} or {this.total}. Any other expression, such as a call, an operator, element access or a literal, is named by its argument index, which tells translators nothing. Such an expression may have another value each time, so each of its holes is an argument of its own, except that a hole of a plural's singular text may be one written alike in the plural text.");

    /// <summary>
    /// SGT0009: the name of a hole is taken by an earlier hole with another cast, alignment or format, so it is named by its argument index;
    /// or the hole has an earlier hole's name, and so is its argument, but binds another value.
    /// </summary>
    public static readonly DiagnosticDescriptor HoleNameTaken = new DiagnosticDescriptor(
        "SGT0009",
        "Hole name is taken",
        "The hole {0} {1} in the msgid \"{2}\"; {3}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Holes with the same name are one argument when they have the same cast to an integral type (or none), alignment and format, however the name path is written: {total}, {this.total}, {total!} and {(total)} are one argument, and so are {a?.B} and {a.B}. The argument shows the first hole's value. A later hole whose name an earlier hole has with another cast, such as {ratio} and {(int)ratio}, whose values may differ, or with another alignment or format, such as {size} and {size:N1}, is named by its argument index. The runtime sees only the texts, so the analyzer also reports holes joined by name that bind different values: this.n and a local or parameter n that shadows the field, or base.Name and the override Name.");

    /// <summary>SGT0010: a constant interpolated string binds the string overload, so its msgid is the constant's value.</summary>
    public static readonly DiagnosticDescriptor ConstantInterpolation = new DiagnosticDescriptor(
        "SGT0010",
        "Constant interpolated text",
        "'{0}' of '{1}' is a constant interpolated string, which binds the string overload: its msgid is the constant \"{2}\", not a text with named holes; write it as a plain string, or interpolate a value that is not a constant",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "An interpolated string whose holes are all constants is a constant string, so the compiler passes its value: the msgid is that value, the holes are not named and nothing is formatted at run time.");

    /// <summary>SGT0011: a call writes the count's source text, which the compiler fills in through [CallerArgumentExpression].</summary>
    public static readonly DiagnosticDescriptor WrittenCountText = new DiagnosticDescriptor(
        "SGT0011",
        "The count text is filled in by the compiler",
        "'{0}' of '{1}' is filled in by the compiler with the source text of the count; {2}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The countExpression parameter of LN, LNC, Plural and ParticularPlural is [CallerArgumentExpression(\"count\")]: the compiler passes the source text of the count argument, and the holes written like it are the ones LocalizedPlural.Count replaces. A text written in the call, null included, names other holes or none, and the runtime cannot tell it from the compiler's, so it is an error, and so is a delegate made from these methods, since every call through it writes the text. A method of your own that takes the texts and the count as parameters may take a [CallerArgumentExpression] parameter for the count and pass all three on unchanged: the compiler fills that parameter in with the count text of the method's caller, whose texts are the ones passed on. Passing it on is reported when the texts are written in the call (their holes are not the caller's), when it is not filled in with the text of the count passed on, when the compiler does not fill it in (a lambda's parameter, an attribute only on the implementing part of a partial method, a name that is not another parameter) and when the method assigns it.");

    /// <summary>SGT0012: a call of an alias binds to the wrapper method of another project, which looks the text up in that project's domain.</summary>
    public static readonly DiagnosticDescriptor WrapperOfAnotherProject = new DiagnosticDescriptor(
        "SGT0012",
        "Wrapper method of another project",
        "'{0}' is a method of '{1}' and looks its texts up in that project's catalog '{2}', while sgx puts the texts of this call into the catalog of this project; {3}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A wrapper such as static LocalizedText Tr(string text) => L(text) uses the domain of the project it is compiled in. sgx puts the texts of its calls into the catalog of the project that calls it, so with a wrapper of a shared library they are never translated. With Generate=\"true\" on the SundewGetTextAlias item, each project gets a wrapper of its own in its generated Texts class, with the overloads of the shorthand; a call with other arguments needs a wrapper that the project writes itself. Reported only for a static method that is declared as an alias in this project, takes nothing but its texts and values that cannot name a domain, and belongs to an assembly with a domain of its own that this project does not register catalogs for. When the application registers its catalogs for that domain in another way, or the text is one of that project's, switch the warning off, with NoWarn or #pragma warning disable SGT0012.");

    /// <summary>SGT0013: a value converter returns a string that is translated already.</summary>
    public static readonly DiagnosticDescriptor TranslatedByConverter = new DiagnosticDescriptor(
        "SGT0013",
        "Converter returns a translated string",
        "The converter '{0}' returns a string that is translated already, so in a plain binding, such as {{Binding Status, Converter=...}}, it stays in the old language after a language change; return Localizable(...), or the live text itself, as an object instead of a string, and use the converter as the Converter of {{sgt:Localize}}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A binding calls its converter only when the bound value changes, not when the language does, so a string that the converter translated stays as it is. {sgt:Localize} with a Converter translates what the converter returns, a Localizable(...) or a live text such as the LocalizedText of L(...), and follows the language. Reported for the Convert method of an IValueConverter of Avalonia, WPF or WinUI and for the function of Avalonia's FuncValueConverter, when the returned value is the Text of a live text, the live text as a string, a GetString method of the localization manager or an alias that returns a string. A live text also becomes a string where the result is one, as in a FuncValueConverter<TIn, string> or in a conditional with a string: use FuncValueConverter<TIn, object>, or cast it to object. Strings put together from a translation, helper methods, variables, multi-value converters and a Convert method inherited from a class that is no converter itself are not checked. When the converter is used only in {sgt:Localize}, or the language never changes, switch the warning off, with NoWarn or #pragma warning disable SGT0013.");

    /// <summary>SGT1001: the project declares a non-partial Texts.</summary>
    public static readonly DiagnosticDescriptor TextsNotPartial = new DiagnosticDescriptor(
        "SGT1001",
        "Texts is not partial",
        "'{0}' is declared without 'partial', so Sundew.GetText generates no Texts class for this assembly; make it 'internal static partial class Texts' or rename it",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>SGT1002: the localization domain is null, empty or whitespace.</summary>
    public static readonly DiagnosticDescriptor InvalidDomain = new DiagnosticDescriptor(
        "SGT1002",
        "Invalid localization domain",
        "The localization domain must not be null, empty or whitespace",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>SGT1003: the language version is below C# 10, which Sundew.GetText requires.</summary>
    public static readonly DiagnosticDescriptor RequiresCSharp10 = new DiagnosticDescriptor(
        "SGT1003",
        "Sundew.GetText requires C# 10 or later",
        "Sundew.GetText requires C# 10 or later, but the project uses C# {0}; set LangVersion to 10 or later. Nothing is generated for this project: no Texts, enum texts, plural formulas or catalog registration.",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The generated shorthand relies on interpolated string handlers, global usings and [CallerArgumentExpression], which C# 10 introduced.");

    /// <summary>SGT1004: a referenced assembly registers catalogs, but this assembly cannot name a type of it to run its module initializer.</summary>
    public static readonly DiagnosticDescriptor ReferencedCatalogsWithoutType = new DiagnosticDescriptor(
        "SGT1004",
        "The catalogs of a referenced assembly are registered late",
        "'{0}' registers catalogs, but this assembly cannot name a public type of it, so its catalogs are registered only when its own code first runs",
        Category,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: "The module initializer of an assembly that uses Sundew.GetText runs the module initializers of the referenced assemblies that register catalogs, so that a lookup in their domains is translated before their own code runs. It names each such assembly by a public, non-generic type that is not obsolete or experimental and whose name no other assembly uses. A referenced assembly with no such type, or one referenced only through an extern alias, is left to register its catalogs when its own code first runs.");

    /// <summary>SGT1005: a SundewGetTextAlias with Generate gives no method.</summary>
    public static readonly DiagnosticDescriptor AliasNotGenerated = new DiagnosticDescriptor(
        "SGT1005",
        "Wrapper method is not generated",
        "No method is generated for a SundewGetTextAlias item: {0}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "<SundewGetTextAlias Include=\"Tr\" As=\"L\" Generate=\"true\" /> generates the method Tr with the overloads of L into the project's Texts class. That needs a generated Texts class, L, LC, LN or LNC on one side of the item, and on the other a method name that Texts does not have yet: a method that the project writes in its own part of Texts may have the name when its parameters differ. The names _ and nameof are refused while the global using of Texts is on, because every discard or nameof of the project would then be the method.");

    /// <summary>SGT1101: a localized enum is nested in a generic type.</summary>
    public static readonly DiagnosticDescriptor EnumInGenericType = new DiagnosticDescriptor(
        "SGT1101",
        "Localized enum in a generic type",
        "'{0}' is nested in a generic type, so its texts are not generated; the member names are used at run time",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>SGT1102: [Localized] on a member of an enum without [LocalizedEnum].</summary>
    public static readonly DiagnosticDescriptor LocalizedWithoutLocalizedEnum = new DiagnosticDescriptor(
        "SGT1102",
        "[Localized] without [LocalizedEnum]",
        "'{0}' has [Localized], but its enum '{1}' has no [LocalizedEnum], so the text is not used",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>SGT1103: members with the same value carry different texts.</summary>
    public static readonly DiagnosticDescriptor ConflictingTexts = new DiagnosticDescriptor(
        "SGT1103",
        "Members with the same value have different texts",
        "'{0}' has the same value as '{1}' but a different [Localized] text; the text of '{1}' is used",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>SGT1104: a localized enum is not accessible from the rest of its assembly.</summary>
    public static readonly DiagnosticDescriptor EnumNotAccessible = new DiagnosticDescriptor(
        "SGT1104",
        "Localized enum is not accessible",
        "'{0}' is private or protected, so its texts are not generated; the member names are used at run time",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>SGT1201: a .po file has no Plural-Forms header.</summary>
    public static readonly DiagnosticDescriptor NoPluralForms = new DiagnosticDescriptor(
        "SGT1201",
        "No Plural-Forms header",
        "'{0}' has no Plural-Forms header: {1}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>SGT1202: a plural formula cannot be parsed.</summary>
    public static readonly DiagnosticDescriptor InvalidPluralFormula = new DiagnosticDescriptor(
        "SGT1202",
        "Plural formula cannot be parsed",
        "The plural formula '{1}' in '{0}' cannot be parsed: {2}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>SGT1203: nplurals is missing or not a positive integer.</summary>
    public static readonly DiagnosticDescriptor InvalidNPlurals = new DiagnosticDescriptor(
        "SGT1203",
        "Invalid nplurals",
        "The Plural-Forms header in '{0}' has no nplurals, or it is not a positive integer",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly Dictionary<string, DiagnosticDescriptor> ById = new[]
    {
        NonConstantText,
        MethodGroup,
        PluralPlaceholders,
        CountNotAnArgument,
        SingularArguments,
        StaticLiveTranslation,
        ForeignTexts,
        UnnamedHole,
        HoleNameTaken,
        ConstantInterpolation,
        WrittenCountText,
        WrapperOfAnotherProject,
        TextsNotPartial,
        InvalidDomain,
        RequiresCSharp10,
        ReferencedCatalogsWithoutType,
        AliasNotGenerated,
        EnumInGenericType,
        LocalizedWithoutLocalizedEnum,
        ConflictingTexts,
        EnumNotAccessible,
        NoPluralForms,
        InvalidPluralFormula,
        InvalidNPlurals,
    }.ToDictionary(x => x.Id, StringComparer.Ordinal);

    /// <summary>
    /// Gets a descriptor by its id.
    /// </summary>
    /// <param name="id">The id.</param>
    /// <returns>The descriptor.</returns>
    public static DiagnosticDescriptor Get(string id) => ById[id];
}
