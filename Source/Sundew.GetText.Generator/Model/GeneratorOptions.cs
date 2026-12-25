// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GeneratorOptions.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Model;

using System;
using System.Linq;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// The MSBuild properties the generator reads (Sundew.GetText's build/Sundew.GetText.props makes them compiler visible).
/// </summary>
/// <param name="RootNamespace">The RootNamespace property, unsanitized; empty when not set.</param>
/// <param name="ProjectName">The MSBuildProjectName property, which tells WPF's temporary project (<c>&lt;Project&gt;_&lt;random&gt;_wpftmp</c>); empty when not visible.</param>
/// <param name="TargetAssemblyProjectName">The _TargetAssemblyProjectName property, the real project name in WPF's temporary project; empty when not set.</param>
/// <param name="Texts">SundewGetTextTexts.</param>
/// <param name="GlobalUsing">SundewGetTextGlobalUsing.</param>
/// <param name="EnumTexts">SundewGetTextEnumTexts.</param>
/// <param name="PluralRules">SundewGetTextPluralRules.</param>
/// <param name="ReferencedCatalogs">SundewGetTextReferencedCatalogs: whether the module initializer registers the catalogs of the referenced assemblies.</param>
/// <param name="ModuleInitializerPolyfill">SundewGetTextModuleInitializerPolyfill.</param>
/// <param name="CallerArgumentExpressionPolyfill">SundewGetTextCallerArgumentExpressionPolyfill.</param>
/// <param name="PolySharpWillGenerateModuleInitializer">Whether PolySharp is referenced and will generate ModuleInitializerAttribute.</param>
/// <param name="PolySharpWillGenerateCallerArgumentExpression">Whether PolySharp is referenced and will generate CallerArgumentExpressionAttribute.</param>
/// <param name="GeneratedAliases">SundewGetTextGeneratedAliases: the SundewGetTextAlias items with a Generate, joined by build/Sundew.GetText.targets. The other aliases are none of the generator's business, so changing them runs nothing again.</param>
internal sealed record GeneratorOptions(
    string RootNamespace,
    string ProjectName,
    string TargetAssemblyProjectName,
    bool Texts,
    bool GlobalUsing,
    bool EnumTexts,
    bool PluralRules,
    bool ReferencedCatalogs,
    PolyfillMode ModuleInitializerPolyfill,
    PolyfillMode CallerArgumentExpressionPolyfill,
    bool PolySharpWillGenerateModuleInitializer,
    bool PolySharpWillGenerateCallerArgumentExpression,
    string GeneratedAliases)
{
    /// <summary>The metadata name of ModuleInitializerAttribute.</summary>
    public const string ModuleInitializerAttributeName = "System.Runtime.CompilerServices.ModuleInitializerAttribute";

    /// <summary>The metadata name of CallerArgumentExpressionAttribute.</summary>
    public const string CallerArgumentExpressionAttributeName = "System.Runtime.CompilerServices.CallerArgumentExpressionAttribute";

    private const string Prefix = "build_property.";

    /// <summary>
    /// Reads the options. A missing key or an empty value counts as false, so a project that does not import the package's props generates nothing.
    /// </summary>
    /// <param name="options">The global analyzer config options.</param>
    /// <returns>The options.</returns>
    public static GeneratorOptions From(AnalyzerConfigOptions options)
    {
        return new GeneratorOptions(
            Get(options, "RootNamespace") ?? string.Empty,
            Get(options, "MSBuildProjectName") ?? string.Empty,
            Get(options, "_TargetAssemblyProjectName") ?? string.Empty,
            IsTrue(options, "SundewGetTextTexts"),
            IsTrue(options, "SundewGetTextGlobalUsing"),
            IsTrue(options, "SundewGetTextEnumTexts"),
            IsTrue(options, "SundewGetTextPluralRules"),
            IsTrue(options, "SundewGetTextReferencedCatalogs"),
            GetPolyfillMode(Get(options, "SundewGetTextModuleInitializerPolyfill")),
            GetPolyfillMode(Get(options, "SundewGetTextCallerArgumentExpressionPolyfill")),
            PolySharpWillGenerate(options, ModuleInitializerAttributeName),
            PolySharpWillGenerate(options, CallerArgumentExpressionAttributeName),
            Get(options, "SundewGetTextGeneratedAliases") ?? string.Empty);
    }

    private static string? Get(AnalyzerConfigOptions options, string name)
    {
        return options.TryGetValue(Prefix + name, out var value) ? value.Trim() : null;
    }

    private static bool IsTrue(AnalyzerConfigOptions options, string name)
    {
        return string.Equals(Get(options, name), "true", StringComparison.OrdinalIgnoreCase);
    }

    private static PolyfillMode GetPolyfillMode(string? value)
    {
        if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
        {
            return PolyfillMode.Always;
        }

        if (string.Equals(value, "false", StringComparison.OrdinalIgnoreCase))
        {
            return PolyfillMode.Never;
        }

        return PolyfillMode.Auto;
    }

    // PolySharp 1.x declares its settings as CompilerVisibleProperty items, so the key exists exactly when PolySharp is referenced.
    private static bool PolySharpWillGenerate(AnalyzerConfigOptions options, string typeName)
    {
        var include = Get(options, "PolySharpIncludeGeneratedTypes");
        if (include is null)
        {
            return false;
        }

        var included = Split(include);
        if (included.Length != 0 && !included.Contains(typeName, StringComparer.Ordinal))
        {
            return false;
        }

        var excluded = Split(Get(options, "PolySharpExcludeGeneratedTypes") ?? string.Empty);
        return !excluded.Contains(typeName, StringComparer.Ordinal);
    }

    private static string[] Split(string value)
    {
        return value.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length != 0).ToArray();
    }
}
