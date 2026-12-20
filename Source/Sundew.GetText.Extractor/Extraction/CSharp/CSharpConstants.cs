// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CSharpConstants.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction.CSharp;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// The string constants of a project, read from syntax: <c>const string</c> fields, keyed by the simple name of their type and their name,
/// and local constants, keyed by the block that declares them. A name resolves as C# scopes it, as far as syntax tells: a simple name to a
/// local constant of an enclosing block, else to a constant field of an enclosing type or its base types; <c>Type.Name</c> to a constant of
/// a type of that name. Anything else (<c>{document.Title}</c>, a parameter, a property) is not a constant, also when a constant of that
/// simple name exists elsewhere. A key declared twice with different values is ambiguous and not used. Folds constant string expressions
/// as the compiler does.
/// </summary>
internal sealed class CSharpConstants
{
    private readonly Dictionary<(string Type, string Name), string?> fields = new Dictionary<(string Type, string Name), string?>();
    private readonly Dictionary<SyntaxNode, Dictionary<string, string?>> locals = new Dictionary<SyntaxNode, Dictionary<string, string?>>();
    private readonly Dictionary<string, HashSet<string>> baseTypes = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

    /// <summary>
    /// Reads the constants of a project's syntax trees.
    /// </summary>
    /// <param name="trees">The trees.</param>
    /// <returns>The constants.</returns>
    public static CSharpConstants Read(IEnumerable<SyntaxTree> trees)
    {
        var constants = new CSharpConstants();
        var declarations = new List<VariableDeclaratorSyntax>();
        foreach (var tree in trees)
        {
            foreach (var node in tree.GetRoot().DescendantNodes())
            {
                if (node is TypeDeclarationSyntax type && type.BaseList != null)
                {
                    constants.AddBaseTypes(type);
                }

                var declaration = node switch
                {
                    FieldDeclarationSyntax field when field.Modifiers.Any(SyntaxKind.ConstKeyword) => field.Declaration,
                    LocalDeclarationStatementSyntax local when local.IsConst => local.Declaration,
                    _ => null,
                };

                if (declaration != null && IsStringType(declaration.Type))
                {
                    declarations.AddRange(declaration.Variables.Where(x => x.Initializer != null));
                }
            }
        }

        // Constants may refer to each other in any order: fold until nothing changes.
        var pending = declarations;
        var changed = true;
        while (changed && pending.Count > 0)
        {
            changed = false;
            var next = new List<VariableDeclaratorSyntax>();
            foreach (var declarator in pending)
            {
                var value = constants.Evaluate(declarator.Initializer!.Value);
                if (value is null)
                {
                    next.Add(declarator);
                    continue;
                }

                constants.Add(declarator, value);
                changed = true;
            }

            pending = next;
        }

        return constants;
    }

    /// <summary>
    /// Determines whether an expression is a name (an identifier or a member access), which may be a variable or a constant from
    /// elsewhere.
    /// </summary>
    /// <param name="expression">The expression.</param>
    /// <returns><see langword="true"/> for a name.</returns>
    public static bool IsName(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        return expression is IdentifierNameSyntax || (expression is MemberAccessExpressionSyntax memberAccess && memberAccess.IsKind(SyntaxKind.SimpleMemberAccessExpression));
    }

