// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FormattedAgain.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Analysis;

using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

/// <summary>
/// Tells whether a translation is formatted once more: <c>string.Format(LN("{0} of {1} file", "{0} of {1} files", n), n, total)</c>. The
/// shorthand returns a text it cannot format as written, so such a call shows every value.
/// </summary>
/// <remarks>
/// A text is followed through the expressions and the variables of one method, so not through a field or what a method returns.
/// </remarks>
internal static class FormattedAgain
{
    /// <summary>The name that .NET gives the parameter with a composite format, as in <c>string.Format</c>.</summary>
    public const string FormatParameter = "format";

    private const string Replace = nameof(string.Replace);

    /// <summary>
    /// Determines whether the result of a call is formatted or has its placeholders replaced, directly or through a variable.
    /// </summary>
    /// <param name="operation">The call.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    public static bool IsFormattedAgain(IOperation operation)
    {
        return IsFormattedAgain(operation, new HashSet<ISymbol>(SymbolEqualityComparer.Default));
    }

    private static bool IsFormattedAgain(IOperation operation, HashSet<ISymbol> variables)
    {
        while (operation.Parent is { } parent)
        {
            switch (parent)
            {
                case IConversionOperation or IParenthesizedOperation or IPropertyReferenceOperation or ICoalesceOperation or IInterpolationOperation or IInterpolatedStringOperation:
                case IConditionalOperation conditional when conditional.Condition != operation:
                case ISwitchExpressionArmOperation arm when arm.Value == operation:
                case ISwitchExpressionOperation switchExpression when switchExpression.Value != operation:
                case IBinaryOperation { OperatorKind: BinaryOperatorKind.Add, Type.SpecialType: SpecialType.System_String }:
                case IConditionalAccessOperation access when access.Operation != operation:
                    break;
                case IConditionalAccessOperation access:
                    // In text?.Trim(), the text is the instance that Trim is called on.
                    if (access.WhenNotNull.DescendantsAndSelf().OfType<IConditionalAccessInstanceOperation>().FirstOrDefault() is not { } instance)
                    {
                        return false;
                    }

                    operation = instance;
                    continue;
                case IInvocationOperation invocation when invocation.Instance == operation:
                    var method = invocation.TargetMethod;
                    if (method is { Name: nameof(ToString), Parameters.IsEmpty: true })
                    {
                        break;
                    }

                    if (!IsText(method.ContainingType) || !IsText(method.ReturnType))
                    {
                        return false;
                    }

                    if (method.Name == Replace)
                    {
                        return true;
                    }

                    break;
                case IArgumentOperation { Parameter: { } parameter } argument:
                    if (IsFormat(parameter))
                    {
                        return true;
                    }

                    // Such as string.Concat("- ", text) and builder.Append(text), whose result has the text in it, and so has the builder.
                    if (!IsText(parameter.ContainingType) || !IsText(argument.Parent?.Type))
                    {
                        return false;
                    }

                    if (GetBuilder(argument.Parent) is { } builder && IsVariableFormattedAgain(argument, builder, variables))
                    {
                        return true;
                    }

                    parent = argument.Parent!;
                    break;
                case IVariableInitializerOperation { Parent: IVariableDeclaratorOperation declarator }:
                    return IsVariableFormattedAgain(declarator, declarator.Symbol, variables);
                case IAssignmentOperation assignment when assignment.Value == operation:
                    if (GetVariable(assignment.Target) is { } variable && IsVariableFormattedAgain(assignment, variable, variables))
                    {
                        return true;
                    }

                    break;
                default:
                    return false;
            }

            operation = parent;
        }

        return false;
    }

    private static bool IsVariableFormattedAgain(IOperation operation, ISymbol variable, HashSet<ISymbol> variables)
    {
        return variables.Add(variable)
            && GetRoot(operation).Descendants().Any(x => SymbolEqualityComparer.Default.Equals(GetVariable(x), variable) && IsFormattedAgain(x, variables));
    }

    // Whether a method formats what it gets for a parameter, as far as its declaration tells: the parameter is named like that of string.Format,
    // values for the text follow it, it is an extension method such as text.FormatWith(values), or it replaces parts of the text.
    private static bool IsFormat(IParameterSymbol parameter)
    {
        if (parameter.Name == FormatParameter)
        {
            return true;
        }

        if (parameter.ContainingSymbol is not IMethodSymbol method)
        {
            return false;
        }

        return IsValues(method.Parameters[method.Parameters.Length - 1], parameter)
            || (parameter.Ordinal == 0 && method is { IsExtensionMethod: true, Parameters.Length: > 1, ReturnType.SpecialType: SpecialType.System_String })
            || (parameter.Name == "input" && method is { Name: Replace, ContainingType: { Name: "Regex", ContainingNamespace.Name: "RegularExpressions" } });
    }

    // Whether a parameter takes any number of values of any type after the text: params object[] or params ReadOnlySpan<object>.
    private static bool IsValues(IParameterSymbol parameter, IParameterSymbol text)
    {
        var elementType = parameter.Type switch
        {
            IArrayTypeSymbol array => array.ElementType,
            INamedTypeSymbol { TypeArguments: { Length: 1 } arguments } => arguments[0],
            _ => null,
        };
        return parameter.IsParams && parameter.Ordinal > text.Ordinal && elementType?.SpecialType == SpecialType.System_Object;
    }

    private static bool IsText(ITypeSymbol? type)
    {
        return type?.SpecialType == SpecialType.System_String || IsStringBuilder(type);
    }

    private static bool IsStringBuilder(ITypeSymbol? type)
    {
        return type is { Name: "StringBuilder", ContainingNamespace: { Name: "Text", ContainingNamespace.Name: "System" } };
    }

    // The variable with the StringBuilder that a call such as builder.Append(first).Append(second) changes.
    private static ISymbol? GetBuilder(IOperation? operation)
    {
        while (operation is IInvocationOperation { Instance: { } instance } && IsStringBuilder(instance.Type))
        {
            operation = instance;
        }

        return operation is null || !IsStringBuilder(operation.Type) ? null : GetVariable(operation);
    }

    private static ISymbol? GetVariable(IOperation operation)
    {
        return operation switch
        {
            ILocalReferenceOperation local => local.Local,
            IParameterReferenceOperation parameter => parameter.Parameter,
            _ => null,
        };
    }

    private static IOperation GetRoot(IOperation operation)
    {
        while (operation.Parent is { } parent)
        {
            operation = parent;
        }

        return operation;
    }
}
