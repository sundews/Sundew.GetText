// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EnumReader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction.CSharp;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Reads the texts of <c>[LocalizedEnum]</c> enums (decision 22) from syntax, as the generator's <c>EnumModel</c> reads them from symbols: one
/// text per distinct value, the member's <c>[Localized("...")]</c> text or else its name, under the enum's simple name as context.
/// </summary>
internal static class EnumReader
{
    /// <summary>
    /// Reads the enums of a syntax tree.
    /// </summary>
    /// <param name="tree">The tree.</param>
    /// <param name="project">The project's C# facts.</param>
    /// <param name="diagnostics">The list the diagnostics are added to.</param>
    /// <returns>The enum texts.</returns>
    public static List<EnumText> Read(SyntaxTree tree, CSharpProject project, List<SgxDiagnostic> diagnostics)
    {
        var result = new List<EnumText>();
        foreach (var declaration in tree.GetRoot().DescendantNodes().OfType<EnumDeclarationSyntax>())
        {
            if (!HasAttribute(declaration.AttributeLists, "LocalizedEnum"))
            {
                continue;
            }

            var position = declaration.Identifier.GetLocation().GetLineSpan().StartLinePosition;
            var path = project.GetPath(tree);
            var skipReason = GetSkipReason(declaration);
            if (skipReason != null)
            {
                diagnostics.Add(SgxDiagnostics.Create(SgxDiagnostics.EnumSkipped, path, position.Line + 1, position.Character + 1, "the enum " + declaration.Identifier.ValueText + " " + skipReason + ", so the generator registers no texts for it; none are extracted"));
                continue;
            }

            result.AddRange(ReadMembers(declaration, project, path));
        }

        return result;
    }

    private static List<EnumText> ReadMembers(EnumDeclarationSyntax declaration, CSharpProject project, string path)
    {
        var context = declaration.Identifier.ValueText;
        var values = new Dictionary<string, long?>(StringComparer.Ordinal);
        var arms = new List<(long? Value, string Text, bool HasLocalized, int Line)>();
        long? previous = null;
        var first = true;
        foreach (var member in declaration.Members)
        {
            long? value;
            if (member.EqualsValue != null)
            {
                value = Evaluate(member.EqualsValue.Value, values, context);
            }
            else
            {
                value = first ? 0 : previous + 1;
            }

            first = false;
            previous = value;
            values[member.Identifier.ValueText] = value;
            var localized = GetLocalizedText(member, project);
            var text = localized ?? member.Identifier.ValueText;
            var line = member.Identifier.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            var index = value is null ? -1 : arms.FindIndex(x => x.Value == value);
            if (index < 0)
            {
                arms.Add((value, text, localized != null, line));
                continue;
            }

            if (localized != null && !arms[index].HasLocalized)
            {
                // The first declared member with [Localized] wins over an earlier member without it.
                arms[index] = (value, text, true, line);
            }
        }

        return arms.Select(x => new EnumText(context, x.Text, path, x.Line)).ToList();
    }

    private static string? GetSkipReason(EnumDeclarationSyntax declaration)
    {
        if (IsPrivate(declaration.Modifiers))
        {
            return "is not accessible in its assembly";
        }

        for (var parent = declaration.Parent as TypeDeclarationSyntax; parent != null; parent = parent.Parent as TypeDeclarationSyntax)
        {
            if (parent.TypeParameterList != null)
            {
                return "is in a generic type";
            }

            if (IsPrivate(parent.Modifiers))
            {
                return "is not accessible in its assembly";
            }
        }

        return null;
    }

    private static bool IsPrivate(SyntaxTokenList modifiers)
    {
        return (modifiers.Any(SyntaxKind.PrivateKeyword) && !modifiers.Any(SyntaxKind.ProtectedKeyword))
            || (modifiers.Any(SyntaxKind.ProtectedKeyword) && !modifiers.Any(SyntaxKind.InternalKeyword))
            || (modifiers.Any(SyntaxKind.PrivateKeyword) && modifiers.Any(SyntaxKind.ProtectedKeyword));
    }

    private static string? GetLocalizedText(EnumMemberDeclarationSyntax member, CSharpProject project)
    {
        foreach (var attribute in member.AttributeLists.SelectMany(x => x.Attributes))
        {
            if (IsNamed(attribute.Name, "Localized") && attribute.ArgumentList?.Arguments.Count == 1)
            {
                return project.Constants.Evaluate(attribute.ArgumentList.Arguments[0].Expression);
            }
        }

        return null;
    }

    private static bool HasAttribute(SyntaxList<AttributeListSyntax> lists, string name)
    {
        return lists.SelectMany(x => x.Attributes).Any(x => IsNamed(x.Name, name));
    }

    private static bool IsNamed(NameSyntax name, string attributeName)
    {
        var simple = name switch
        {
            QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
            AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
            SimpleNameSyntax simpleName => simpleName.Identifier.ValueText,
            _ => string.Empty,
        };
        return simple == attributeName || simple == attributeName + "Attribute";
    }

    private static long? Evaluate(ExpressionSyntax expression, Dictionary<string, long?> values, string enumName)
    {
        switch (expression)
        {
            case LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.NumericLiteralExpression):
                return literal.Token.Value switch
                {
                    int x => x,
                    uint x => x,
                    long x => x,
                    ulong x => unchecked((long)x),
                    _ => null,
                };
            case LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.CharacterLiteralExpression):
                return literal.Token.Value is char character ? character : null;
            case ParenthesizedExpressionSyntax parenthesized:
                return Evaluate(parenthesized.Expression, values, enumName);
            case CastExpressionSyntax cast:
                return Evaluate(cast.Expression, values, enumName);
            case CheckedExpressionSyntax checkedExpression:
                return Evaluate(checkedExpression.Expression, values, enumName);
            case PrefixUnaryExpressionSyntax unary:
                var operand = Evaluate(unary.Operand, values, enumName);
                return unary.Kind() switch
                {
                    SyntaxKind.UnaryMinusExpression => -operand,
                    SyntaxKind.UnaryPlusExpression => operand,
                    SyntaxKind.BitwiseNotExpression => ~operand,
                    _ => null,
                };
            case BinaryExpressionSyntax binary:
                var left = Evaluate(binary.Left, values, enumName);
                var right = Evaluate(binary.Right, values, enumName);
                if (left is null || right is null)
                {
                    return null;
                }

                return binary.Kind() switch
                {
                    SyntaxKind.BitwiseOrExpression => left | right,
                    SyntaxKind.BitwiseAndExpression => left & right,
                    SyntaxKind.ExclusiveOrExpression => left ^ right,
                    SyntaxKind.LeftShiftExpression => left << (int)right,
                    SyntaxKind.RightShiftExpression => left >> (int)right,
                    SyntaxKind.AddExpression => left + right,
                    SyntaxKind.SubtractExpression => left - right,
                    SyntaxKind.MultiplyExpression => left * right,
                    _ => null,
                };
            case IdentifierNameSyntax identifier:
                return values.TryGetValue(identifier.Identifier.ValueText, out var value) ? value : null;
            case MemberAccessExpressionSyntax memberAccess when memberAccess.Expression.ToString() == enumName || memberAccess.Expression.ToString().EndsWith("." + enumName, StringComparison.Ordinal):
                return values.TryGetValue(memberAccess.Name.Identifier.ValueText, out var member) ? member : null;
            default:
                return null;
        }
    }
}
