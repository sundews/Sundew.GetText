// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CallSyntax.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Analysis;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Reads calls and the functions around them from syntax alone: which argument is the context, the text, the plural text and the count.
/// Depends on Roslyn's syntax only, so the extractor can link it.
/// </summary>
internal static class CallSyntax
{
    /// <summary>The domain.</summary>
    public const string Domain = "domain";

    /// <summary>The context.</summary>
    public const string Context = "context";

    /// <summary>The text.</summary>
    public const string Text = "text";

    /// <summary>The plural text.</summary>
    public const string PluralText = "pluralText";

    /// <summary>The count.</summary>
    public const string Count = "count";

    /// <summary>The params arguments.</summary>
    public const string Arguments = "args";

    /// <summary>
    /// Gets the name of the method an invocation calls.
    /// </summary>
    /// <param name="expression">The invocation's expression.</param>
    /// <param name="receiver">What the method is called on, if anything.</param>
    /// <returns>The name, or <see langword="null"/> when the expression has none.</returns>
    public static string? GetMethodName(ExpressionSyntax expression, out ExpressionSyntax? receiver)
    {
        receiver = null;
        switch (expression)
        {
            case IdentifierNameSyntax identifier:
                return identifier.Identifier.ValueText;
            case GenericNameSyntax generic:
                return generic.Identifier.ValueText;
            case MemberAccessExpressionSyntax memberAccess:
                receiver = memberAccess.Expression;
                return memberAccess.Name.Identifier.ValueText;
            case MemberBindingExpressionSyntax memberBinding:
                receiver = (memberBinding.Parent?.Parent as ConditionalAccessExpressionSyntax)?.Expression;
                return memberBinding.Name.Identifier.ValueText;
            default:
                return null;
        }
    }

