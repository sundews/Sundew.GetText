// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralRulesEmitter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Emit;

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.Generator.Model;

/// <summary>
/// Emits one C# method per plural formula of the project's .po files that is not built in, and their registration (decision 14).
/// </summary>
internal static class PluralRulesEmitter
{
    /// <summary>The hint name.</summary>
    public const string HintName = "PluralRules.g.cs";

    /// <summary>The name of the generated class.</summary>
    public const string ClassName = "GeneratedPluralRules";

    /// <summary>
    /// Emits the class.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <param name="formulas">The distinct formulas that are not built in, each with a C# expression.</param>
    /// <returns>The source text.</returns>
    public static string Emit(ProjectModel project, IReadOnlyList<PluralFormulaModel> formulas)
    {
        var writer = new CodeWriter();
        writer.OpenNamespace(project.Namespace);
        writer.Line("/// <summary>The plural formulas of this project's .po files that Sundew.GetText does not have built in.</summary>");
        writer.Line(CodeWriter.GeneratedCodeAttribute);
        writer.Line("internal static class " + ClassName);
        writer.Open();
        writer.Line("/// <summary>Registers the formulas.</summary>");
        writer.Line("[global::System.Runtime.CompilerServices.ModuleInitializer]");
        writer.Line("internal static void Register()");
        writer.Open();
        for (var i = 0; i < formulas.Count; i++)
        {
            writer.Line(CodeWriter.Core + "Plural.PluralRules.Register(" + SymbolDisplay.FormatLiteral(formulas[i].Canonical!, true) + ", " + RuleName(i) + ");");
        }

        writer.Close();
        for (var i = 0; i < formulas.Count; i++)
        {
            writer.Line();
            writer.Line("/// <summary><c>" + Escape(formulas[i].Canonical!) + "</c>.</summary>");
            writer.Line("private static int " + RuleName(i) + "(long number)");
            writer.Open();
            writer.Line("ulong n = unchecked((ulong)number);");
            writer.Line("return ToIndex(unchecked(" + formulas[i].Expression + "));");
            writer.Close();
        }

        writer.Line();
        writer.Line("private static int ToIndex(ulong value) => value > int.MaxValue ? -1 : (int)value;");
        if (formulas.Any(x => x.Expression!.Contains(PluralFormulaCSharpEmitter.DivideName + "(")))
        {
            writer.Line();
            writer.Line("private static ulong " + PluralFormulaCSharpEmitter.DivideName + "(ulong dividend, ulong divisor) => divisor == 0UL ? 0UL : dividend / divisor;");
        }

        if (formulas.Any(x => x.Expression!.Contains(PluralFormulaCSharpEmitter.RemainderName + "(")))
        {
            writer.Line();
            writer.Line("private static ulong " + PluralFormulaCSharpEmitter.RemainderName + "(ulong dividend, ulong divisor) => divisor == 0UL ? 0UL : dividend % divisor;");
        }

        writer.Close();
        writer.CloseNamespace(project.Namespace);
        return writer.ToString();
    }

    private static string RuleName(int index) => "Rule" + index.ToString(CultureInfo.InvariantCulture);

    private static string Escape(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}
