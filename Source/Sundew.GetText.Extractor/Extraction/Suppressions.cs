// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Suppressions.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Sundew.GetText.Extractor.Inputs;

/// <summary>
/// Removes the diagnostics a project suppresses, as the C# compiler would: <c>#pragma warning disable SGXnnnn</c> (and <c>restore</c>, and
/// <c>#pragma warning disable</c> of every id) in its C#, with Roslyn's own rules, and the SGX ids of its <c>NoWarn</c> in every file.
/// Errors are never suppressed, as the compiler cannot suppress its errors either. A file that several projects share is judged by each
/// of them, as each compiles it: its diagnostic is suppressed only when every one of them suppresses it.
/// </summary>
internal sealed class Suppressions
{
    private readonly Dictionary<string, List<Scope>> scopesByPath = new Dictionary<string, List<Scope>>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Adds a project: its file, its C# and its XAML files.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <param name="trees">Its C# syntax trees, whose paths are full paths.</param>
    /// <param name="otherFiles">Its other files with diagnostics, such as XAML.</param>
    public void Add(ProjectFile project, IReadOnlyList<SyntaxTree> trees, IEnumerable<string> otherFiles)
    {
        var scope = new Scope(project, trees.Where(HasPragmaWarning).ToList());
        foreach (var path in new[] { project.Path }.Concat(trees.Select(x => x.FilePath)).Concat(otherFiles))
        {
            if (!this.scopesByPath.TryGetValue(path, out var scopes))
            {
                scopes = new List<Scope>();
                this.scopesByPath.Add(path, scopes);
            }

            if (!scopes.Contains(scope))
            {
                scopes.Add(scope);
            }
        }
    }

    /// <summary>
    /// Gets the diagnostics that are not suppressed, in order.
    /// </summary>
    /// <param name="diagnostics">The diagnostics.</param>
    /// <returns>Those not suppressed.</returns>
    public List<SgxDiagnostic> Apply(IEnumerable<SgxDiagnostic> diagnostics)
    {
        return diagnostics.Where(x => !this.IsSuppressed(x)).ToList();
    }

    private static bool HasPragmaWarning(SyntaxTree tree)
    {
        // Directives only, so a "#pragma warning" in a string or a comment does not count.
        var root = (CSharpSyntaxNode)tree.GetRoot();
        return root.ContainsDirectives && root.GetFirstDirective(x => x is PragmaWarningDirectiveTriviaSyntax) != null;
    }

    private bool IsSuppressed(SgxDiagnostic diagnostic)
    {
        if (diagnostic.Level == SgxDiagnosticLevel.Error || !this.scopesByPath.TryGetValue(diagnostic.Path, out var scopes))
        {
            return false;
        }

        return scopes.All(scope => scope.Project.NoWarn.Contains(diagnostic.Id) || scope.IsSuppressedByPragma(diagnostic));
    }

    private sealed class Scope
    {
        private readonly Dictionary<string, SyntaxTree> treesWithPragmas;
        private readonly Dictionary<string, DiagnosticDescriptor> descriptors = new Dictionary<string, DiagnosticDescriptor>(StringComparer.Ordinal);
        private Compilation? compilation;

        public Scope(ProjectFile project, List<SyntaxTree> treesWithPragmas)
        {
            this.Project = project;
            this.treesWithPragmas = treesWithPragmas.GroupBy(x => x.FilePath, StringComparer.OrdinalIgnoreCase).ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);
        }

        public ProjectFile Project { get; }

        public bool IsSuppressedByPragma(SgxDiagnostic diagnostic)
        {
            if (!this.treesWithPragmas.TryGetValue(diagnostic.Path, out var tree))
            {
                return false;
            }

            // A compilation of the trees alone, without references: the pragma state is syntax, and nothing is bound.
            this.compilation ??= CSharpCompilation.Create("sgx", this.treesWithPragmas.Values, Array.Empty<MetadataReference>(), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var lines = tree.GetText().Lines;
            var line = lines[Math.Clamp(diagnostic.Line - 1, 0, lines.Count - 1)];
            var position = line.Start + Math.Clamp(diagnostic.Column - 1, 0, line.End - line.Start);
            if (!this.descriptors.TryGetValue(diagnostic.Id, out var descriptor))
            {
                var severity = diagnostic.Level == SgxDiagnosticLevel.Warning ? DiagnosticSeverity.Warning : DiagnosticSeverity.Info;
                descriptor = new DiagnosticDescriptor(diagnostic.Id, diagnostic.Id, "{0}", "sgx", severity, true);
                this.descriptors.Add(diagnostic.Id, descriptor);
            }

            var roslynDiagnostic = Diagnostic.Create(descriptor, Location.Create(tree, new TextSpan(position, 0)), diagnostic.Message);
            return !CompilationWithAnalyzers.GetEffectiveDiagnostics(ImmutableArray.Create(roslynDiagnostic), this.compilation).Any(x => !x.IsSuppressed);
        }
    }
}
