// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SourceEmitter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Emit;

using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.Generator.Naming;
using Sundew.GetText.WinUI.Generator.Model;

/// <summary>
/// Emits the WinUI generator's sources.
/// </summary>
internal static class SourceEmitter
{
    /// <summary>The hint name of the property table.</summary>
    public const string PropertiesHintName = "Sundew.GetText.WinUI.LocalizableProperties.g.cs";

    /// <summary>The hint name of the argument names.</summary>
    public const string ArgumentNamesHintName = "Sundew.GetText.WinUI.ArgumentNames.g.cs";

    /// <summary>The hint name of the extensions and the application domain.</summary>
    public const string ExtensionsHintName = "Sundew.GetText.WinUI.Extensions.g.cs";

    private const string ToolName = "Sundew.GetText.WinUI.Generator";
    private const string GeneratedNamespace = "Sundew.GetText.WinUI.Generated";
    private const string NewLine = "\r\n";

    private static readonly string ToolVersion = typeof(SourceEmitter).Assembly.GetName().Version?.ToString() ?? "0.0.0.0";
    private static readonly string GeneratedCode = "[global::System.CodeDom.Compiler.GeneratedCode(\"" + ToolName + "\", \"" + ToolVersion + "\")]";

    /// <summary>
    /// Emits the property table.
    /// </summary>
    /// <param name="result">The result.</param>
    /// <returns>The source.</returns>
    public static string EmitProperties(WinUIGenerationResult result)
    {
        var builder = Begin($"Sundew.GetText WinUI property table. Properties: {result.Properties.Count}, usages: {result.Usages}, XAML files: {result.Files}.");
        var source = Literal(result.Facts.AssemblyName);
        builder.Append("namespace ").Append(GeneratedNamespace).Append(NewLine).Append('{').Append(NewLine);
        builder.Append("    ").Append(GeneratedCode).Append(NewLine);
        builder.Append("    internal static class LocalizablePropertyTable_").Append(Identifier(result.Facts.AssemblyName)).Append(NewLine).Append("    {").Append(NewLine);
        builder.Append("        [global::System.Runtime.CompilerServices.ModuleInitializer]").Append(NewLine);
        builder.Append("        internal static void Register()").Append(NewLine).Append("        {").Append(NewLine);
        foreach (var entry in result.Properties)
        {
            builder.Append("            // ").Append(entry.Origin).Append(NewLine);
            if (entry.IsSetter)
            {
                builder.Append("            global::Sundew.GetText.Xaml.LocalizableProperties.RegisterSetter(").Append(source).Append(", typeof(").Append(entry.KeyType).Append("), ")
                    .Append(Literal(entry.PropertyName)).Append(", ").Append(entry.Code).Append(");").Append(NewLine);
            }
            else
            {
                builder.Append("            global::Sundew.GetText.Xaml.LocalizableProperties.Register(").Append(source).Append(", typeof(").Append(entry.KeyType).Append("), ")
                    .Append(Literal(entry.PropertyName)).Append(", static () => ").Append(entry.Code).Append(");").Append(NewLine);
            }
        }

        builder.Append("        }").Append(NewLine).Append("    }").Append(NewLine).Append('}').Append(NewLine);
        return builder.ToString();
    }

    /// <summary>
    /// Emits the argument names of each XAML file.
    /// </summary>
    /// <param name="result">The result.</param>
    /// <returns>The source.</returns>
    public static string EmitArgumentNames(WinUIGenerationResult result)
    {
        var entries = result.Roots.Sum(x => x.Entries.Count);
        var builder = Begin($"Sundew.GetText WinUI argument names. Entries: {entries}, XAML files: {result.Roots.Count}.");
        var source = Literal(result.Facts.AssemblyName);
        builder.Append("namespace ").Append(GeneratedNamespace).Append(NewLine).Append('{').Append(NewLine);
        builder.Append("    ").Append(GeneratedCode).Append(NewLine);
        builder.Append("    internal static class ArgumentNameTable_").Append(Identifier(result.Facts.AssemblyName)).Append(NewLine).Append("    {").Append(NewLine);
        builder.Append("        [global::System.Runtime.CompilerServices.ModuleInitializer]").Append(NewLine);
        builder.Append("        internal static void Register()").Append(NewLine).Append("        {").Append(NewLine);
        if (result.Roots.Count != 0)
        {
            builder.Append("            string root;").Append(NewLine);
        }

        foreach (var root in result.Roots)
        {
            var alternateUris = root.AlternateUris.Count == 0 ? "null" : "new string[] { " + string.Join(", ", root.AlternateUris.Select(x => Literal(x))) + " }";
            var fingerprint = root.Fingerprint.Count == 0 ? "null" : "new object[] { " + string.Join(", ", root.Fingerprint) + " }";
            builder.Append("            root = global::Sundew.GetText.Xaml.ArgumentNames.Root(").Append(source).Append(", ").Append(Literal(root.Uri)).Append(", ").Append(alternateUris).Append(", ")
                .Append(Literal(root.XClass)).Append(", ").Append(root.IsApplication ? "true" : "false").Append(", ").Append(fingerprint).Append(", ").Append(Literal(root.File)).Append(");").Append(NewLine);
            foreach (var entry in root.Entries)
            {
                var names = "new string?[] { " + string.Join(", ", entry.Names.Select(x => x.Length == 0 ? "null" : Literal(x))) + " }";
                builder.Append("            // ").Append(entry.Origin).Append(NewLine);
                builder.Append("            global::Sundew.GetText.Xaml.ArgumentNames.Register(root, ").Append(Literal(entry.Context)).Append(", ").Append(Literal(entry.Text)).Append(", ")
                    .Append(Literal(entry.PluralText)).Append(", ").Append(Literal(entry.ElementName)).Append(", ").Append(names).Append(", ").Append(Literal(entry.CountName)).Append(");").Append(NewLine);
            }
        }

        builder.Append("        }").Append(NewLine).Append("    }").Append(NewLine).Append('}').Append(NewLine);
        return builder.ToString();
    }

