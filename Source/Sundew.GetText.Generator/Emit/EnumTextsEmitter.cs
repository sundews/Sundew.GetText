// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EnumTextsEmitter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Emit;

using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.Generator.Model;

/// <summary>
/// Emits the registration of the [LocalizedEnum] enums of an assembly in <c>Sundew.GetText.EnumTexts</c> (decisions 1 and 22).
/// </summary>
internal static class EnumTextsEmitter
{
    /// <summary>The hint name.</summary>
    public const string HintName = "LocalizedEnumTexts.g.cs";

    /// <summary>The name of the generated class.</summary>
    public const string ClassName = "LocalizedEnumTexts";

    private const string LocalizableText = CodeWriter.Core + "LocalizableText";

    /// <summary>
    /// Emits the registration class.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <param name="enums">The enums to register; none is skipped.</param>
    /// <returns>The source text.</returns>
    public static string Emit(ProjectModel project, IReadOnlyList<EnumModel> enums)
    {
        var domain = SymbolDisplay.FormatLiteral(project.Domain, true);
        var writer = new CodeWriter();
        writer.OpenNamespace(project.Namespace);
        writer.Line("/// <summary>Registers the texts of this assembly's [LocalizedEnum] enums.</summary>");
        writer.Line(CodeWriter.GeneratedCodeAttribute);
        writer.Line("internal static class " + ClassName);
        writer.Open();
        writer.Line("/// <summary>Registers the texts.</summary>");
        writer.Line("[global::System.Runtime.CompilerServices.ModuleInitializer]");
        writer.Line("internal static void Register()");
        writer.Open();
        foreach (var model in enums)
        {
            var context = SymbolDisplay.FormatLiteral(model.Context, true);
            writer.Line(CodeWriter.Core + "EnumTexts.Register<" + model.FullyQualifiedName + ">(value => value switch");
            writer.Open();
            foreach (var member in model.Members)
            {
                writer.Line(member.Member + " => new " + LocalizableText + "(" + domain + ", " + context + ", " + SymbolDisplay.FormatLiteral(member.Text, true) + "),");
            }

            writer.Line("_ => new " + LocalizableText + "(" + domain + ", " + context + ", value.ToString()),");
            writer.Close(");");
        }

        writer.Close();
        writer.Close();
        writer.CloseNamespace(project.Namespace);
        return writer.ToString();
    }
}
