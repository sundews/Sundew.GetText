// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AliasDeclaration.cs" company="Sundews">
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
/// A declaration of an alias in the project: a method or local function of that name whose body calls the shorthand, a manager or
/// catalog method or another alias, with how its parameters reach the call of its body that <see cref="AliasReader"/> chose.
/// </summary>
internal sealed class AliasDeclaration
{
    private readonly Dictionary<string, string> roles = new Dictionary<string, string>(StringComparer.Ordinal);
    private readonly HashSet<string> passedOn = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>
    /// Initializes a new instance of the <see cref="AliasDeclaration"/> class.
    /// </summary>
    /// <param name="name">The name of the alias.</param>
    /// <param name="node">The method or local function.</param>
    public AliasDeclaration(string name, SyntaxNode node)
    {
        this.Parameters = CallSyntax.GetParameters(node).ToList();
        this.ContainingType = node.Ancestors().OfType<BaseTypeDeclarationSyntax>().FirstOrDefault()?.Identifier.ValueText ?? string.Empty;
        this.IsExtension = this.Parameters.Count > 0 && this.Parameters[0].Modifiers.Any(x => x.IsKind(SyntaxKind.ThisKeyword));
        this.IsStatic = node is MethodDeclarationSyntax method && method.Modifiers.Any(x => x.IsKind(SyntaxKind.StaticKeyword));
        var hasParams = this.Parameters.Count > 0 && this.Parameters[this.Parameters.Count - 1].Modifiers.Any(x => x.IsKind(SyntaxKind.ParamsKeyword));
        this.Minimum = this.Parameters.Count(x => !IsOptional(x));
        this.Maximum = hasParams ? int.MaxValue : this.Parameters.Count;
        this.Display = (this.ContainingType.Length > 0 ? this.ContainingType + "." : string.Empty) + name + "(" + string.Join(", ", this.Parameters.Select(x => (x.Type + " " + x.Identifier.ValueText).Trim())) + ")";
    }

    /// <summary>
    /// Gets the parameters.
    /// </summary>
    public List<ParameterSyntax> Parameters { get; }

    /// <summary>
    /// Gets the name of the type that declares it, or an empty string.
    /// </summary>
    public string ContainingType { get; }

    /// <summary>
    /// Gets a value indicating whether it is an extension method.
    /// </summary>
    public bool IsExtension { get; }

    /// <summary>
    /// Gets a value indicating whether it is a static method, which is called on its type and never on an object.
    /// </summary>
    public bool IsStatic { get; }

    /// <summary>
    /// Gets the least number of arguments it takes.
    /// </summary>
    public int Minimum { get; }

    /// <summary>
    /// Gets the most arguments it takes.
    /// </summary>
    public int Maximum { get; }

    /// <summary>
    /// Gets how it is shown in messages.
    /// </summary>
    public string Display { get; }

    /// <summary>
    /// Gets the shape of the shorthand or alias its body passes its parameters to, or <see langword="null"/> when its body calls only catalog
    /// methods or gives a manager method no domain of its own.
    /// </summary>
    public AliasKind? BodyKind { get; private set; }

    /// <summary>
    /// Gets a value indicating whether its texts reach a catalog method, which may format them with arguments of its own.
    /// </summary>
    public bool CallsCatalog { get; private set; } = true;

    /// <summary>
    /// Gets the context, text and plural text its body passes that are not its parameters.
    /// </summary>
    public List<(string Role, ExpressionSyntax Value)> Fixed { get; } = new List<(string Role, ExpressionSyntax Value)>();

    /// <summary>
    /// Gets a value indicating whether its texts reach a wrapper of a referenced assembly, so that it is none of the project's own.
    /// </summary>
    public bool IsReferenced { get; private set; }

    /// <summary>
    /// Gets what tells its overloads apart: the body's shape, which parameters are the context, the text and the plural text, and what it fixes.
    /// The count is not extracted, so overloads may take it from different parameters.
    /// </summary>
    public string Signature => this.BodyKind + "|" + string.Join(",", this.Parameters.Select((x, i) => (Position: i, Role: this.roles.TryGetValue(x.Identifier.ValueText, out var role) ? role : CallSyntax.Count)).Where(x => x.Role != CallSyntax.Count).Select(x => x.Position + ":" + x.Role)) + "|" + string.Join(",", this.Fixed.Select(x => x.Role));