    /// <summary>
    /// Emits the library's own Localize and Plural and, in an application, the module initializer that sets its domain.
    /// </summary>
    /// <param name="result">The result.</param>
    /// <returns>The source, or <see langword="null"/> when there is nothing to emit.</returns>
    public static string? EmitExtensions(WinUIGenerationResult result)
    {
        var facts = result.Facts;
        var localize = result.EmitExtensions && facts.TakenLocalize is null;
        var plural = result.EmitExtensions && facts.TakenPlural is null;
        if (!localize && !plural && !result.EmitApplicationDomain)
        {
            return null;
        }

        var builder = Begin("Sundew.GetText WinUI: " + Contents(localize, plural, result.EmitApplicationDomain) + ".");
        var domain = Literal(facts.Domain);
        if (localize || plural)
        {
            var hasNamespace = facts.Namespace.Length != 0;
            var indent = hasNamespace ? "    " : string.Empty;
            if (hasNamespace)
            {
                builder.Append("namespace ").Append(facts.Namespace).Append(NewLine).Append('{').Append(NewLine);
            }

            if (localize)
            {
                AppendExtension(builder, indent, ProjectName(facts), facts.Domain, "Localize", "global::Sundew.GetText.LocalizeExtension", domain, "{sgt:Localize}");
            }

            if (plural)
            {
                if (localize)
                {
                    builder.Append(NewLine);
                }

                AppendExtension(builder, indent, ProjectName(facts), facts.Domain, "Plural", "global::Sundew.GetText.PluralExtension", domain, "{sgt:Plural}");
            }

            if (hasNamespace)
            {
                builder.Append('}').Append(NewLine);
            }
        }

        if (result.EmitApplicationDomain)
        {
            builder.Append(NewLine);
            builder.Append("namespace ").Append(GeneratedNamespace).Append(NewLine).Append('{').Append(NewLine);
            builder.Append("    ").Append(GeneratedCode).Append(NewLine);
            builder.Append("    internal static class ApplicationDomain_").Append(Identifier(facts.AssemblyName)).Append(NewLine).Append("    {").Append(NewLine);
            builder.Append("        [global::System.Runtime.CompilerServices.ModuleInitializer]").Append(NewLine);
            builder.Append("        internal static void Initialize()").Append(NewLine).Append("        {").Append(NewLine);
            builder.Append("            global::Sundew.GetText.LocalizeExtension.SetApplicationDomain(").Append(domain).Append(");").Append(NewLine);
            builder.Append("        }").Append(NewLine).Append("    }").Append(NewLine).Append('}').Append(NewLine);
        }

        return builder.ToString();
    }

    private static string Contents(bool localize, bool plural, bool applicationDomain)
    {
        var extensions = localize && plural
            ? "this assembly's own Localize and Plural markup extensions"
            : localize
                ? "this assembly's own Localize markup extension"
                : plural ? "this assembly's own Plural markup extension" : null;
        const string domain = "sets the catalog domain of this application's XAML";
        return extensions is null ? domain : applicationDomain ? extensions + "; " + domain : extensions;
    }