    /// <summary>
    /// Determines whether a method is called on <see cref="string"/>: <c>string.Format(...)</c> and <c>String.Format(...)</c> are not
    /// LocalizationManager.Format.
    /// </summary>
    /// <param name="receiver">What the method is called on, if anything.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    public static bool IsStringType(ExpressionSyntax? receiver)
    {
        return receiver is PredefinedTypeSyntax
            || receiver is IdentifierNameSyntax { Identifier.ValueText: "String" }
            || (receiver is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "String" } memberAccess && memberAccess.Expression.ToString() is "System" or "global::System");
    }

    /// <summary>
    /// Gets the names and values of arguments.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The arguments, in order.</returns>
    public static List<(string? Name, ExpressionSyntax Expression)> GetArguments(SeparatedSyntaxList<ArgumentSyntax> arguments)
    {
        return arguments.Select(x => (x.NameColon?.Name.Identifier.ValueText, x.Expression)).ToList();
    }

    /// <summary>
    /// Binds arguments to the parameters of a known method.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <param name="parameters">The parameter names, by position.</param>
    /// <param name="minimum">The least number of arguments.</param>
    /// <param name="hasParams">Whether the method takes params arguments after the parameters; they are bound as <see cref="Arguments"/>.</param>
    /// <returns>The values by parameter name, or <see langword="null"/> when the arguments do not fit.</returns>
    public static Dictionary<string, ExpressionSyntax>? Bind(SeparatedSyntaxList<ArgumentSyntax> arguments, string[] parameters, int minimum, bool hasParams)
    {
        // A positional argument is its parameter's by its index, also after named ones: C# allows it there only when the named ones before it
        // are in their own positions.
        var bound = new Dictionary<string, ExpressionSyntax>(StringComparer.Ordinal);
        for (var index = 0; index < arguments.Count; index++)
        {
            var argument = arguments[index];
            if (argument.NameColon != null)
            {
                bound[argument.NameColon.Name.Identifier.ValueText] = argument.Expression;
                continue;
            }

            if (index < parameters.Length)
            {
                bound[parameters[index]] = argument.Expression;
                continue;
            }

            if (!hasParams)
            {
                return null;
            }

            bound[Arguments] = argument.Expression;
        }

        return arguments.Count >= minimum ? bound : null;
    }

    /// <summary>
    /// Binds the arguments of a method known only by the shape of its shorthand.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <param name="parameters">The shape's parameter names, by position.</param>
    /// <returns>The values by parameter name; a parameter that cannot be told is missing.</returns>
    public static Dictionary<string, ExpressionSyntax> BindShape(IReadOnlyList<(string? Name, ExpressionSyntax Expression)> arguments, string[] parameters)
    {
        // A call to a method known only by its shape (the shorthand itself, or an alias declared elsewhere). A name of the shape gives that
        // parameter. Up to the last positional argument, every argument is in its own position, so the others get the shape's parameter there,
        // also one with a name the shape does not have. When the names contradict the shape's positions, the method orders its parameters
        // differently: then only a single positional argument for a single parameter left can be told.
        var bound = new Dictionary<string, ExpressionSyntax>(StringComparer.Ordinal);
        var lastPositional = arguments.Count - 1;
        while (lastPositional >= 0 && arguments[lastPositional].Name != null)
        {
            lastPositional--;
        }

        var isShapeOrder = true;
        for (var index = 0; index < arguments.Count; index++)
        {
            var (name, expression) = arguments[index];
            var named = name is null ? -1 : IndexOf(parameters, name);
            if (named >= 0)
            {
                bound[parameters[named]] = expression;
                isShapeOrder &= index < lastPositional ? named == index : named > lastPositional;
            }
        }

        if (isShapeOrder)
        {
            for (var index = 0; index <= lastPositional && index < parameters.Length; index++)
            {
                if (!bound.ContainsKey(parameters[index]))
                {
                    bound.Add(parameters[index], arguments[index].Expression);
                }
            }

            return bound;
        }

        var free = parameters.Where(x => !bound.ContainsKey(x)).ToList();
        var positional = arguments.Where(x => x.Name is null).ToList();
        if (free.Count == 1 && positional.Count == 1)
        {
            bound[free[0]] = positional[0].Expression;
        }

        return bound;
    }

    /// <summary>
    /// Determines whether a call is the form of the localization manager, which takes a domain, and not that of a catalog.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <param name="managerParameters">The parameters of the manager's method.</param>
    /// <param name="catalogParameters">The parameters of the catalog's method.</param>
    /// <returns><see langword="true"/> for the form of the manager.</returns>
    public static bool IsManagerForm(SeparatedSyntaxList<ArgumentSyntax> arguments, string[] managerParameters, string[] catalogParameters)
    {
        // LocalizationManager.GetString(domain, text) and ICatalog.GetString(text, params args) look alike: the manager form when the domain
        // is named, or when the call fits the manager form and not the catalog form, or fits both and its first argument is not a string (a
        // domain is written as Texts.Domain or a constant), else the catalog form, whose domain is the project's.
        return arguments.Any(x => x.NameColon?.Name.Identifier.ValueText == Domain)
            || (Fits(arguments, managerParameters, false) && (!Fits(arguments, catalogParameters, true) || !IsLiteralLike(arguments[0].Expression)));
    }

    /// <summary>
    /// Determines whether C# allows a call for the given parameters.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <param name="parameters">The parameter names, by position.</param>
    /// <param name="hasParams">Whether the method takes params arguments after the parameters.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool Fits(SeparatedSyntaxList<ArgumentSyntax> arguments, string[] parameters, bool hasParams)
    {
        // Whether C# allows the call for these parameters: every parameter is given, none twice, each name is a parameter's, and a named
        // argument before a positional one is in its own position.
        var given = new HashSet<string>(StringComparer.Ordinal);
        var lastPositional = arguments.LastIndexOf(x => x.NameColon is null);
        for (var index = 0; index < arguments.Count; index++)
        {
            var name = arguments[index].NameColon?.Name.Identifier.ValueText;
            var parameter = name is null ? Math.Min(index, parameters.Length) : name == Arguments ? parameters.Length : IndexOf(parameters, name);
            if (parameter < 0 || (parameter == parameters.Length && !hasParams) || (index < lastPositional && parameter != Math.Min(index, parameters.Length)))
            {
                return false;
            }

            if (parameter < parameters.Length && !given.Add(parameters[parameter]))
            {
                return false;
            }
        }

        return given.Count == parameters.Length;
    }

    /// <summary>
    /// Gets the shape of a method of the localization manager or of a catalog.
    /// </summary>
    /// <param name="name">The method name.</param>
    /// <returns>The shorthand it is like, and its parameters in each form, or <see langword="null"/> for another method.</returns>
    public static (AliasKind Kind, string[] ManagerParameters, string[]? CatalogParameters)? GetManagerShape(string name)
    {
        return name switch
        {
            "Text" => (AliasKind.L, new[] { Domain, Text }, null),
            "Particular" => (AliasKind.LC, new[] { Domain, Context, Text }, null),
            "Plural" => (AliasKind.LN, new[] { Domain, Text, PluralText, Count }, null),
            "ParticularPlural" => (AliasKind.LNC, new[] { Domain, Context, Text, PluralText, Count }, null),
            "GetString" => (AliasKind.L, new[] { Domain, Text }, new[] { Text }),
            "GetParticularString" => (AliasKind.LC, new[] { Domain, Context, Text }, new[] { Context, Text }),
            "GetPluralString" => (AliasKind.LN, new[] { Domain, Text, PluralText, Count }, new[] { Text, PluralText, "n" }),
            "GetParticularPluralString" => (AliasKind.LNC, new[] { Domain, Context, Text, PluralText, Count }, new[] { Context, Text, PluralText, "n" }),
            _ => null,
        };
    }

    /// <summary>
    /// Gets the position of a name.
    /// </summary>
    /// <param name="names">The names.</param>
    /// <param name="name">The name.</param>
    /// <returns>The position, or -1.</returns>
    public static int IndexOf(IReadOnlyList<string> names, string name)
    {
        for (var index = 0; index < names.Count; index++)
        {
            if (string.Equals(names[index], name, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>
    /// Removes the parentheses and the null-forgiving operators around an expression.
    /// </summary>
    /// <param name="expression">The expression.</param>
    /// <returns>The expression inside them.</returns>
    public static ExpressionSyntax Unwrap(ExpressionSyntax expression)
    {
        while (true)
        {
            switch (expression)
            {
                case ParenthesizedExpressionSyntax parenthesized:
                    expression = parenthesized.Expression;
                    continue;
                case PostfixUnaryExpressionSyntax postfix when postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                    expression = postfix.Operand;
                    continue;
                default:
                    return expression;
            }
        }
    }

    /// <summary>
    /// Determines whether an expression is a string written in the call: a literal, an interpolated string or several of them added.
    /// </summary>
    /// <param name="expression">The expression.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    public static bool IsLiteralLike(ExpressionSyntax expression)
    {
        return expression switch
        {
            LiteralExpressionSyntax literal => literal.IsKind(SyntaxKind.StringLiteralExpression),
            InterpolatedStringExpressionSyntax => true,
            ParenthesizedExpressionSyntax parenthesized => IsLiteralLike(parenthesized.Expression),
            BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.AddExpression) => IsLiteralLike(binary.Left) && IsLiteralLike(binary.Right),
            _ => false,
        };
    }

    /// <summary>
    /// Gets the parameters of a method, local function, lambda or anonymous method.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>The parameters; none for another node.</returns>
    public static IEnumerable<ParameterSyntax> GetParameters(SyntaxNode node)
    {
        return node switch
        {
            BaseMethodDeclarationSyntax method => method.ParameterList.Parameters,
            LocalFunctionStatementSyntax localFunction => localFunction.ParameterList.Parameters,
            ParenthesizedLambdaExpressionSyntax lambda => lambda.ParameterList.Parameters,
            SimpleLambdaExpressionSyntax lambda => new[] { lambda.Parameter },
            AnonymousMethodExpressionSyntax { ParameterList: { } parameterList } => parameterList.Parameters,
            _ => Array.Empty<ParameterSyntax>(),
        };
    }

    /// <summary>
    /// Gets the name of a method or local function.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>The name, or <see langword="null"/> for another node.</returns>
    public static string? GetFunctionName(SyntaxNode node)
    {
        return node switch
        {
            MethodDeclarationSyntax method => method.Identifier.ValueText,
            LocalFunctionStatementSyntax localFunction => localFunction.Identifier.ValueText,
            _ => null,
        };
    }

    /// <summary>
    /// Gets the last name of a name or member access.
    /// </summary>
    /// <param name="expression">The expression.</param>
    /// <returns>The name, or <see langword="null"/> for another expression.</returns>
    public static string? GetLastName(ExpressionSyntax expression)
    {
        return expression switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            GenericNameSyntax generic => generic.Identifier.ValueText,
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
            AliasQualifiedNameSyntax aliasQualified => aliasQualified.Name.Identifier.ValueText,
            QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
            _ => null,
        };
    }
}