    /// <summary>
    /// Sets the call of the body that tells the roles of the parameters.
    /// </summary>
    /// <param name="body">The call.</param>
    public void SetBody(AliasBody body)
    {
        this.BodyKind = body.Kind;
        this.CallsCatalog = body.CallsCatalog;
        this.IsReferenced = body.IsReferenced;
        foreach (var argument in body.Arguments)
        {
            if (this.GetPassedParameter(argument.Value) is { } parameter)
            {
                this.roles[parameter] = argument.Key;
            }
            else if (argument.Key != CallSyntax.Count)
            {
                this.Fixed.Add((argument.Key, argument.Value));
            }
        }

        this.Fixed.AddRange(body.Fixed);
        this.passedOn.UnionWith(body.Invocation.ArgumentList.Arguments.Select(x => this.GetPassedParameter(x.Expression)).OfType<string>());
    }

    /// <summary>
    /// Determines whether a call of the body passes on nothing but parameters as the context, the text and the plural text, to the shape the
    /// alias is declared as. The other calls of a body may be special cases, such as one for a context that is not given.
    /// </summary>
    /// <param name="body">The call.</param>
    /// <param name="kind">The shape the alias is declared as.</param>
    /// <returns><see langword="true"/> if it does.</returns>
    public bool IsPassedOnBy(AliasBody body, AliasKind kind)
    {
        return body.Kind == kind && body.Fixed.Count == 0 && this.PassesText(body) && body.Arguments.All(x => x.Key == CallSyntax.Count || this.GetPassedParameter(x.Value) != null);
    }

    /// <summary>
    /// Determines whether the text a call of the body passes is a parameter.
    /// </summary>
    /// <param name="body">The call.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    public bool PassesText(AliasBody body)
    {
        return body.Arguments.TryGetValue(CallSyntax.Text, out var text) && this.GetPassedParameter(text) != null;
    }

    /// <summary>
    /// Determines whether the call of the body that tells the roles is given a parameter.
    /// </summary>
    /// <param name="parameter">The name of the parameter.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    public bool PassesOn(string parameter)
    {
        return this.passedOn.Contains(parameter);
    }

    /// <summary>
    /// Determines whether the alias can say what a call looks up: its body fixes no part and has the shape the alias is declared as.
    /// </summary>
    /// <param name="kind">The shape the alias is declared as.</param>
    /// <returns><see langword="true"/> if it can.</returns>
    public bool CanBeRead(AliasKind kind)
    {
        return this.BodyKind is null || (this.Fixed.Count == 0 && this.BodyKind == kind);
    }

    /// <summary>
    /// Gets the role of each parameter: what the body passes it as, or the shape's by position when the body does not tell.
    /// </summary>
    /// <param name="kind">The shape the alias is declared as.</param>
    /// <returns>The roles by position; <see langword="null"/> for a parameter without one.</returns>
    public string?[] GetRoles(AliasKind kind)
    {
        var shape = Aliases.GetParameters(kind);
        return this.Parameters.Select((x, i) => this.BodyKind is null
            ? (i < shape.Length ? shape[i] : null)
            : this.roles.TryGetValue(x.Identifier.ValueText, out var role) ? role : null).ToArray();
    }

    /// <summary>
    /// Gets the arguments of a call when it fits the declaration.
    /// </summary>
    /// <param name="invocation">The call.</param>
    /// <param name="receiver">What the method is called on, if anything.</param>
    /// <param name="arguments">The arguments; the receiver first when it is an extension method called on it.</param>
    /// <returns><see langword="true"/> when the call fits.</returns>
    public bool TryGetArguments(InvocationExpressionSyntax invocation, ExpressionSyntax? receiver, out List<(string? Name, ExpressionSyntax Expression)> arguments)
    {
        // An extension called on its receiver ("Open".Tr()) gets the receiver as its first argument; called through its type, it does not.
        arguments = CallSyntax.GetArguments(invocation.ArgumentList.Arguments);
        if (this.IsExtension && receiver != null && CallSyntax.GetLastName(receiver) != this.ContainingType)
        {
            arguments.Insert(0, (null, receiver));
        }

        if (arguments.Count < this.Minimum || arguments.Count > this.Maximum)
        {
            return false;
        }

        // A string written in the call is no number, which tells apart overloads that take their parameters in another order.
        var names = this.Parameters.Select(x => x.Identifier.ValueText).ToList();
        for (var position = 0; position < arguments.Count; position++)
        {
            var (name, expression) = arguments[position];
            var index = name is null ? position : names.IndexOf(name);
            if (index >= 0 && index < names.Count && CallSyntax.IsLiteralLike(expression) && IsOtherThanStringTypeSyntax(this.Parameters[index].Type))
            {
                return false;
            }
        }

        // Every name is a parameter's, no parameter is given twice, and every one without a default is given.
        var given = arguments.Where((x, i) => x.Name != null || i < names.Count).Select((x, i) => x.Name ?? names[i]).ToList();
        return given.All(names.Contains) && given.Distinct(StringComparer.Ordinal).Count() == given.Count
            && this.Parameters.All(x => IsOptional(x) || given.Contains(x.Identifier.ValueText));
    }