    private static void AppendExtension(StringBuilder builder, string indent, string project, string domainName, string name, string baseType, string domain, string extension)
    {
        builder.Append(indent).Append("/// <summary>").Append(NewLine);
        builder.Append(indent).Append("/// The ").Append(extension).Append(" of this library: it translates in the catalog domain \"").Append(Escape(domainName)).Append("\". Use it in this library's XAML")
            .Append(" through the prefix mapped to its namespace, such as {l:").Append(name).Append(" ...}.").Append(NewLine);
        builder.Append(indent).Append("/// </summary>").Append(NewLine);
        builder.Append(indent).Append(GeneratedCode).Append(NewLine);
        builder.Append(indent).Append("[global::Microsoft.UI.Xaml.Markup.MarkupExtensionReturnType(ReturnType = typeof(object))]").Append(NewLine);

        // CsWinRT exposes a managed subclass of a WinRT class to WinUI through a vtable its own generator emits for partial classes, and generators
        // do not see each other's output. Without these attributes WinUI creates the extension but never reaches its ProvideValue override
        // ("Markup extension could not provide value"), with or without NativeAOT. They are what CsWinRT emits for a hand-written subclass.
        builder.Append(indent).Append("[global::WinRT.WinRTRuntimeClassName(\"Microsoft.UI.Xaml.Markup.IMarkupExtensionOverrides\")]").Append(NewLine);
        builder.Append(indent).Append("[global::WinRT.WinRTExposedType(typeof(").Append(name).Append(".WinRTTypeDetails))]").Append(NewLine);
        builder.Append(indent).Append("public sealed partial class ").Append(name).Append(" : ").Append(baseType).Append(NewLine);
        builder.Append(indent).Append('{').Append(NewLine);
        builder.Append(indent).Append("    /// <inheritdoc/>").Append(NewLine);
        builder.Append(indent).Append("    protected override string? AssemblyDomain => ").Append(domain).Append(';').Append(NewLine);
        builder.Append(NewLine);
        builder.Append(indent).Append("    /// <inheritdoc/>").Append(NewLine);
        builder.Append(indent).Append("    protected override string? XamlAssemblyName => ").Append(Literal(project)).Append(';').Append(NewLine);
        builder.Append(NewLine);
        builder.Append(indent).Append("    /// <summary>").Append(NewLine);
        builder.Append(indent).Append("    /// The interfaces WinUI calls on the extension: its ProvideValue overrides.").Append(NewLine);
        builder.Append(indent).Append("    /// </summary>").Append(NewLine);
        builder.Append(indent).Append("    internal sealed class WinRTTypeDetails : global::WinRT.IWinRTExposedTypeDetails").Append(NewLine);
        builder.Append(indent).Append("    {").Append(NewLine);
        builder.Append(indent).Append("        /// <inheritdoc/>").Append(NewLine);
        builder.Append(indent).Append("        public global::System.Runtime.InteropServices.ComWrappers.ComInterfaceEntry[] GetExposedInterfaces()").Append(NewLine);
        builder.Append(indent).Append("        {").Append(NewLine);
        builder.Append(indent).Append("            return new global::System.Runtime.InteropServices.ComWrappers.ComInterfaceEntry[]").Append(NewLine);
        builder.Append(indent).Append("            {").Append(NewLine);
        builder.Append(indent).Append("                new global::System.Runtime.InteropServices.ComWrappers.ComInterfaceEntry").Append(NewLine);
        builder.Append(indent).Append("                {").Append(NewLine);
        builder.Append(indent).Append("                    IID = global::ABI.Microsoft.UI.Xaml.Markup.IMarkupExtensionOverridesMethods.IID,").Append(NewLine);
        builder.Append(indent).Append("                    Vtable = global::ABI.Microsoft.UI.Xaml.Markup.IMarkupExtensionOverridesMethods.AbiToProjectionVftablePtr,").Append(NewLine);
        builder.Append(indent).Append("                },").Append(NewLine);
        builder.Append(indent).Append("            };").Append(NewLine);
        builder.Append(indent).Append("        }").Append(NewLine);
        builder.Append(indent).Append("    }").Append(NewLine);
        builder.Append(indent).Append('}').Append(NewLine);
    }

    private static string ProjectName(ProjectFacts facts)
    {
        return facts.AssemblyName;
    }

    private static StringBuilder Begin(string comment)
    {
        var builder = new StringBuilder();
        builder.Append("// <auto-generated/>").Append(NewLine);
        builder.Append("// ").Append(comment).Append(NewLine);
        builder.Append("#nullable enable").Append(NewLine).Append(NewLine);
        return builder;
    }

    private static string Identifier(string assemblyName)
    {
        return IdentifierSanitizer.SanitizeIdentifier(assemblyName.Replace('.', '_')).TrimStart('@');
    }

    private static string Escape(string text)
    {
        return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }

    private static string Literal(string? value)
    {
        return value is null ? "null" : SymbolDisplay.FormatLiteral(value, true);
    }
}
