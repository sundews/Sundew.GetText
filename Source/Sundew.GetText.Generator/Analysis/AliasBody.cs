// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AliasBody.cs" company="Sundews">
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

/// <summary>
/// A call in the body of the user's own wrapper method that may tell the roles of the wrapper's parameters.
/// </summary>
internal sealed class AliasBody
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AliasBody"/> class.
    /// </summary>
    /// <param name="kind">The shape of the called method.</param>
    /// <param name="arguments">The values the call gives, by role.</param>
    /// <param name="invocation">The call.</param>
    /// <param name="callsCatalog">Whether the called method gives its texts to a catalog method.</param>
    public AliasBody(AliasKind kind, Dictionary<string, ExpressionSyntax> arguments, InvocationExpressionSyntax invocation, bool callsCatalog)
    {
        this.Kind = kind;
        this.Arguments = arguments;
        this.Invocation = invocation;
        this.CallsCatalog = callsCatalog;
        if (arguments.TryGetValue(CallSyntax.Context, out var context) && CallSyntax.Unwrap(context).IsKind(SyntaxKind.NullLiteralExpression))
        {
            // A context that is null is none, so the call looks up what a call without a context does.
            arguments.Remove(CallSyntax.Context);
        }
    }

    /// <summary>
    /// Gets the shape of the called method.
    /// </summary>
    public AliasKind Kind { get; }

    /// <summary>
    /// Gets the values the call gives, by role.
    /// </summary>
    public Dictionary<string, ExpressionSyntax> Arguments { get; }

    /// <summary>
    /// Gets the call.
    /// </summary>
    public InvocationExpressionSyntax Invocation { get; }

    /// <summary>
    /// Gets a value indicating whether the called method gives its texts to a catalog method, which may format them with arguments of its own.
    /// </summary>
    public bool CallsCatalog { get; }

    /// <summary>
    /// Gets or sets the parts that the called method, another wrapper of the same name, fixes itself.
    /// </summary>
    public IReadOnlyList<(string Role, ExpressionSyntax Value)> Fixed { get; set; } = Array.Empty<(string Role, ExpressionSyntax Value)>();

    /// <summary>
    /// Gets or sets a value indicating whether the texts reach a wrapper of a referenced assembly, so that the project has none of its own.
    /// </summary>
    public bool IsReferenced { get; set; }
}
