// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AliasReader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Analysis;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Reads from the declarations of the user's own wrapper methods how their parameters reach the shorthand, for the extractor, which reads
/// their calls with it, and for the analyzer, which checks them. Depends on Roslyn's syntax only. Not thread safe.
/// </summary>
internal sealed class AliasReader
{
    private static readonly HashSet<string> WrappedNames = new HashSet<string>(StringComparer.Ordinal)
    {
        // What makes a method a wrapper: its body calls the shorthand, a manager method or a catalog method.
        "L", "LC", "LN", "LNC", "Text", "Particular", "Plural", "ParticularPlural", "Format", "ParticularFormat", "GetString", "GetParticularString",
        "GetPluralString", "GetParticularPluralString", "GetFormattedString", "GetFormattedPluralString",
    };

    private readonly IReadOnlyDictionary<string, AliasKind> aliases;
    private readonly IAliasProject project;
    private readonly Dictionary<string, List<AliasDeclaration>> declarations = new Dictionary<string, List<AliasDeclaration>>(StringComparer.Ordinal);
    private readonly HashSet<string> namesBeingRead = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>
    /// Initializes a new instance of the <see cref="AliasReader"/> class.
    /// </summary>
    /// <param name="aliases">The aliases, by name.</param>
    /// <param name="project">Finds the methods of the project.</param>
    public AliasReader(IReadOnlyDictionary<string, AliasKind> aliases, IAliasProject project)
    {
        this.aliases = aliases;
        this.project = project;
    }

    /// <summary>
    /// Gets the wrappers of a name in the project: methods and local functions whose body calls the shorthand, a manager or catalog method,
    /// another alias or a wrapper of the same name. A method of that name that does none of these (in any class) is not the wrapper.
    /// </summary>
    /// <param name="name">The name of the alias.</param>
    /// <returns>The declarations.</returns>
    public IReadOnlyList<AliasDeclaration> GetDeclarations(string name)
    {
        if (this.declarations.TryGetValue(name, out var found))
        {
            return found;
        }

        // Added before it is filled, so aliases that call each other end.
        found = new List<AliasDeclaration>();
        this.declarations.Add(name, found);
        this.namesBeingRead.Add(name);
        foreach (var node in this.project.GetFunctions(name))
        {
            if (this.Read(name, node) is { } declaration)
            {
                found.Add(declaration);
            }
        }

        this.namesBeingRead.Remove(name);
        return found;
    }

    /// <summary>
    /// Reads a method or local function as the wrapper of an alias.
    /// </summary>
    /// <param name="name">The name of the alias.</param>
    /// <param name="node">The method or local function.</param>
    /// <returns>The declaration, or <see langword="null"/> when its body calls neither the shorthand, a manager or catalog method, another alias nor another wrapper of its name.</returns>
    public AliasDeclaration? Read(string name, SyntaxNode node)
    {
        return this.Read(name, node, new HashSet<SyntaxNode>());
    }

    private static AliasBody? ReadManagerCall(AliasDeclaration declaration, InvocationExpressionSyntax invocation, string name)
    {
        // A wrapper of a manager method, such as (text, context) => manager.Particular(Texts.Domain, context, text): the call tells the roles,
        // unless it gives a parameter as the domain, which is how a catalog method with params arguments, GetString(text, args), reads too.
        var arguments = invocation.ArgumentList.Arguments;
        const string CountExpression = "countExpression";
        if (CallSyntax.GetManagerShape(name) is { } shape
            && (shape.CatalogParameters is null || CallSyntax.IsManagerForm(arguments, shape.ManagerParameters, shape.CatalogParameters))
            && CallSyntax.Bind(arguments, name is "Plural" or "ParticularPlural" ? shape.ManagerParameters.Append(CountExpression).ToArray() : shape.ManagerParameters, shape.ManagerParameters.Length, false) is { } bound
            && bound.TryGetValue(CallSyntax.Domain, out var domain)
            && !(CallSyntax.Unwrap(domain) is IdentifierNameSyntax identifier && declaration.Parameters.Any(x => x.Identifier.ValueText == identifier.Identifier.ValueText)))
        {
            bound.Remove(CallSyntax.Domain);
            bound.Remove(CountExpression);
            return new AliasBody(shape.Kind, bound, invocation, false);
        }

        return null;
    }

