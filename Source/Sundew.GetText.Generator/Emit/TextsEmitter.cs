// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TextsEmitter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Emit;

using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.Generator.Model;

/// <summary>
/// Emits the Texts class (decisions 2, 3 and 24) and its global using.
/// </summary>
internal static class TextsEmitter
{
    /// <summary>The hint name of the Texts class.</summary>
    public const string HintName = "Texts.g.cs";

    /// <summary>The hint name of the global using.</summary>
    public const string GlobalUsingHintName = "Texts.GlobalUsing.g.cs";

    /// <summary>The name of the generated class.</summary>
    public const string ClassName = "Texts";

    private const string Manager = CodeWriter.Core + "LocalizationManager";
    private const string Current = Manager + ".Current.";
    private const string LocalizedText = CodeWriter.Core + "LocalizedText";
    private const string LocalizedPlural = CodeWriter.Core + "LocalizedPlural";
    private const string LocalizeFormat = CodeWriter.Core + "LocalizeFormat";
    private const string LocalizableText = CodeWriter.Core + "LocalizableText";
    private const string DomainTexts = CodeWriter.Core + "DomainTexts";

    // Decision 3: the compiler passes the source text of the count, and the core replaces the holes written the same way. The all-string
    // overloads take it too, unused, so that an interpolated singular with a constant plural stays ambiguous (CS0121) instead of binding
    // LN(string, string, long) with the singular formatted into the msgid. The attribute argument is a literal: nameof of a parameter in its
    // own attribute needs C# 11.
    private const string CountExpression = ", [global::System.Runtime.CompilerServices.CallerArgumentExpression(\"count\")] string? countExpression = null";

    private const string BothInterpolated = " Write both forms interpolated, <c>LN($\"{n} file\", $\"{n} files\", n)</c>: an interpolated singular with a constant plural does not compile.";

    /// <summary>
    /// Emits the Texts class.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <returns>The source text.</returns>
    public static string Emit(ProjectModel project)
    {
        var writer = new CodeWriter();
        writer.OpenNamespace(project.Namespace);
        writer.Line("/// <summary>Localization shorthand for this assembly's catalog domain.</summary>");
        writer.Line(CodeWriter.GeneratedCodeAttribute);
        writer.Line("internal static partial class " + ClassName);
        writer.Open();
        writer.Line("/// <summary>The catalog domain of this assembly.</summary>");
        writer.Line("public const string Domain = " + SymbolDisplay.FormatLiteral(project.Domain, true) + ";");
        writer.Line();
        Member(writer, "Translates a text, live: the result follows the current localization manager's language.", LocalizedText, "L(string text)", "Text(Domain, text)");
        Member(writer, "Translates an interpolated text, live; it is formatted with the holes as arguments.", LocalizedText, "L(" + LocalizeFormat + " text)", "Text(Domain, text)");
        Member(writer, "Translates a text marked with <c>Localizable(...)</c>, live, in the domain it was marked in.", LocalizedText, "L(" + LocalizableText + " text)", "Text(text)");
        Member(writer, "Translates a text in a context (msgctxt), live.", LocalizedText, "LC(string context, string text)", "Particular(Domain, context, text)");
        Member(writer, "Translates an interpolated text in a context (msgctxt), live.", LocalizedText, "LC(string context, " + LocalizeFormat + " text)", "Particular(Domain, context, text)");
        Member(writer, "Translates a plural, live; it is formatted with the count.", LocalizedPlural, "LN(string text, string pluralText, long count" + CountExpression + ")", "Plural(Domain, text, pluralText, count, countExpression)");
        Member(writer, "Translates an interpolated plural, live; every form is formatted with the plural's holes, and the holes written like the count follow Count." + BothInterpolated, LocalizedPlural, "LN(" + LocalizeFormat + " text, " + LocalizeFormat + " pluralText, long count" + CountExpression + ")", "Plural(Domain, text, pluralText, count, countExpression)");
        Member(writer, "Translates a plural with a constant singular and an interpolated plural, live; every form is formatted with the plural's holes, and the holes written like the count follow Count.", LocalizedPlural, "LN(string text, " + LocalizeFormat + " pluralText, long count" + CountExpression + ")", "Plural(Domain, text, pluralText, count, countExpression)");
        Member(writer, "Translates a plural in a context (msgctxt), live; it is formatted with the count.", LocalizedPlural, "LNC(string context, string text, string pluralText, long count" + CountExpression + ")", "ParticularPlural(Domain, context, text, pluralText, count, countExpression)");
        Member(writer, "Translates an interpolated plural in a context (msgctxt), live; every form is formatted with the plural's holes, and the holes written like the count follow Count." + BothInterpolated, LocalizedPlural, "LNC(string context, " + LocalizeFormat + " text, " + LocalizeFormat + " pluralText, long count" + CountExpression + ")", "ParticularPlural(Domain, context, text, pluralText, count, countExpression)");
        Member(writer, "Translates a plural in a context (msgctxt) with a constant singular and an interpolated plural, live; the holes written like the count follow Count.", LocalizedPlural, "LNC(string context, string text, " + LocalizeFormat + " pluralText, long count" + CountExpression + ")", "ParticularPlural(Domain, context, text, pluralText, count, countExpression)");
        writer.Line("/// <summary>Marks a text for extraction without translating it (gettext's N_); translate it later with <c>L(...)</c>.</summary>");
        writer.Line("public static " + LocalizableText + " Localizable(string text) => new " + LocalizableText + "(Domain, null, text);");
        writer.Line();
        writer.Line("/// <summary>Marks a text in a context (msgctxt) for extraction without translating it; translate it later with <c>L(...)</c>.</summary>");
        writer.Line("public static " + LocalizableText + " Localizable(string context, string text) => new " + LocalizableText + "(Domain, context, text);");
        writer.Line();
        writer.Line("/// <summary>Gets the shorthand of this assembly's domain for an explicit localization manager: <c>For(manager).L(\"Open\")</c>.</summary>");
        writer.Line("public static " + DomainTexts + " For(" + Manager + " manager) => new " + DomainTexts + "(manager, Domain);");
        writer.Line();
        writer.Line("/// <summary>Registers the catalogs embedded in this assembly under its domain.</summary>");
        writer.Line("[global::System.Runtime.CompilerServices.ModuleInitializer]");
        writer.Line("internal static void RegisterCatalogs() => " + Manager + ".RegisterCatalogs(Domain, new " + CodeWriter.Core + "EmbeddedCatalogSource(typeof(" + ClassName + ").Assembly));");
        writer.Close();
        writer.CloseNamespace(project.Namespace);
        return writer.ToString();
    }

    /// <summary>
    /// Emits the global using static of the Texts class.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <returns>The source text.</returns>
    public static string EmitGlobalUsing(ProjectModel project)
    {
        return new CodeWriter().Line("global using static " + CodeWriter.Qualify(project.Namespace, ClassName) + ";").ToString();
    }

    private static void Member(CodeWriter writer, string summary, string returnType, string signature, string call)
    {
        writer.Line("/// <summary>" + summary + "</summary>");
        writer.Line("public static " + returnType + " " + signature + " => " + Current + call + ";");
        writer.Line();
    }
}
