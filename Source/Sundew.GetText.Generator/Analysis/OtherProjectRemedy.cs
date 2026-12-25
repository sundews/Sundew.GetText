// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OtherProjectRemedy.cs" company="Sundews">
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
using Microsoft.CodeAnalysis.Operations;
using Sundew.GetText.Generator.Emit;

/// <summary>
/// Says what to write instead of a call of another project's wrapper (SGT0012). A generated wrapper has the overloads of the shorthand and is no
/// extension method, so the compiler is asked whether this project's wrapper takes the values of the call.
/// </summary>
internal static class OtherProjectRemedy
{
    /// <summary>
    /// Describes the remedy.
    /// </summary>
    /// <param name="invocation">The call.</param>
    /// <param name="other">The wrapper it binds to.</param>
    /// <param name="methods">The symbols of the compilation.</param>
    /// <returns>The remedy.</returns>
    public static string Describe(IInvocationOperation invocation, OtherProjectWrapper other, LocalizationMethods methods)
    {
        var name = invocation.TargetMethod.Name;
        var shape = Aliases.GetParameters(other.Kind);
        var values = ReadValues(invocation, other.Alias);
        var signature = name + "(" + string.Join(", ", shape) + ")";
        if (!other.HasOwn)
        {
            var texts = methods.Compilation.GetSymbolsWithName(TextsEmitter.ClassName, SymbolFilter.Type).OfType<INamedTypeSymbol>().FirstOrDefault(methods.IsGeneratedTexts);
            return texts is null || values is null || !Takes(invocation, texts, other.Kind.ToString(), values)
                ? "write a wrapper '" + name + "' in this project that takes these arguments"
                : "generate '" + name + "' in this project with <SundewGetTextAlias Include=\"" + name + "\" As=\"" + other.Kind + "\" Generate=\"true\" />"
                    + (IsWrittenAs(invocation, shape, values) ? string.Empty : ", and call it as '" + signature + "'");
        }

        foreach (var type in other.OwnTypes)
        {
            if (methods.IsGeneratedTexts(type) && values != null && Takes(invocation, type, name, values))
            {
                return "call '" + type.Name + "." + (IsWrittenAs(invocation, shape, values) ? name : signature) + "' of this project";
            }

            if (Takes(invocation, type, name, null))
            {
                return "call '" + type.Name + "." + name + "' of this project";
            }
        }

        return other.OwnTypes.IsEmpty
            ? "call '" + name + "' of this project"
            : "write an overload of '" + other.OwnTypes[0].Name + "." + name + "' in this project that takes these arguments";
    }

    // The values by the parameters of the shorthand, in the order of the call, or null when the call gives one that the shorthand has no parameter for.
    private static List<(string Role, ExpressionSyntax Value)>? ReadValues(IInvocationOperation invocation, AliasMethod alias)
    {
        var values = new List<(string Role, ExpressionSyntax Value)>();
        foreach (var argument in invocation.Arguments.OrderBy(x => x.Syntax.SpanStart))
        {
            if (argument.ArgumentKind == ArgumentKind.DefaultValue
                || argument.Parameter is not { } parameter
                || LocalizationMethods.IsCallerArgumentExpression(parameter)
                || (argument.ArgumentKind == ArgumentKind.ParamArray && argument.Value is IArrayCreationOperation { Initializer: null or { ElementValues.IsEmpty: true } }))
            {
                continue;
            }

            // The receiver of an extension method is an argument without a syntax of its own.
            if (alias.GetRole(parameter.Ordinal) is not { } role || ((argument.Syntax as ArgumentSyntax)?.Expression ?? argument.Syntax as ExpressionSyntax) is not { } value)
            {
                return null;
            }

            values.Add((role, value));
        }

        return values;
    }

    // Whether the call can stay as it is with the shorthand's parameters: no receiver, the same order and the same names.
    private static bool IsWrittenAs(IInvocationOperation invocation, string[] shape, List<(string Role, ExpressionSyntax Value)> values)
    {
        return invocation.Syntax is InvocationExpressionSyntax syntax
            && !IsCalledOnItsText(invocation)
            && syntax.ArgumentList.Arguments.Take(values.Count)
                .Select((x, i) => x.NameColon is { } nameColon ? nameColon.Name.Identifier.ValueText == values[i].Role : i < shape.Length && shape[i] == values[i].Role)
                .All(x => x);
    }

    private static bool IsCalledOnItsText(IInvocationOperation invocation)
    {
        return invocation.SemanticModel?.GetSymbolInfo(invocation.Syntax).Symbol is IMethodSymbol { ReducedFrom: not null };
    }

    // Whether a method of the type takes the values, or without values the arguments as the call writes them. One that cannot be called from here,
    // such as a private one, takes them too: making it accessible is the smaller change.
    private static bool Takes(IInvocationOperation invocation, INamedTypeSymbol type, string name, List<(string Role, ExpressionSyntax Value)>? values)
    {
        if (invocation.SemanticModel is not { } model || invocation.Syntax is not InvocationExpressionSyntax syntax)
        {
            return true;
        }

        var arguments = values is null
            ? syntax.ArgumentList.Arguments.ToList()
            : values.Select(x => SyntaxFactory.Argument(SyntaxFactory.NameColon(x.Role), default, x.Value.WithoutTrivia())).ToList();
        CallSyntax.GetMethodName(syntax.Expression, out var receiver);
        if (values is null && receiver != null && IsCalledOnItsText(invocation))
        {
            arguments.Insert(0, SyntaxFactory.Argument(receiver.WithoutTrivia()));
        }

        var method = SyntaxFactory.ParseExpression(type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + "." + name);
        var call = SyntaxFactory.InvocationExpression(method, SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(arguments)));
        return model.GetSpeculativeSymbolInfo(syntax.SpanStart, call, SpeculativeBindingOption.BindAsExpression).CandidateReason != CandidateReason.OverloadResolutionFailure;
    }
}
