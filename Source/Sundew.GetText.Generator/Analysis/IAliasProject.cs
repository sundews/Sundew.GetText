// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IAliasProject.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Analysis;

using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// What <see cref="AliasReader"/> asks about the project it reads: sgx answers from the syntax alone, the analyzer from what the compiler bound.
/// </summary>
internal interface IAliasProject
{
    /// <summary>
    /// Gets the methods and local functions of a name in the project.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The methods and local functions.</returns>
    IEnumerable<SyntaxNode> GetFunctions(string name);

    /// <summary>
    /// Determines whether a call in a wrapper's body, which has the name of the shorthand, of a manager or catalog method or of an alias, may
    /// be one of these. An unrelated method such as <c>string.Format</c> is not.
    /// </summary>
    /// <param name="invocation">The call.</param>
    /// <param name="name">The name of the called method.</param>
    /// <returns><see langword="true"/> if it may be.</returns>
    bool IsLocalizationCall(InvocationExpressionSyntax invocation, string name);

    /// <summary>
    /// Gets the methods and local functions that a call of the wrapper's own name in its body may reach: an overload, the method it overrides,
    /// or the implementations of an interface method.
    /// </summary>
    /// <param name="invocation">The call.</param>
    /// <param name="name">The name of the wrapper.</param>
    /// <param name="wrapper">The wrapper.</param>
    /// <returns>The methods and local functions, the most likely first.</returns>
    IEnumerable<SyntaxNode> GetTargets(InvocationExpressionSyntax invocation, string name, SyntaxNode wrapper);

    /// <summary>
    /// Binds a call of the wrapper's own name in its body that reaches a wrapper of a referenced assembly, whose body is not seen.
    /// </summary>
    /// <param name="invocation">The call.</param>
    /// <param name="name">The name of the wrapper.</param>
    /// <returns>The values by role, or <see langword="null"/> when the call reaches no such wrapper or this is not known.</returns>
    Dictionary<string, ExpressionSyntax>? BindReferenced(InvocationExpressionSyntax invocation, string name);
}
