// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TextsEmitter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Emit;

using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.Generator.Analysis;
using Sundew.GetText.Generator.Model;

/// <summary>
/// Emits the Texts class and its global using.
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

    // The compiler passes the source text of the count, and the core replaces the holes written the same way. The all-string
    // overloads take it too, unused, so that an interpolated singular with a constant plural stays ambiguous (CS0121) instead of binding
    // LN(string, string, long) with the singular formatted into the msgid. The attribute argument is a literal: nameof of a parameter in its
    // own attribute needs C# 11.
    private const string CountExpression = ", [global::System.Runtime.CompilerServices.CallerArgumentExpression(\"count\")] string? countExpression = null";

    private const string FollowsCurrent = ", live: the result follows the language of the manager that is <see cref=\"global::Sundew.GetText.LocalizationManager.Current\"/> when it is called";

    private const string FollowCount = "the holes written like the count follow <see cref=\"global::Sundew.GetText.LocalizedPlural.Count\"/>";

    private const string ContextParameter = "<param name=\"context\">The context (msgctxt).</param>";

    private const string TextParameter = "<param name=\"text\">The singular text (msgid).</param>";

    private const string InterpolatedTextParameter = "<param name=\"text\">The interpolated singular text.</param>";

    private const string PluralTextParameter = "<param name=\"pluralText\">The plural text (msgid_plural).</param>";

    private const string InterpolatedPluralTextParameter = "<param name=\"pluralText\">The interpolated plural text.</param>";

    private const string CountParameter = "<param name=\"count\">The number that selects the form.</param>";

    private const string CountExpressionParameter = "<param name=\"countExpression\">Filled in by the compiler with the source text of the count. Leave it out: an argument written for it is reported as error SGT0011.</param>";

    /// <summary>
    /// Emits the Texts class.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <returns>The source text.</returns>
    public static string Emit(ProjectModel project)
    {
        var writer = new CodeWriter();

        // Tells the assemblies that reference this one that its module initializer registers catalogs, so theirs can run it (ReferencedCatalogsEmitter).
        writer.Line("[assembly: global::System.Reflection.AssemblyMetadata(" + SymbolDisplay.FormatLiteral(ReferencedCatalogReader.MarkerKey, true) + ", " + SymbolDisplay.FormatLiteral(project.Domain, true) + ")]");
        writer.Line();
        writer.OpenNamespace(project.Namespace);
        writer.Line("/// <summary>Localization shorthand for this assembly's catalog domain.</summary>");
        writer.Line(CodeWriter.GeneratedCodeAttribute);
        writer.Line("internal static partial class " + ClassName);
        writer.Open();
        writer.Line("/// <summary>The catalog domain of this assembly.</summary>");
        writer.Line("public const string Domain = " + SymbolDisplay.FormatLiteral(project.Domain, true) + ";");
        writer.Line();
        foreach (var kind in new[] { AliasKind.L, AliasKind.LC, AliasKind.LN, AliasKind.LNC })
        {
            EmitShorthand(writer, kind, kind.ToString());
        }

        foreach (var alias in project.Aliases)
        {
            EmitShorthand(writer, alias.Kind, alias.Name);
        }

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

    // The overloads of L, LC, LN or LNC under their own name, or under the name of an alias, which so looks up what the shorthand looks up.
    // GeneratedAliasReader compares their parameters with the methods the project writes itself.
    private static void EmitShorthand(CodeWriter writer, AliasKind kind, string name)
    {
        switch (kind)
        {
            case AliasKind.L:
                Member(writer, "Translates a text" + FollowsCurrent + ".", LocalizedText, name + "(string text)", "Text(Domain, text)");
                Member(writer, "Translates an interpolated text" + FollowsCurrent + "; it is formatted with the holes as arguments.", LocalizedText, name + "(" + LocalizeFormat + " text)", "Text(Domain, text)");
                Member(writer, "Translates a text marked with <c>Localizable(...)</c> in the domain it was marked in" + FollowsCurrent + ".", LocalizedText, name + "(" + LocalizableText + " text)", "Text(text)");
                break;
            case AliasKind.LC:
                Member(writer, "Translates a text in a context (msgctxt)" + FollowsCurrent + ".", LocalizedText, name + "(string context, string text)", "Particular(Domain, context, text)");
                Member(writer, "Translates an interpolated text in a context (msgctxt)" + FollowsCurrent + ".", LocalizedText, name + "(string context, " + LocalizeFormat + " text)", "Particular(Domain, context, text)");
                break;
            case AliasKind.LN:
                Member(writer, "Translates a plural" + FollowsCurrent + "; it is formatted with the count.", LocalizedPlural, name + "(string text, string pluralText, long count" + CountExpression + ")", "Plural(Domain, text, pluralText, count, countExpression)", TextParameter, PluralTextParameter, CountParameter, CountExpressionParameter);
                Member(writer, "Translates an interpolated plural" + FollowsCurrent + "; every form is formatted with the plural's holes, and " + FollowCount + "." + GetBothInterpolated(name, string.Empty), LocalizedPlural, name + "(" + LocalizeFormat + " text, " + LocalizeFormat + " pluralText, long count" + CountExpression + ")", "Plural(Domain, text, pluralText, count, countExpression)", InterpolatedTextParameter, InterpolatedPluralTextParameter, CountParameter, CountExpressionParameter);
                Member(writer, "Translates a plural with a constant singular and an interpolated plural" + FollowsCurrent + "; every form is formatted with the plural's holes, and " + FollowCount + ".", LocalizedPlural, name + "(string text, " + LocalizeFormat + " pluralText, long count" + CountExpression + ")", "Plural(Domain, text, pluralText, count, countExpression)", TextParameter, InterpolatedPluralTextParameter, CountParameter, CountExpressionParameter);
                break;
            default:
                Member(writer, "Translates a plural in a context (msgctxt)" + FollowsCurrent + "; it is formatted with the count.", LocalizedPlural, name + "(string context, string text, string pluralText, long count" + CountExpression + ")", "ParticularPlural(Domain, context, text, pluralText, count, countExpression)", ContextParameter, TextParameter, PluralTextParameter, CountParameter, CountExpressionParameter);
                Member(writer, "Translates an interpolated plural in a context (msgctxt)" + FollowsCurrent + "; every form is formatted with the plural's holes, and " + FollowCount + "." + GetBothInterpolated(name, "\"Files\", "), LocalizedPlural, name + "(string context, " + LocalizeFormat + " text, " + LocalizeFormat + " pluralText, long count" + CountExpression + ")", "ParticularPlural(Domain, context, text, pluralText, count, countExpression)", ContextParameter, InterpolatedTextParameter, InterpolatedPluralTextParameter, CountParameter, CountExpressionParameter);
                Member(writer, "Translates a plural in a context (msgctxt) with a constant singular and an interpolated plural" + FollowsCurrent + "; " + FollowCount + ".", LocalizedPlural, name + "(string context, string text, " + LocalizeFormat + " pluralText, long count" + CountExpression + ")", "ParticularPlural(Domain, context, text, pluralText, count, countExpression)", ContextParameter, TextParameter, InterpolatedPluralTextParameter, CountParameter, CountExpressionParameter);
                break;
        }
    }

    private static string GetBothInterpolated(string name, string context)
    {
        return " Write both forms interpolated, <c>" + name + "(" + context + "$\"{n} file\", $\"{n} files\", n)</c>: an interpolated singular with a constant plural does not compile.";
    }

    private static void Member(CodeWriter writer, string summary, string returnType, string signature, string call, params string[] parameters)
    {
        writer.Line("/// <summary>" + summary + "</summary>");
        foreach (var parameter in parameters)
        {
            writer.Line("/// " + parameter);
        }

        writer.Line("public static " + returnType + " " + signature + " => " + Current + call + ";");
        writer.Line();
    }
}
