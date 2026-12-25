// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SyntaxAliasProject.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction.CSharp;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Sundew.GetText.Generator.Analysis;

/// <summary>
/// The methods of a project as the reader of the aliases needs them, from syntax alone: a call may reach every method of its name that its
/// arguments fit.
/// </summary>
internal sealed class SyntaxAliasProject : IAliasProject
{
    private readonly CSharpProject project;
    private readonly List<SyntaxTree> generated;
    private readonly Dictionary<string, List<SyntaxNode>> functions = new Dictionary<string, List<SyntaxNode>>(StringComparer.Ordinal);

    /// <summary>
    /// Initializes a new instance of the <see cref="SyntaxAliasProject"/> class.
    /// </summary>
    /// <param name="project">The project's C# facts.</param>
    /// <param name="generated">The aliases whose method the source generator writes into the project's Texts, where sgx does not see it.</param>
    public SyntaxAliasProject(CSharpProject project, IEnumerable<KeyValuePair<string, AliasKind>> generated)
    {
        this.project = project;
        this.generated = generated.Select(x => ParseGenerated(x.Key, x.Value)).ToList();
    }

    /// <inheritdoc/>
    public IEnumerable<SyntaxNode> GetFunctions(string name)
    {
        if (!this.functions.TryGetValue(name, out var found))
        {
            found = this.project.Trees.Concat(this.generated).SelectMany(x => x.GetRoot().DescendantNodes()).Where(x => CallSyntax.GetFunctionName(x) == name).ToList();
            this.functions.Add(name, found);
        }

        return found;
    }

    /// <inheritdoc/>
    public bool IsLocalizationCall(InvocationExpressionSyntax invocation, string name)
    {
        CallSyntax.GetMethodName(invocation.Expression, out var receiver);
        return !CallSyntax.IsStringType(receiver);
    }

    /// <inheritdoc/>
    public IEnumerable<SyntaxNode> GetTargets(InvocationExpressionSyntax invocation, string name, SyntaxNode wrapper)
    {
        CallSyntax.GetMethodName(invocation.Expression, out var receiver);
        var others = this.GetFunctions(name).Where(x => x != wrapper);
        var ownType = GetContainingType(wrapper);
        switch (receiver)
        {
            case null or ThisExpressionSyntax:
                return others.OrderBy(x => GetContainingType(x) == ownType ? 0 : 1);
            case BaseExpressionSyntax:
                return others.OrderBy(x => GetContainingType(x) == ownType ? 1 : 0);
            case NameSyntax or MemberAccessExpressionSyntax when IsTypeLike(receiver):
                // Strings.Tr(text) calls the method of that class, and Console.Write(text) none of the project.
                var typeName = CallSyntax.GetLastName(receiver);
                return others.Where(x => GetContainingType(x) == typeName);
            default:
                return others;
        }
    }

    /// <inheritdoc/>
    public Dictionary<string, ExpressionSyntax>? BindReferenced(InvocationExpressionSyntax invocation, string name)
    {
        return null;
    }

    // The overloads of the shorthand under the name of the alias, as the generator writes them (TextsEmitter).
    private static SyntaxTree ParseGenerated(string name, AliasKind kind)
    {
        const string Count = ", long count, string? countExpression = null";
        var (parameters, call) = kind switch
        {
            AliasKind.L => (new[] { "string text", "LocalizeFormat text", "LocalizableText text" }, "L(text)"),
            AliasKind.LC => (new[] { "string context, string text", "string context, LocalizeFormat text" }, "LC(context, text)"),
            AliasKind.LN => (new[] { "string text, string pluralText" + Count, "LocalizeFormat text, LocalizeFormat pluralText" + Count, "string text, LocalizeFormat pluralText" + Count }, "LN(text, pluralText, count, countExpression)"),
            _ => (new[] { "string context, string text, string pluralText" + Count, "string context, LocalizeFormat text, LocalizeFormat pluralText" + Count, "string context, string text, LocalizeFormat pluralText" + Count }, "LNC(context, text, pluralText, count, countExpression)"),
        };
        var result = kind is AliasKind.L or AliasKind.LC ? "LocalizedText" : "LocalizedPlural";
        return CSharpSyntaxTree.ParseText("static class Texts { " + string.Concat(parameters.Select(x => "static " + result + " " + name + "(" + x + ") => " + call + "; ")) + "}");
    }

    private static bool IsTypeLike(ExpressionSyntax receiver)
    {
        return receiver switch
        {
            SimpleNameSyntax name => name.Identifier.ValueText.Length > 0 && char.IsUpper(name.Identifier.ValueText[0]),
            AliasQualifiedNameSyntax => true,
            MemberAccessExpressionSyntax memberAccess => IsTypeLike(memberAccess.Name) && IsTypeLike(memberAccess.Expression),
            _ => false,
        };
    }

    private static string? GetContainingType(SyntaxNode function)
    {
        return function.Ancestors().OfType<BaseTypeDeclarationSyntax>().FirstOrDefault()?.Identifier.ValueText;
    }
}
