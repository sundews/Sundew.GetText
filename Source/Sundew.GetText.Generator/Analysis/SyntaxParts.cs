// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SyntaxParts.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Analysis;

using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Sundew.GetText.Internal;

/// <summary>
/// Reads an interpolated string from syntax alone into the parts the compiler passes to <c>LocalizeFormat</c> at run time, so a tool
/// without a semantic model (the extractor) feeds <see cref="MsgIdShape"/> what the runtime sees. Depends on Roslyn's syntax and the shared
/// msgid files only, so the extractor can link it.
/// </summary>
/// <remarks>
/// <para>
/// A hole's expression text is what [CallerArgumentExpression] passes: the source text of the expression without the parentheses around
/// it, <c>checked(...)</c>, <c>unchecked(...)</c> and the null-forgiving <c>!</c>, and without the comments and whitespace around it.
/// </para>
/// <para>
/// A literal is its value with escapes resolved and braces not doubled. <c>$"a" + $"b"</c> and parentheses around the whole text are read
/// as the compiler reads them; anything else (a string added to an interpolated string, a conditional) is no interpolated string handler
/// conversion and has no parts.
/// </para>
/// <para>
/// Which holes are one argument is decided by <see cref="MsgIdShape"/> from these texts alone (the same name and cast), as at run time;
/// whether holes joined by name bind the same symbols is the analyzer's check (SGT0009), which needs a semantic model.
/// </para>
/// </remarks>
internal static class SyntaxParts
{
    /// <summary>
    /// Gets the parts of an interpolated string written as an argument.
    /// </summary>
    /// <param name="text">The argument's expression.</param>
    /// <param name="evaluateAlignment">
    /// Evaluates an alignment that is not an integer literal, such as a named constant (the generator asks the semantic model). Without it,
    /// or when it returns <see langword="null"/>, such an alignment is keyed by its source text (<see cref="GetUnknownAlignment"/>): the
    /// msgid, which has no alignments, is still right, and holes of one expression are one argument when their alignments are written
    /// alike; only the indexed format is not the runtime's.
    /// </param>
    /// <param name="holes">The list the hole syntax is added to, in order, or <see langword="null"/>.</param>
    /// <returns>The parts, or <see langword="null"/> when the expression is not an interpolated string.</returns>
    public static List<MsgIdPart>? TryGetParts(ExpressionSyntax text, Func<ExpressionSyntax, int?>? evaluateAlignment, List<InterpolationSyntax>? holes)
    {
        var parts = new List<MsgIdPart>();
        return TryAdd(text, parts, evaluateAlignment, holes) ? parts : null;
    }

    /// <summary>
    /// Gets the source text of a hole's expression as [CallerArgumentExpression] passes it.
    /// </summary>
    /// <param name="expression">The expression of the hole.</param>
    /// <returns>The text.</returns>
    public static string GetCallerArgumentExpression(ExpressionSyntax expression)
    {
        while (true)
        {
            switch (expression)
            {
                case ParenthesizedExpressionSyntax parenthesized:
                    expression = parenthesized.Expression;
                    continue;
                case CheckedExpressionSyntax checkedExpression:
                    expression = checkedExpression.Expression;
                    continue;
                case PostfixUnaryExpressionSyntax postfix when postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                    expression = postfix.Operand;
                    continue;
                default:
                    return expression.ToString();
            }
        }
    }

    /// <summary>
    /// Gets the stand-in value of an alignment that cannot be evaluated without a semantic model: a number below -1,000,000,000, which no
    /// real alignment has (.NET rejects alignments of a million and more), derived from the alignment's source text without whitespace, so
    /// the same text gives the same value in every text of a call.
    /// </summary>
    /// <param name="alignment">The alignment's expression.</param>
    /// <returns>The stand-in value.</returns>
    public static int GetUnknownAlignment(ExpressionSyntax alignment)
    {
        // FNV-1a, stable across processes, unlike string.GetHashCode.
        var hash = 2166136261u;
        foreach (var character in alignment.ToString())
        {
            if (!char.IsWhiteSpace(character))
            {
                hash = unchecked((hash ^ character) * 16777619u);
            }
        }

        return int.MinValue + (int)(hash % 1_000_000_000u);
    }

    private static bool TryAdd(ExpressionSyntax expression, List<MsgIdPart> parts, Func<ExpressionSyntax, int?>? evaluateAlignment, List<InterpolationSyntax>? holes)
    {
        switch (expression)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                return TryAdd(parenthesized.Expression, parts, evaluateAlignment, holes);
            case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.AddExpression) && IsInterpolation(binary.Left) && IsInterpolation(binary.Right):
                return TryAdd(binary.Left, parts, evaluateAlignment, holes) && TryAdd(binary.Right, parts, evaluateAlignment, holes);
            case InterpolatedStringExpressionSyntax interpolated:
                var isRaw = IsRaw(interpolated);
                foreach (var content in interpolated.Contents)
                {
                    switch (content)
                    {
                        case InterpolatedStringTextSyntax literal:
                            // ValueText resolves escapes but keeps {{ and }} doubled in $"..." and $@"..."; raw strings write braces single.
                            var value = literal.TextToken.ValueText;
                            if (!isRaw)
                            {
                                value = value.Replace("{{", "{").Replace("}}", "}");
                            }

                            if (value.Length != 0)
                            {
                                parts.Add(MsgIdPart.Literal(value));
                            }

                            break;
                        case InterpolationSyntax hole:
                            var alignment = 0;
                            if (hole.AlignmentClause is { } clause)
                            {
                                alignment = ReadInteger(clause.Value) ?? evaluateAlignment?.Invoke(clause.Value) ?? GetUnknownAlignment(clause.Value);
                            }

                            parts.Add(MsgIdPart.Hole(GetCallerArgumentExpression(hole.Expression), alignment, hole.FormatClause?.FormatStringToken.ValueText));
                            holes?.Add(hole);
                            break;
                    }
                }

                return true;
            default:
                return false;
        }
    }

    private static bool IsInterpolation(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        return expression is InterpolatedStringExpressionSyntax
            || (expression is BinaryExpressionSyntax binary && binary.IsKind(SyntaxKind.AddExpression) && IsInterpolation(binary.Left) && IsInterpolation(binary.Right));
    }

    private static bool IsRaw(InterpolatedStringExpressionSyntax interpolated)
    {
        var start = interpolated.StringStartToken;
        return start.IsKind(SyntaxKind.InterpolatedSingleLineRawStringStartToken) || start.IsKind(SyntaxKind.InterpolatedMultiLineRawStringStartToken);
    }

    private static int? ReadInteger(ExpressionSyntax expression)
    {
        switch (expression)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                return ReadInteger(parenthesized.Expression);
            case LiteralExpressionSyntax literal when literal.Token.Value is int value:
                return value;
            case PrefixUnaryExpressionSyntax unary when unary.IsKind(SyntaxKind.UnaryMinusExpression) && ReadInteger(unary.Operand) is { } value:
                return -value;
            case PrefixUnaryExpressionSyntax unary when unary.IsKind(SyntaxKind.UnaryPlusExpression):
                return ReadInteger(unary.Operand);
            default:
                return null;
        }
    }
}
