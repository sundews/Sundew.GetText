// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ReferencedCatalogsEmitter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Emit;

using System.Globalization;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.Generator.Model;

/// <summary>
/// Emits the module initializer that runs the module initializers of the referenced assemblies that register catalogs.
/// </summary>
/// <remarks>
/// Under the JIT, a module initializer runs only when code of its assembly first runs, so a lookup in a library's domain, such as
/// <c>manager.GetString("Library", "Open")</c>, would be untranslated until then. Each type is named in a method of its own that is not
/// inlined: a referenced assembly that is missing at run time then fails that method alone, and the failure is traced, not thrown.
/// </remarks>
internal static class ReferencedCatalogsEmitter
{
    /// <summary>The hint name.</summary>
    public const string HintName = "ReferencedCatalogs.g.cs";

    /// <summary>The namespace of the generated class, which keeps it apart from the project's own types.</summary>
    public const string Namespace = "Sundew.GetText.Generated";

    /// <summary>The name of the generated class.</summary>
    public const string ClassName = "ReferencedCatalogs";

    private const string RuntimeHelpers = "global::System.Runtime.CompilerServices.RuntimeHelpers";

    /// <summary>
    /// Emits the class.
    /// </summary>
    /// <param name="project">The project; its referenced catalogs are not empty.</param>
    /// <returns>The source text.</returns>
    public static string Emit(ProjectModel project)
    {
        var writer = new CodeWriter();
        writer.OpenNamespace(Namespace);
        writer.Line("/// <summary>Registers the catalogs of the referenced assemblies before their own code runs.</summary>");
        writer.Line(CodeWriter.GeneratedCodeAttribute);
        writer.Line("internal static class " + ClassName);
        writer.Open();
        writer.Line("/// <summary>Runs the module initializers of the referenced assemblies that register catalogs.</summary>");
        writer.Line("[global::System.Runtime.CompilerServices.ModuleInitializer]");
        writer.Line("internal static void Register()");
        writer.Open();
        for (var index = 0; index < project.ReferencedCatalogs.Count; index++)
        {
            var failed = SymbolDisplay.FormatLiteral("Sundew.GetText: the module initializer of " + project.ReferencedCatalogs[index].AssemblyName + ", which registers its catalogs, failed: ", true);
            writer.Line("try");
            writer.Open();
            writer.Line(MethodName(index) + "();");
            writer.Close();
            writer.Line("catch (global::System.Exception exception)");
            writer.Open();
            writer.Line("global::System.Diagnostics.Trace.TraceError(" + failed + " + exception);");
            writer.Close();
            if (index != project.ReferencedCatalogs.Count - 1)
            {
                writer.Line();
            }
        }

        writer.Close();
        for (var index = 0; index < project.ReferencedCatalogs.Count; index++)
        {
            var referencedCatalog = project.ReferencedCatalogs[index];
            writer.Line();
            writer.Line("/// <summary>Runs the module initializer of " + Escape(referencedCatalog.AssemblyName) + ", which registers catalogs under " + Escape(referencedCatalog.Domain) + ".</summary>");
            writer.Line("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]");
            writer.Line("private static void " + MethodName(index) + "() => " + RuntimeHelpers + ".RunModuleConstructor(typeof(" + referencedCatalog.TypeName + ").Module.ModuleHandle);");
        }

        writer.Close();
        writer.CloseNamespace(Namespace);
        return writer.ToString();
    }

    private static string MethodName(int index) => "Run" + index.ToString(CultureInfo.InvariantCulture);

    private static string Escape(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}
