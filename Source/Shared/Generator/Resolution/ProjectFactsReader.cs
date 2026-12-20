// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProjectFactsReader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Resolution;

using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Sundew.GetText.Generator.Naming;
using Sundew.GetText.Xaml.Generator.Model;

/// <summary>
/// Reads the <see cref="XamlProjectFacts"/> of a compilation.
/// </summary>
internal static class ProjectFactsReader
{
    /// <summary>The metadata name of LocalizeExtension.</summary>
    public const string LocalizeExtensionName = "Sundew.GetText.LocalizeExtension";

    /// <summary>The name of the generated per-library Localize (decision 25).</summary>
    public const string LocalizeName = "Localize";

    /// <summary>The name of the generated per-library Plural (decision 25).</summary>
    public const string PluralName = "Plural";

    private const string LocalizationDomainAttributeName = "Sundew.GetText.LocalizationDomainAttribute";
    private const string ModuleInitializerAttributeName = "System.Runtime.CompilerServices.ModuleInitializerAttribute";

    /// <summary>
    /// Reads the facts.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="options">The options.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The facts.</returns>
    public static XamlProjectFacts Read(Compilation compilation, XamlGeneratorOptions options, CancellationToken cancellationToken)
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

        return new XamlProjectFacts(
            compilation.GetTypeByMetadataName(LocalizeExtensionName) != null,
            assemblyName,
            @namespace,
            domain,
            compilation.GetTypeByMetadataName(ModuleInitializerAttributeName) != null,
            FindTaken(compilation, @namespace, LocalizeName),
            FindTaken(compilation, @namespace, PluralName));
    }

    private static DiagnosticInfo? FindTaken(Compilation compilation, string @namespace, string name)
    {
        var metadataName = @namespace.Length == 0 ? name : @namespace.Replace("@", string.Empty) + "." + name;
        var type = compilation.Assembly.GetTypeByMetadataName(metadataName);
        return type is null ? null : DiagnosticInfo.Create(Diagnostics.ExtensionNameTaken, type.Locations.FirstOrDefault(), type.ToDisplayString(), name);
    }
}