    /// <summary>
    /// Binds the arguments of a call to the roles its body gives the parameters.
    /// </summary>
    /// <param name="arguments">The arguments, as <see cref="TryGetArguments"/> gives them.</param>
    /// <param name="kind">The shape the alias is declared as, for a body that does not tell the roles.</param>
    /// <returns>The values by role.</returns>
    public Dictionary<string, ExpressionSyntax> BindByRoles(List<(string? Name, ExpressionSyntax Expression)> arguments, AliasKind kind)
    {
        // Each argument to its parameter (by its index, as in Bind, or name), and each parameter to its role.
        var bound = new Dictionary<string, ExpressionSyntax>(StringComparer.Ordinal);
        var parameterRoles = this.GetRoles(kind);
        for (var position = 0; position < arguments.Count; position++)
        {
            var (name, expression) = arguments[position];
            var index = name is null ? position : this.Parameters.FindIndex(x => x.Identifier.ValueText == name);
            if (index >= 0 && index < parameterRoles.Length && parameterRoles[index] is { } role)
            {
                bound[role] = expression;
            }
        }

        // A context that is not given is its parameter's default.
        for (var index = 0; index < parameterRoles.Length; index++)
        {
            if (this.Parameters[index].Default is { } defaultValue && parameterRoles[index] == CallSyntax.Context && !bound.ContainsKey(CallSyntax.Context))
            {
                bound.Add(CallSyntax.Context, defaultValue.Value);
            }
        }

        return bound;
    }

    /// <summary>
    /// Determines whether the parameters that take its text and plural text are strings: then an interpolated string is formatted before the call.
    /// </summary>
    /// <param name="shape">The parameters of the shape the alias is declared as.</param>
    /// <returns><see langword="true"/> if they are.</returns>
    public bool TakesStrings(string[] shape)
    {
        var textParameters = this.BodyKind != null
            ? this.Parameters.Where(x => this.roles.TryGetValue(x.Identifier.ValueText, out var role) && role is CallSyntax.Text or CallSyntax.PluralText).ToList()
            : shape.Select((x, i) => (Role: x, Index: i)).Where(x => x.Role is CallSyntax.Text or CallSyntax.PluralText && x.Index < this.Parameters.Count).Select(x => this.Parameters[x.Index]).ToList();
        return textParameters.Count > 0 && textParameters.All(x => IsStringTypeSyntax(x.Type));
    }

    private static bool IsOptional(ParameterSyntax parameter)
    {
        return parameter.Default != null || parameter.Modifiers.Any(x => x.IsKind(SyntaxKind.ParamsKeyword));
    }

    private static bool IsOtherThanStringTypeSyntax(TypeSyntax? type)
    {
        return type switch
        {
            PredefinedTypeSyntax predefined => !predefined.Keyword.IsKind(SyntaxKind.StringKeyword) && !predefined.Keyword.IsKind(SyntaxKind.ObjectKeyword),
            NullableTypeSyntax nullable => IsOtherThanStringTypeSyntax(nullable.ElementType),
            _ => false,
        };
    }

    private static bool IsStringTypeSyntax(TypeSyntax? type)
    {
        return type switch
        {
            PredefinedTypeSyntax predefined => predefined.Keyword.IsKind(SyntaxKind.StringKeyword),
            NullableTypeSyntax nullable => IsStringTypeSyntax(nullable.ElementType),
            IdentifierNameSyntax { Identifier.ValueText: "String" } => true,
            QualifiedNameSyntax { Right.Identifier.ValueText: "String" } qualified => qualified.Left.ToString() is "System" or "global::System",
            AliasQualifiedNameSyntax { Name.Identifier.ValueText: "String" } => true,
            _ => false,
        };
    }

    private string? GetPassedParameter(ExpressionSyntax argument)
    {
        return CallSyntax.Unwrap(argument) is IdentifierNameSyntax { Identifier.ValueText: var name } && this.Parameters.Any(x => x.Identifier.ValueText == name) ? name : null;
    }
}
