// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProjectFactsReader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Resolution;

using System;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Sundew.GetText.Generator.Naming;
using Sundew.GetText.WinUI.Generator.Model;

/// <summary>
/// Reads the <see cref="ProjectFacts"/> of a compilation.
/// </summary>
internal static class ProjectFactsReader
{
    /// <summary>The metadata name of LocalizeExtension.</summary>
    public const string LocalizeExtensionName = "Sundew.GetText.LocalizeExtension";

    /// <summary>The metadata name of PluralExtension.</summary>
    public const string PluralExtensionName = "Sundew.GetText.PluralExtension";

    /// <summary>The name of the generated per-library Localize (decision 25).</summary>
    public const string LocalizeName = "Localize";

    /// <summary>The name of the generated per-library Plural (decision 25).</summary>
    public const string PluralName = "Plural";

    private const string LocalizationDomainAttributeName = "Sundew.GetText.LocalizationDomainAttribute";
    private const string ModuleInitializerAttributeName = "System.Runtime.CompilerServices.ModuleInitializerAttribute";
    private const string XamlTypeInfoFileName = "XamlTypeInfo.g.cs";

    /// <summary>
    /// Reads the facts.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="options">The options.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The facts.</returns>
    public static ProjectFacts Read(Compilation compilation, WinUIGeneratorOptions options, CancellationToken cancellationToken)
    {
        var assemblyName = compilation.AssemblyName ?? string.Empty;
        var @namespace = IdentifierSanitizer.SanitizeNamespace(options.RootNamespace.Length != 0 ? options.RootNamespace : assemblyName);
        var domain = assemblyName;
        foreach (var attribute in compilation.Assembly.GetAttributes())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (attribute.AttributeClass?.ToDisplayString() == LocalizationDomainAttributeName
                && attribute.ConstructorArguments.Length == 1
                && attribute.ConstructorArguments[0].Value is string value
                && value.Trim().Length != 0)
            {
                domain = value;
            }
        }

        // WinUI compiles the C# twice. The package's targets mark the XamlPreCompile pass; without the mark (the targets not imported), the
        // pass is recognised by the XAML compiler's XamlTypeInfo.g.cs, an empty placeholder in that pass (WinAppSDK 2.7.0).
        var isXamlPass1 = options.XamlPreCompile ?? compilation.SyntaxTrees.Any(x => x.Length == 0 && string.Equals(System.IO.Path.GetFileName(x.FilePath), XamlTypeInfoFileName, StringComparison.OrdinalIgnoreCase));
        return new ProjectFacts(
            compilation.GetTypeByMetadataName(LocalizeExtensionName) != null,
            assemblyName,
            @namespace,
            domain,
            isXamlPass1,
            compilation.GetTypeByMetadataName(ModuleInitializerAttributeName) != null,
            FindTaken(compilation, @namespace, LocalizeName),
            FindTaken(compilation, @namespace, PluralName));
    }

    private static string? FindTaken(Compilation compilation, string @namespace, string name)
    {
        var metadataName = @namespace.Length == 0 ? name : @namespace.Replace("@", string.Empty) + "." + name;
        var type = compilation.Assembly.GetTypeByMetadataName(metadataName);
        return type?.ToDisplayString();
    }
}
