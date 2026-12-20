// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CSharpProject.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction.CSharp;

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// The C# of a project, parsed without a build: its syntax trees, string constants and the domain its
/// <c>[assembly: LocalizationDomain("...")]</c> names.
/// </summary>
internal sealed class CSharpProject
{
    /// <summary>
    /// The parse options: the newest language version and no preprocessor symbols, so code under <c>#if</c> is read as with none defined.
    /// </summary>
    public static readonly CSharpParseOptions ParseOptions = new CSharpParseOptions(LanguageVersion.Preview, DocumentationMode.None);

    private CSharpProject(List<SyntaxTree> trees, CSharpConstants constants, string? domain)
    {
        this.Trees = trees;
        this.Constants = constants;
        this.DeclaredDomain = domain;
    }

    /// <summary>
    /// Gets the syntax trees, one per file.
    /// </summary>
    public List<SyntaxTree> Trees { get; }

    /// <summary>
    /// Gets the string constants.
    /// </summary>
    public CSharpConstants Constants { get; }

    /// <summary>
    /// Gets the domain of <c>[assembly: LocalizationDomain("...")]</c>, or <see langword="null"/>.
    /// </summary>
    public string? DeclaredDomain { get; }

    /// <summary>
    /// Parses C# files.
    /// </summary>
    /// <param name="files">The full paths.</param>
    /// <param name="diagnostics">The list the diagnostics are added to.</param>
    /// <returns>The project.</returns>
    public static CSharpProject Parse(IEnumerable<string> files, List<SgxDiagnostic> diagnostics)
    {
        var trees = new List<SyntaxTree>();
        foreach (var file in files)
        {
            var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(file, Encoding.UTF8), ParseOptions, file);
            var error = tree.GetDiagnostics().FirstOrDefault(x => x.Severity == DiagnosticSeverity.Error);
            if (error != null)
            {
                var position = error.Location.GetLineSpan().StartLinePosition;
                diagnostics.Add(SgxDiagnostics.Create(SgxDiagnostics.SyntaxErrors, file, position.Line + 1, position.Character + 1, "the file has syntax errors (" + error.GetMessage(System.Globalization.CultureInfo.InvariantCulture) + "); its texts are still extracted"));
            }

            trees.Add(tree);
        }

        return Create(trees);
    }

    /// <summary>
    /// Creates a project of syntax trees.
    /// </summary>
    /// <param name="trees">The trees, whose file paths are full paths.</param>
    /// <returns>The project.</returns>
    public static CSharpProject Create(List<SyntaxTree> trees)
    {
        var constants = CSharpConstants.Read(trees);
        string? domain = null;
        foreach (var tree in trees)
        {
            foreach (var list in tree.GetRoot().DescendantNodes(x => x is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax or AttributeListSyntax).OfType<AttributeListSyntax>())
            {
                if (list.Target?.Identifier.IsKind(SyntaxKind.AssemblyKeyword) != true)
                {
                    continue;
                }

                foreach (var attribute in list.Attributes)
                {
                    var name = attribute.Name is QualifiedNameSyntax qualified ? qualified.Right.Identifier.ValueText : (attribute.Name as SimpleNameSyntax)?.Identifier.ValueText;
                    if ((name == "LocalizationDomain" || name == "LocalizationDomainAttribute") && attribute.ArgumentList?.Arguments.Count == 1)
                    {
                        domain ??= constants.Evaluate(attribute.ArgumentList.Arguments[0].Expression);
                    }
                }
            }
        }

        return new CSharpProject(trees, constants, domain);
    }

    /// <summary>
    /// Gets the full path of a tree's file.
    /// </summary>
    /// <param name="tree">The tree.</param>
    /// <returns>The path.</returns>
    public string GetPath(SyntaxTree tree)
    {
        return tree.FilePath;
    }
}