    /// <summary>
    /// Evaluates a constant string expression: literals, <c>$"..."</c> without holes or with constant string holes, <c>+</c> of these,
    /// <c>nameof</c>, parentheses and the names of the project's constants.
    /// </summary>
    /// <param name="expression">The expression.</param>
    /// <returns>The value, or <see langword="null"/> when it is not a constant known from syntax.</returns>
    public string? Evaluate(ExpressionSyntax expression)
    {
        switch (expression)
        {
            case LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.StringLiteralExpression):
                return literal.Token.ValueText;
            case ParenthesizedExpressionSyntax parenthesized:
                return this.Evaluate(parenthesized.Expression);
            case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.AddExpression):
                var left = this.Evaluate(binary.Left);
                var right = left is null ? null : this.Evaluate(binary.Right);
                return left is null || right is null ? null : left + right;
            case InterpolatedStringExpressionSyntax interpolated:
                return this.EvaluateInterpolated(interpolated);
            case InvocationExpressionSyntax invocation when invocation.Expression is IdentifierNameSyntax { Identifier.ValueText: "nameof" } && invocation.ArgumentList.Arguments.Count == 1:
                return GetLastName(invocation.ArgumentList.Arguments[0].Expression);
            case IdentifierNameSyntax identifier:
                return this.GetInScope(identifier, identifier.Identifier.ValueText);
            case MemberAccessExpressionSyntax memberAccess when memberAccess.IsKind(SyntaxKind.SimpleMemberAccessExpression):
                var typeName = GetLastName(memberAccess.Expression);
                return typeName is null ? null : this.GetField(typeName, memberAccess.Name.Identifier.ValueText, new HashSet<string>(StringComparer.Ordinal));
            default:
                return null;
        }
    }

    private static string? GetLastName(ExpressionSyntax expression)
    {
        return expression switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
            GenericNameSyntax generic => generic.Identifier.ValueText,
            QualifiedNameSyntax qualified => GetLastName(qualified.Right),
            AliasQualifiedNameSyntax aliased => GetLastName(aliased.Name),
            _ => null,
        };
    }

    private static bool IsStringType(TypeSyntax type)
    {
        return (type is PredefinedTypeSyntax predefined && predefined.Keyword.IsKind(SyntaxKind.StringKeyword))
            || (type is IdentifierNameSyntax { Identifier.ValueText: "String" })
            || (type is QualifiedNameSyntax { Right.Identifier.ValueText: "String" });
    }

    private static void Add<TKey>(Dictionary<TKey, string?> values, TKey key, string value)
        where TKey : notnull
    {
        if (values.TryGetValue(key, out var existing) && !string.Equals(existing, value, StringComparison.Ordinal))
        {
            values[key] = null;
            return;
        }

        values[key] = value;
    }

    private void Add(VariableDeclaratorSyntax declarator, string value)
    {
        var name = declarator.Identifier.ValueText;
        var local = declarator.FirstAncestorOrSelf<LocalDeclarationStatementSyntax>();
        if (local?.Parent != null)
        {
            // The block that declares it; a top-level statement's constant is seen by the whole file.
            var block = local.Parent is GlobalStatementSyntax global ? global.Parent! : local.Parent;
            if (!this.locals.TryGetValue(block, out var scope))
            {
                scope = new Dictionary<string, string?>(StringComparer.Ordinal);
                this.locals.Add(block, scope);
            }

            Add(scope, name, value);
            return;
        }

        var type = declarator.FirstAncestorOrSelf<BaseTypeDeclarationSyntax>();
        if (type != null)
        {
            Add(this.fields, (type.Identifier.ValueText, name), value);
        }
    }

    private void AddBaseTypes(TypeDeclarationSyntax type)
    {
        if (!this.baseTypes.TryGetValue(type.Identifier.ValueText, out var names))
        {
            names = new HashSet<string>(StringComparer.Ordinal);
            this.baseTypes.Add(type.Identifier.ValueText, names);
        }

        foreach (var baseType in type.BaseList!.Types)
        {
            var name = GetLastName(baseType.Type);
            if (name != null)
            {
                names.Add(name);
            }
        }
    }

    private string? GetInScope(SyntaxNode node, string name)
    {
        foreach (var ancestor in node.Ancestors())
        {
            if (this.locals.TryGetValue(ancestor, out var scope) && scope.TryGetValue(name, out var local))
            {
                return local;
            }

            if (ancestor is BaseTypeDeclarationSyntax type)
            {
                var value = this.GetField(type.Identifier.ValueText, name, new HashSet<string>(StringComparer.Ordinal));
                if (value != null || this.fields.ContainsKey((type.Identifier.ValueText, name)))
                {
                    return value;
                }
            }
        }

        return null;
    }

    private string? GetField(string type, string name, HashSet<string> visited)
    {
        if (this.fields.TryGetValue((type, name), out var value))
        {
            return value;
        }

        if (visited.Add(type) && this.baseTypes.TryGetValue(type, out var bases))
        {
            foreach (var baseType in bases)
            {
                var inherited = this.GetField(baseType, name, visited);
                if (inherited != null)
                {
                    return inherited;
                }
            }
        }

        return null;
    }

    private string? EvaluateInterpolated(InterpolatedStringExpressionSyntax interpolated)
    {
        var isRaw = interpolated.StringStartToken.IsKind(SyntaxKind.InterpolatedSingleLineRawStringStartToken)
            || interpolated.StringStartToken.IsKind(SyntaxKind.InterpolatedMultiLineRawStringStartToken);
        var builder = new StringBuilder();
        foreach (var content in interpolated.Contents)
        {
            switch (content)
            {
                case InterpolatedStringTextSyntax text:
                    var value = text.TextToken.ValueText;
                    builder.Append(isRaw ? value : value.Replace("{{", "{", StringComparison.Ordinal).Replace("}}", "}", StringComparison.Ordinal));
                    break;
                case InterpolationSyntax hole:
                    if (hole.AlignmentClause != null || hole.FormatClause != null)
                    {
                        return null;
                    }

                    var holeValue = this.Evaluate(hole.Expression);
                    if (holeValue is null)
                    {
                        return null;
                    }

                    builder.Append(holeValue);
                    break;
            }
        }

        return builder.ToString();
    }
}