    // The call that tells the roles is the first that passes on nothing but parameters to the shape the alias is declared as: a body may have
    // others for special cases, such as L(text) for a context that is null. Without one, it is the first call of the body, those of the
    // shorthand and of aliases before those of a wrapper of the same name, and these before those of the manager or a catalog.
    private AliasDeclaration? Read(string name, SyntaxNode node, HashSet<SyntaxNode> visited)
    {
        visited.Add(node);
        this.aliases.TryGetValue(name, out var kind);
        var declaration = new AliasDeclaration(name, node);
        var sameNameCalls = new List<InvocationExpressionSyntax>();
        var managerCalls = new List<(InvocationExpressionSyntax Invocation, string Name)>();
        AliasBody? first = null;
        foreach (var invocation in node.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            var called = CallSyntax.GetMethodName(invocation.Expression, out _);
            if (called is null)
            {
                continue;
            }

            if (called == name)
            {
                sameNameCalls.Add(invocation);
                continue;
            }

            var isAlias = this.aliases.TryGetValue(called, out var calledKind);
            if ((!isAlias && !WrappedNames.Contains(called)) || !this.project.IsLocalizationCall(invocation, called))
            {
                continue;
            }

            var shorthand = Aliases.GetKind(called);
            if (!isAlias && shorthand is null)
            {
                managerCalls.Add((invocation, called));
                continue;
            }

            if (Use(new AliasBody(shorthand ?? calledKind, this.BindInner(invocation, called, shorthand ?? calledKind, node, visited, out var callsCatalog), invocation, callsCatalog)))
            {
                return declaration;
            }
        }

        foreach (var invocation in sameNameCalls)
        {
            if (this.ReadSameNameCall(name, kind, invocation, node, visited) is { } body && declaration.PassesText(body) && Use(body))
            {
                return declaration;
            }
        }

        foreach (var (invocation, called) in managerCalls)
        {
            if (ReadManagerCall(declaration, invocation, called) is not { } body)
            {
                // A catalog method, which may format its texts with arguments of its own.
                break;
            }

            if (Use(body))
            {
                return declaration;
            }
        }

        if (first != null)
        {
            declaration.SetBody(first);
            return declaration;
        }

        return managerCalls.Count == 0 ? null : declaration;

        bool Use(AliasBody body)
        {
            first ??= body;
            if (!declaration.IsPassedOnBy(body, kind))
            {
                return false;
            }

            declaration.SetBody(body);
            return true;
        }
    }

    private AliasBody? ReadSameNameCall(string name, AliasKind kind, InvocationExpressionSyntax invocation, SyntaxNode node, HashSet<SyntaxNode> visited)
    {
        // An overload that calls another one, an override that calls its base, or a decorator: the wrapper called tells the roles. Each is
        // visited once, so wrappers that call each other end.
        if (this.project.BindReferenced(invocation, name) is { } referenced)
        {
            return new AliasBody(kind, referenced, invocation, true) { IsReferenced = true };
        }

        CallSyntax.GetMethodName(invocation.Expression, out var receiver);
        foreach (var target in this.project.GetTargets(invocation, name, node))
        {
            if (!visited.Contains(target)
                && new AliasDeclaration(name, target).TryGetArguments(invocation, receiver, out var arguments)
                && this.Read(name, target, visited) is { } declaration)
            {
                return new AliasBody(declaration.BodyKind ?? kind, declaration.BindByRoles(arguments, kind), invocation, declaration.CallsCatalog)
                {
                    Fixed = declaration.Fixed,
                    IsReferenced = declaration.IsReferenced,
                };
            }
        }

        return null;
    }

    private Dictionary<string, ExpressionSyntax> BindInner(InvocationExpressionSyntax invocation, string name, AliasKind kind, SyntaxNode node, HashSet<SyntaxNode> visited, out bool callsCatalog)
    {
        // The call in a wrapper's body: another alias of the project is read by its own declaration, whose parameters may be in any order.
        callsCatalog = false;
        if (this.aliases.ContainsKey(name))
        {
            CallSyntax.GetMethodName(invocation.Expression, out var receiver);

            // The declarations of an alias that calls this one are not complete yet, so what the call reaches is read instead. Otherwise the
            // result would depend on which of the two is read first.
            var found = this.namesBeingRead.Contains(name)
                ? this.project.GetTargets(invocation, name, node).Where(x => !visited.Contains(x)).Select(x => this.Read(name, x, visited)).OfType<AliasDeclaration>().ToList()
                : this.GetDeclarations(name);
            callsCatalog = found.Count == 0 || found.Any(x => x.CallsCatalog);
            foreach (var declaration in found)
            {
                if (declaration.BodyKind == kind && declaration.TryGetArguments(invocation, receiver, out var arguments))
                {
                    callsCatalog = declaration.CallsCatalog;
                    return declaration.BindByRoles(arguments, kind);
                }
            }
        }

        return CallSyntax.BindShape(CallSyntax.GetArguments(invocation.ArgumentList.Arguments), Aliases.GetParameters(kind));
    }
}
