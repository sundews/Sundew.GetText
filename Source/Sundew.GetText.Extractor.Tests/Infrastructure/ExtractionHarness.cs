// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtractionHarness.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.Extractor.Extraction;
using Sundew.GetText.Extractor.Extraction.CSharp;
using Sundew.GetText.Extractor.Extraction.Xaml;
using Sundew.GetText.Generator.Analysis;

/// <summary>
/// Runs sgx's extractors on source text.
/// </summary>
internal static class ExtractionHarness
{
    /// <summary>The path the sources are given.</summary>
    public static readonly string SourcePath = Path.Combine(Path.GetTempPath(), "sgx-harness", "Code.cs");

    /// <summary>
    /// Extracts the texts of C# code.
    /// </summary>
    /// <param name="code">The code.</param>
    /// <param name="aliases">The aliases, or <see langword="null"/> for none.</param>
    /// <param name="generated">The names of the aliases whose method is generated, or <see langword="null"/> for none.</param>
    /// <returns>The texts and diagnostics.</returns>
    public static ExtractionResult ExtractCSharp(string code, IReadOnlyDictionary<string, AliasKind>? aliases = null, IReadOnlySet<string>? generated = null)
    {
        var tree = CSharpSyntaxTree.ParseText(code.ReplaceLineEndings("\n"), CSharpProject.ParseOptions, SourcePath);
        var project = CSharpProject.Create(new List<Microsoft.CodeAnalysis.SyntaxTree> { tree });
        var texts = new List<ExtractedText>();
        var diagnostics = new List<SgxDiagnostic>();
        var extractor = new CSharpExtractor(project, texts, diagnostics, aliases, generated);
        extractor.Extract(tree);
        var enums = EnumReader.Read(tree, project, diagnostics);
        ExtractionRun.AddEnumTexts(texts, enums, extractor.EnumLookups.Select(x => x.Context));
        return new ExtractionResult(texts, diagnostics);
    }

    /// <summary>
    /// Extracts the texts of a XAML file.
    /// </summary>
    /// <param name="xaml">The XAML.</param>
    /// <param name="platform">The platform.</param>
    /// <param name="getNamespaceDomain">
    /// Gets the domain of a library's CLR namespace: <see langword="null"/> for the project's own, <see cref="string.Empty"/> for no input
    /// project.
    /// </param>
    /// <returns>The texts and diagnostics.</returns>
    public static ExtractionResult ExtractXaml(string xaml, XamlPlatformKind platform, Func<string, string?>? getNamespaceDomain = null)
    {
        return ExtractXaml(xaml, platform, (xmlNamespace, _) =>
        {
            var domain = getNamespaceDomain?.Invoke(Sundew.GetText.Xaml.Generator.Xaml.XamlNamespaces.GetClrNamespace(xmlNamespace) ?? string.Empty);
            return domain is null ? ExtensionOwner.Own : domain.Length == 0 ? ExtensionOwner.Unknown : ExtensionOwner.Library(domain);
        });
    }

    /// <summary>
    /// Extracts the texts of a XAML file, with the owners of library extensions found by a function.
    /// </summary>
    /// <param name="xaml">The XAML.</param>
    /// <param name="platform">The platform.</param>
    /// <param name="findOwner">Finds the project a library's extension comes from, by its XML namespace and the platform.</param>
    /// <returns>The texts and diagnostics.</returns>
    public static ExtractionResult ExtractXaml(string xaml, XamlPlatformKind platform, Func<string, XamlPlatformKind, ExtensionOwner> findOwner)
    {
        var texts = new List<ExtractedText>();
        var diagnostics = new List<SgxDiagnostic>();
        var extractor = new XamlExtractor(findOwner, texts, diagnostics);
        var path = Path.Combine(Path.GetTempPath(), "sgx-harness", platform == XamlPlatformKind.Avalonia ? "View.axaml" : "View.xaml");
        extractor.Extract(path, xaml.ReplaceLineEndings("\n"), platform);
        ExtractionRun.AddEnumTexts(texts, new List<EnumText>(), extractor.EnumLookups.Select(x => x.Context));
        return new ExtractionResult(texts, diagnostics);
    }
}
