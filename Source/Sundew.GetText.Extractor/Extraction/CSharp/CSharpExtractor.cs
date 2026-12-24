// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CSharpExtractor.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction.CSharp;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Sundew.GetText.Generator.Analysis;
using Sundew.GetText.Internal;

/// <summary>
/// Extracts the texts of C# calls from syntax alone, so sgx runs without a build: the shorthand of the generated <c>Texts</c>
/// (<c>L</c>, <c>LC</c>, <c>LN</c>, <c>LNC</c>, <c>Localizable</c>), the methods of <c>LocalizationManager</c> and the legacy catalog methods,
/// with the msgids the run time builds (the msgid code is the run time's, linked), and the user's own wrapper methods declared as aliases.
/// </summary>
internal sealed class CSharpExtractor
{
    private const string Domain = "domain";
    private const string Context = "context";
    private const string Text = "text";
    private const string PluralText = "pluralText";
    private const string Count = "count";
    private const string Value = "value";
    private const string Arguments = "args";
    private const string Format = "format";
    private const string FormatArguments = "arguments";

    private static readonly HashSet<string> WrappedNames = new HashSet<string>(StringComparer.Ordinal)
    {
        // What makes a method a wrapper: its body calls the shorthand, a manager method or a catalog method.
        "L", "LC", "LN", "LNC", "Text", "Particular", "Plural", "ParticularPlural", "Format", "ParticularFormat", "GetString", "GetParticularString",
        "GetPluralString", "GetParticularPluralString", "GetFormattedString", "GetFormattedPluralString",
    };

    private readonly CSharpProject project;
    private readonly List<ExtractedText> texts;
    private readonly List<SgxDiagnostic> diagnostics;
    private readonly IReadOnlyDictionary<string, AliasKind> aliases;
    private readonly Dictionary<string, List<AliasDeclaration>> aliasDeclarations = new Dictionary<string, List<AliasDeclaration>>(StringComparer.Ordinal);
    private readonly HashSet<string> undeclaredAliases = new HashSet<string>(StringComparer.Ordinal);
    private HashSet<string>? passThroughParameters;
    private InvocationExpressionSyntax? currentInvocation;
    private string? hintKind;

    /// <summary>
    /// Initializes a new instance of the <see cref="CSharpExtractor"/> class.
    /// </summary>
    /// <param name="project">The project's C# facts.</param>
    /// <param name="texts">The list the texts are added to.</param>
    /// <param name="diagnostics">The list the diagnostics are added to.</param>
    /// <param name="aliases">The user's own wrapper methods, by name, or <see langword="null"/> for none.</param>
    public CSharpExtractor(CSharpProject project, List<ExtractedText> texts, List<SgxDiagnostic> diagnostics, IReadOnlyDictionary<string, AliasKind>? aliases = null)
    {
        this.project = project;
        this.texts = texts;
        this.diagnostics = diagnostics;
        this.aliases = aliases ?? new Dictionary<string, AliasKind>(StringComparer.Ordinal);
    }

    /// <summary>
    /// Gets the contexts that enums are looked up under with <c>EnumText</c> or <c>GetEnumString</c>, with where.
    /// </summary>
    public List<(string Context, string Path, int Line)> EnumLookups { get; } = new List<(string Context, string Path, int Line)>();

    /// <summary>
    /// Extracts the texts of a syntax tree.
    /// </summary>
    /// <param name="tree">The tree.</param>
    public void Extract(SyntaxTree tree)
    {
        foreach (var invocation in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            var name = GetMethodName(invocation.Expression, out var receiver);
            if (name != null && !IsStringType(receiver))
            {
                this.passThroughParameters = this.GetPassThroughParameters(invocation);
                this.currentInvocation = invocation;
                this.hintKind = name is "L" or "LC" or "LN" or "LNC" ? name : this.aliases.TryGetValue(name, out var kind) ? kind.ToString() : null;
                this.Extract(invocation, name, receiver);
                this.passThroughParameters = null;
                this.currentInvocation = null;
                this.hintKind = null;
            }
        }
    }

    private static string? GetMethodName(ExpressionSyntax expression, out ExpressionSyntax? receiver)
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

    private static bool IsStringType(ExpressionSyntax? receiver)
    {
        // string.Format(...) and String.Format(...) are not LocalizationManager.Format.
        return receiver is PredefinedTypeSyntax
            || receiver is IdentifierNameSyntax { Identifier.ValueText: "String" }
            || (receiver is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "String" } memberAccess && memberAccess.Expression.ToString() is "System" or "global::System");
    }

    private static bool IsLiteralLike(ExpressionSyntax expression)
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

    private static bool HasHoles(ExpressionSyntax expression)
    {
        return expression.DescendantNodesAndSelf(x => x is not InterpolationSyntax).OfType<InterpolationSyntax>().Any();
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

    private static Dictionary<string, ExpressionSyntax>? Bind(SeparatedSyntaxList<ArgumentSyntax> arguments, string[] parameters, int minimum, bool hasParams)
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

    private static Dictionary<string, ExpressionSyntax> BindShape(IReadOnlyList<(string? Name, ExpressionSyntax Expression)> arguments, string[] parameters)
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
                bound.TryAdd(parameters[index], arguments[index].Expression);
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

    private static Dictionary<string, ExpressionSyntax> BindDeclared(IReadOnlyList<(string? Name, ExpressionSyntax Expression)> arguments, string[] parameters, IReadOnlyList<string> declaredNames)
    {
        // By position (an argument's index, as in Bind), and by name: the declaration's names mapped to the shape by position. Arguments after the shape's (params arguments, an optional caller expression) are not texts.
        var bound = new Dictionary<string, ExpressionSyntax>(StringComparer.Ordinal);
        for (var position = 0; position < arguments.Count; position++)
        {
            var (name, expression) = arguments[position];
            if (name != null)
            {
                var index = IndexOf(declaredNames, name);
                if (index >= 0 && index < parameters.Length)
                {
                    bound[parameters[index]] = expression;
                }

                continue;
            }

            if (position < parameters.Length)
            {
                bound[parameters[position]] = expression;
            }
        }

        return bound;
    }

    private static bool Fits(SeparatedSyntaxList<ArgumentSyntax> arguments, string[] parameters, bool hasParams)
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

    private static bool IsManagerForm(SeparatedSyntaxList<ArgumentSyntax> arguments, string[] managerParameters, string[] catalogParameters)
    {
        // LocalizationManager.GetString(domain, text) and ICatalog.GetString(text, params args) look alike: the manager form when the domain
        // is named, or when the call fits the manager form and not the catalog form, or fits both and its first argument is not a string (a
        // domain is written as Texts.Domain or a constant), else the catalog form, whose domain is the project's.
        return arguments.Any(x => x.NameColon?.Name.Identifier.ValueText == Domain)
            || (Fits(arguments, managerParameters, false) && (!Fits(arguments, catalogParameters, true) || !IsLiteralLike(arguments[0].Expression)));
    }

    private static (AliasKind Kind, string[] ManagerParameters, string[]? CatalogParameters)? GetManagerShape(string name)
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

    private static List<(string? Name, ExpressionSyntax Expression)> GetArguments(SeparatedSyntaxList<ArgumentSyntax> arguments)
    {
        return arguments.Select(x => (x.NameColon?.Name.Identifier.ValueText, x.Expression)).ToList();
    }

    private static void SetManagerBody(AliasDeclaration declaration, InvocationExpressionSyntax invocation, string name)
    {
        // A wrapper of a manager method, such as (text, context) => manager.Particular(Texts.Domain, context, text): the call tells the roles,
        // unless it gives a parameter as the domain, which is how a catalog method with params arguments, GetString(text, args), reads too.
        var arguments = invocation.ArgumentList.Arguments;
        if (GetManagerShape(name) is { } shape
            && (shape.CatalogParameters is null || IsManagerForm(arguments, shape.ManagerParameters, shape.CatalogParameters))
            && Bind(arguments, shape.ManagerParameters, shape.ManagerParameters.Length, false) is { } bound
            && bound.Remove(Domain, out var domain)
            && !(Unwrap(domain) is IdentifierNameSyntax identifier && declaration.Parameters.Any(x => x.Identifier.ValueText == identifier.Identifier.ValueText)))
        {
            declaration.SetBody(shape.Kind, bound);
        }
    }

    private static string GetRoleText(string role)
    {
        return role switch
        {
            Context => "context",
            PluralText => "plural text",
            _ => "text",
        };
    }

    private static int IndexOf(IReadOnlyList<string> names, string name)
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

    private static ExpressionSyntax Unwrap(ExpressionSyntax expression)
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

    private static IEnumerable<ParameterSyntax> GetParameters(SyntaxNode node)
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

    private static string? GetFunctionName(SyntaxNode node)
    {
        return node switch
        {
            MethodDeclarationSyntax method => method.Identifier.ValueText,
            LocalFunctionStatementSyntax localFunction => localFunction.Identifier.ValueText,
            _ => null,
        };
    }

    private static string? GetLastName(ExpressionSyntax expression)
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

    private static bool IsIntegerLiteral(ExpressionSyntax expression)
    {
        return expression switch
        {
            LiteralExpressionSyntax literal => literal.IsKind(SyntaxKind.NumericLiteralExpression),
            PrefixUnaryExpressionSyntax unary => IsIntegerLiteral(unary.Operand),
            ParenthesizedExpressionSyntax parenthesized => IsIntegerLiteral(parenthesized.Expression),
            _ => false,
        };
    }

    private static bool IsEmptyArray(ExpressionSyntax expression)
    {
        // [], Array.Empty<object?>(), new object?[0] and new object?[] { }: the run time formats nothing.
        return expression switch
        {
            CollectionExpressionSyntax collection => collection.Elements.Count == 0,
            InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name: GenericNameSyntax { Identifier.ValueText: "Empty" } } } invocation => invocation.ArgumentList.Arguments.Count == 0,
            ArrayCreationExpressionSyntax creation => creation.Initializer is { } initializer
                ? initializer.Expressions.Count == 0
                : creation.Type.RankSpecifiers.Count == 1 && creation.Type.RankSpecifiers[0].Sizes is [LiteralExpressionSyntax { Token.ValueText: "0" }],
            ImplicitArrayCreationExpressionSyntax implicitCreation => implicitCreation.Initializer.Expressions.Count == 0,
            _ => false,
        };
    }

    private void Extract(InvocationExpressionSyntax invocation, string name, ExpressionSyntax? receiver)
    {
        var arguments = invocation.ArgumentList.Arguments;
        switch (name)
        {
            case "L":
                this.AddText(Bind(arguments, new[] { Text }, 1, false), this.GetShorthandDomain(receiver), false);
                break;
            case "LC":
                this.AddText(Bind(arguments, new[] { Context, Text }, 2, false), this.GetShorthandDomain(receiver), false);
                break;
            case "LN":
                this.AddPlural(Bind(arguments, new[] { Text, PluralText, Count, "countExpression" }, 3, false), this.GetShorthandDomain(receiver));
                break;
            case "LNC":
                this.AddPlural(Bind(arguments, new[] { Context, Text, PluralText, Count, "countExpression" }, 4, false), this.GetShorthandDomain(receiver));
                break;
            case "Localizable":
                this.AddLocalizable(arguments);
                break;
            case "Text" when arguments.Count == 2:
                this.AddManagerText(Bind(arguments, new[] { Domain, Text }, 2, false), false);
                break;
            case "Particular" when arguments.Count == 3:
                this.AddManagerText(Bind(arguments, new[] { Domain, Context, Text }, 3, false), false);
                break;
            case "Plural":
                this.AddManagerPlural(Bind(arguments, new[] { Domain, Text, PluralText, Count, "countExpression" }, 4, false));
                break;
            case "ParticularPlural":
                this.AddManagerPlural(Bind(arguments, new[] { Domain, Context, Text, PluralText, Count, "countExpression" }, 5, false));
                break;
            case "Format" when arguments.Count == 2:
                this.AddManagerText(Bind(arguments, new[] { Domain, "format" }, 2, false), true);
                break;
            case "Format" when arguments.Count == 4:
                this.AddManagerText(Bind(arguments, new[] { Domain, Context, "format", "argumentCount" }, 4, false), true);
                break;
            case "ParticularFormat":
                this.AddManagerText(Bind(arguments, new[] { Domain, Context, "format" }, 3, false), true);
                break;
            case "GetString":
            case "GetParticularString":
            case "GetPluralString":
            case "GetParticularPluralString":
                this.AddGet(invocation, GetManagerShape(name)!.Value);
                break;
            case "GetFormattedString":
                this.AddRunTimeFormat(Bind(arguments, new[] { Domain, Context, Format, FormatArguments }, 4, false), Format, null);
                break;
            case "GetFormattedPluralString":
                this.AddRunTimeFormat(Bind(arguments, new[] { Domain, Context, Text, PluralText, Count, FormatArguments }, 6, false), Text, PluralText);
                break;
            case "EnumText":
            case "GetEnumString":
                this.AddEnumLookup(invocation, Bind(arguments, new[] { Value, Context }, 1, false));
                break;
            default:
                if (this.aliases.TryGetValue(name, out var kind))
                {
                    this.AddAlias(invocation, name, receiver, kind);
                }

                break;
        }
    }

    private void AddAlias(InvocationExpressionSyntax invocation, string name, ExpressionSyntax? receiver, AliasKind kind)
    {
        // A call to the user's own wrapper, read like the shorthand it is declared as; its texts go to the calling project's domain. The
        // wrapper's declarations in the project (methods of that name whose body calls the shorthand, a manager or another alias) tell how
        // its parameters reach the shorthand; without one, the call is read by the shape's positions and names alone.
        var shape = Aliases.GetParameters(kind);
        var declarations = this.GetAliasDeclarations(name);
        Dictionary<string, ExpressionSyntax> bound;
        var takesStrings = false;
        if (declarations.Count == 0)
        {
            if (this.undeclaredAliases.Add(name))
            {
                this.Report(SgxDiagnostics.AliasByName, invocation, "the alias '" + name + "' has no declaration in this project that calls L, LC, LN, LNC or another alias, so its calls are read by name alone, whatever their receiver, into this project's domain; a wrapper declared in a referenced project looks its texts up in that project's domain");
            }

            bound = BindShape(GetArguments(invocation.ArgumentList.Arguments), shape);
        }
        else
        {
            var fitting = new List<(AliasDeclaration Declaration, List<(string? Name, ExpressionSyntax Expression)> Arguments)>();
            foreach (var candidate in declarations)
            {
                if (candidate.TryGetArguments(invocation, receiver, out var candidateArguments))
                {
                    fitting.Add((candidate, candidateArguments));
                }
            }

            if (fitting.Count == 0)
            {
                this.Report(SgxDiagnostics.AliasByName, invocation, "this call to '" + name + "' fits no declaration of the alias in this project (" + string.Join("; ", declarations.Select(x => x.Display)) + "), so it is another method and is not extracted");
                return;
            }

            if (fitting.Select(x => x.Declaration.Signature).Distinct(StringComparer.Ordinal).Count() > 1)
            {
                this.Report(SgxDiagnostics.InvalidUsage, invocation, "this call fits " + fitting.Count + " declarations of the alias '" + name + "' that pass their texts differently (" + string.Join("; ", fitting.Select(x => x.Declaration.Display)) + "); it is not extracted");
                return;
            }

            var (declaration, arguments) = fitting[0];
            if (declaration.BodyKind is { } bodyKind)
            {
                if (declaration.Fixed.Count > 0)
                {
                    var (role, value) = declaration.Fixed[0];
                    this.Report(SgxDiagnostics.InvalidUsage, invocation, declaration.Display + " passes a fixed " + GetRoleText(role) + " ('" + value + "') to " + bodyKind + ", so the alias '" + name + "' cannot say what it looks up; this call is not extracted (call " + bodyKind + " where the text is)");
                    return;
                }

                if (bodyKind != kind)
                {
                    this.Report(SgxDiagnostics.InvalidUsage, invocation, declaration.Display + " passes its texts to " + bodyKind + ", but the alias '" + name + "' is declared As=\"" + kind + "\"; this call is not extracted (declare As=\"" + bodyKind + "\", or give an overload with another shape its own name and alias)");
                    return;
                }

                bound = declaration.BindByRoles(arguments);
            }
            else
            {
                bound = BindDeclared(arguments, shape, declaration.Parameters.Select(x => x.Identifier.ValueText).ToList());
            }

            takesStrings = fitting.All(x => x.Declaration.TakesStrings(shape));
            if (receiver != null && !fitting.Any(x => x.Declaration.IsExtension) && GetLastName(receiver) is { Length: > 0 } receiverName && char.IsUpper(receiverName[0])
                && !declarations.Any(x => x.ContainingType == receiverName))
            {
                this.Report(SgxDiagnostics.AliasByName, invocation, "'" + receiver + "." + name + "' is read as the alias '" + name + "', which this project declares in " + string.Join(", ", declarations.Select(x => x.ContainingType).Distinct(StringComparer.Ordinal)) + "; sgx matches an alias by its name alone");
            }
        }

        if (takesStrings)
        {
            foreach (var parameter in new[] { Text, PluralText })
            {
                if (bound.TryGetValue(parameter, out var argument) && IsInterpolation(argument) && HasHoles(argument) && this.project.Constants.Evaluate(argument) is null)
                {
                    this.Report(SgxDiagnostics.FormattedBeforeCall, argument, name + " takes a string: the interpolated string is formatted before the call ('" + argument + "'), so the run time looks up the formatted text");
                    return;
                }
            }
        }

        var required = kind switch
        {
            AliasKind.L => new[] { Text },
            AliasKind.LC => declarations.Count == 0 ? new[] { Text, Context } : new[] { Text },
            AliasKind.LN => new[] { Text, PluralText },
            _ => declarations.Count == 0 ? new[] { Text, PluralText, Context } : new[] { Text, PluralText },
        };
        var missing = required.FirstOrDefault(x => !bound.ContainsKey(x));
        if (missing != null)
        {
            this.Report(SgxDiagnostics.InvalidUsage, invocation, "this call to the alias '" + name + "' (As=\"" + kind + "\": " + string.Join(", ", shape) + ") gives no " + GetRoleText(missing) + "; nothing is extracted");
            return;
        }

        if (kind is AliasKind.L or AliasKind.LC)
        {
            this.AddText(bound, null, false);
        }
        else
        {
            this.AddPlural(bound, null);
        }
    }

    private List<AliasDeclaration> GetAliasDeclarations(string name)
    {
        // The wrappers of that name in the project: methods and local functions whose body calls the shorthand, a manager or catalog method
        // or another alias. A method of that name that does none of these (in any class) is not the wrapper.
        if (this.aliasDeclarations.TryGetValue(name, out var declarations))
        {
            return declarations;
        }

        // Added before it is filled, so aliases that call each other end.
        declarations = new List<AliasDeclaration>();
        this.aliasDeclarations.Add(name, declarations);
        foreach (var node in this.project.Trees.SelectMany(x => x.GetRoot().DescendantNodes()).Where(x => GetFunctionName(x) == name))
        {
            var calls = node.DescendantNodes().OfType<InvocationExpressionSyntax>()
                .Select(x => (Invocation: x, Name: GetMethodName(x.Expression, out _)))
                .Where(x => x.Name != null && x.Name != name && (WrappedNames.Contains(x.Name) || this.aliases.ContainsKey(x.Name)))
                .ToList();
            if (calls.Count == 0)
            {
                continue;
            }

            var declaration = new AliasDeclaration(name, node);
            var inner = calls.FirstOrDefault(x => x.Name is "L" or "LC" or "LN" or "LNC" || this.aliases.ContainsKey(x.Name!));
            if (inner.Invocation != null)
            {
                var innerKind = this.aliases.TryGetValue(inner.Name!, out var aliasKind) ? aliasKind : Enum.Parse<AliasKind>(inner.Name!);
                declaration.SetBody(innerKind, this.BindInner(inner.Invocation, inner.Name!, innerKind));
            }
            else
            {
                SetManagerBody(declaration, calls[0].Invocation, calls[0].Name!);
            }

            declarations.Add(declaration);
        }

        return declarations;
    }

    private Dictionary<string, ExpressionSyntax> BindInner(InvocationExpressionSyntax invocation, string name, AliasKind kind)
    {
        // The call in a wrapper's body: another alias of the project is read by its own declaration, whose parameters may be in any order.
        if (this.aliases.ContainsKey(name))
        {
            GetMethodName(invocation.Expression, out var receiver);
            foreach (var declaration in this.GetAliasDeclarations(name))
            {
                if (declaration.BodyKind == kind && declaration.TryGetArguments(invocation, receiver, out var arguments))
                {
                    return declaration.BindByRoles(arguments);
                }
            }
        }

        return BindShape(GetArguments(invocation.ArgumentList.Arguments), Aliases.GetParameters(kind));
    }

    private HashSet<string>? GetPassThroughParameters(InvocationExpressionSyntax invocation)
    {
        // Inside an alias's own body (or a local function or lambda in it), a text, context or plural that is a parameter is the caller's
        // text passed through: nothing to extract and nothing to report.
        HashSet<string>? parameters = null;
        foreach (var ancestor in invocation.Ancestors())
        {
            if (ancestor is BaseTypeDeclarationSyntax)
            {
                return null;
            }

            foreach (var parameter in GetParameters(ancestor))
            {
                (parameters ??= new HashSet<string>(StringComparer.Ordinal)).Add(parameter.Identifier.ValueText);
            }

            if (GetFunctionName(ancestor) is { } name && this.aliases.ContainsKey(name))
            {
                return parameters;
            }
        }

        return null;
    }

    private bool IsPassThrough(ExpressionSyntax argument)
    {
        return this.passThroughParameters != null && Unwrap(argument) is IdentifierNameSyntax identifier && this.passThroughParameters.Contains(identifier.Identifier.ValueText);
    }

    private string GetWrapperHint(ExpressionSyntax argument, string id)
    {
        // A parameter of the enclosing method passed to the shorthand (or an alias): the method may be a wrapper the user can declare as an
        // alias, with the shape of that call, when every context, text and plural text it passes is one of its parameters.
        if (this.hintKind is null || this.currentInvocation is null || Unwrap(argument) is not IdentifierNameSyntax identifier)
        {
            return string.Empty;
        }

        var function = argument.Ancestors().FirstOrDefault(x => x is MethodDeclarationSyntax or LocalFunctionStatementSyntax);
        if (function is null)
        {
            return string.Empty;
        }

        var parameters = new HashSet<string>(GetParameters(function).Select(x => x.Identifier.ValueText), StringComparer.Ordinal);
        if (!parameters.Contains(identifier.Identifier.ValueText))
        {
            return string.Empty;
        }

        var name = GetFunctionName(function);
        var kind = Enum.Parse<AliasKind>(this.hintKind);
        foreach (var (role, value) in BindShape(GetArguments(this.currentInvocation.ArgumentList.Arguments), Aliases.GetParameters(kind)))
        {
            if (role != Count && !(Unwrap(value) is IdentifierNameSyntax passed && parameters.Contains(passed.Identifier.ValueText)))
            {
                return "; " + name + " passes a fixed " + GetRoleText(role) + " ('" + value + "') to " + this.hintKind + ", so it cannot be declared as an alias: call " + this.hintKind + " where the text is, or write #pragma warning disable " + id + " here";
            }
        }

        return "; if " + name + " is your own wrapper, declare it with <SundewGetTextAlias Include=\"" + name + "\" As=\"" + this.hintKind + "\" /> in the project, so sgx extracts its calls";
    }

    private string? GetShorthandDomain(ExpressionSyntax? receiver)
    {
        // new DomainTexts(manager, "domain").L(...) names its domain; Texts.L, For(manager).L and a bare L use the project's.
        if (receiver is ObjectCreationExpressionSyntax creation
            && creation.Type is IdentifierNameSyntax { Identifier.ValueText: "DomainTexts" } or QualifiedNameSyntax { Right.Identifier.ValueText: "DomainTexts" }
            && creation.ArgumentList?.Arguments.Count == 2)
        {
            var arguments = creation.ArgumentList.Arguments;
            return this.ResolveDomain((arguments.FirstOrDefault(x => x.NameColon?.Name.Identifier.ValueText == Domain) ?? arguments[1]).Expression);
        }

        return null;
    }

    private string? ResolveDomain(ExpressionSyntax expression)
    {
        var value = this.project.Constants.Evaluate(expression);
        if (value != null || this.IsPassThrough(expression))
        {
            return value;
        }

        var lastName = expression switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
            _ => null,
        };
        if (lastName == "Domain")
        {
            return null;
        }

        this.Report(SgxDiagnostics.Assumed, expression, "the domain '" + expression + "' is not a literal, Texts.Domain or a constant of the project; the project's domain is assumed");
        return null;
    }

    private void AddText(Dictionary<string, ExpressionSyntax>? bound, string? domain, bool alwaysFormatted)
    {
        if (bound is null || (!bound.TryGetValue(Text, out var textArgument) && !bound.TryGetValue("format", out textArgument)))
        {
            return;
        }

        if (!this.TryGetContext(bound, out var context))
        {
            return;
        }

        var text = this.Analyze(textArgument);
        if (text is null)
        {
            return;
        }

        var msgId = text.Constant ?? MsgIdShape.Create(text.Parts!).MsgId;
        var isFormatted = alwaysFormatted || bound.ContainsKey(Arguments) || (text.Constant is null && text.Parts!.Any(x => x.IsHole));
        this.Add(domain, context, msgId, null, isFormatted, textArgument);
    }

    private void AddPlural(Dictionary<string, ExpressionSyntax>? bound, string? domain)
    {
        if (bound is null || !bound.TryGetValue(Text, out var textArgument) || !bound.TryGetValue(PluralText, out var pluralArgument))
        {
            return;
        }

        if (!this.TryGetContext(bound, out var context))
        {
            return;
        }

        var text = this.Analyze(textArgument);
        var plural = this.Analyze(pluralArgument);
        if (text is null || plural is null)
        {
            return;
        }

        string msgId;
        string msgIdPlural;
        if (plural.Constant != null)
        {
            // A constant plural text gives no shape: the msgids are the texts' own (LocalizationManager.CreatePlural).
            msgId = text.Constant ?? MsgIdShape.Create(text.Parts!).MsgId;
            msgIdPlural = plural.Constant;
        }
        else
        {
            var shape = text.Constant != null ? MsgIdShape.CreatePlural(plural.Parts!, text.Constant) : MsgIdShape.CreatePlural(plural.Parts!, text.Parts!);
            msgId = shape.MsgId;
            msgIdPlural = shape.PluralMsgId!;
        }

        this.Add(domain, context, msgId, msgIdPlural, true, textArgument);
    }

    private void AddManagerText(Dictionary<string, ExpressionSyntax>? bound, bool isFormat)
    {
        if (bound is null || !bound.TryGetValue(Domain, out var domainArgument))
        {
            return;
        }

        this.AddText(bound, this.ResolveDomain(domainArgument), isFormat);
    }

    private void AddManagerPlural(Dictionary<string, ExpressionSyntax>? bound)
    {
        if (bound is null || !bound.TryGetValue(Domain, out var domainArgument))
        {
            return;
        }

        this.AddPlural(bound, this.ResolveDomain(domainArgument));
    }

    private void AddRunTimeFormat(Dictionary<string, ExpressionSyntax>? bound, string textParameter, string? pluralParameter)
    {
        // GetFormattedString and GetFormattedPluralString take formats known only at run time, as XAML gives them: with arguments, a named
        // format is looked up without its alignments and formats (LocalizationManager.TranslateFormat, NamedFormat.LookupMsgId); else
        // as written.
        if (bound is null || !bound.TryGetValue(Domain, out var domainArgument) || !bound.TryGetValue(textParameter, out var textArgument)
            || !bound.TryGetValue(FormatArguments, out var argumentsArgument))
        {
            return;
        }

        ExpressionSyntax? pluralArgument = null;
        if (pluralParameter != null && !bound.TryGetValue(pluralParameter, out pluralArgument))
        {
            return;
        }

        if (!this.TryGetContext(bound, out var context))
        {
            return;
        }

        var domain = this.ResolveDomain(domainArgument);
        var text = this.AnalyzeString(textArgument);
        var pluralText = pluralArgument is null ? null : this.AnalyzeString(pluralArgument);
        if (text is null || (pluralArgument != null && pluralText is null))
        {
            return;
        }

        var hasArguments = !IsEmptyArray(argumentsArgument);
        var layout = NamedHoles.GetArgumentNames(text, pluralText, new List<string>());
        var isNamedLookup = hasArguments && layout == NamedLayout.Named;
        var msgId = isNamedLookup ? NamedHoles.GetCatalogMsgId(text, layout) : text;
        var msgIdPlural = pluralText is null ? null : (isNamedLookup ? NamedHoles.GetCatalogMsgId(pluralText, layout) : pluralText);
        this.Add(domain, context, msgId, msgIdPlural, hasArguments || pluralText != null, textArgument);
    }

    private string? AnalyzeString(ExpressionSyntax argument)
    {
        // A string parameter: a constant is the msgid; an interpolated string with holes is formatted before the call.
        if (this.IsPassThrough(argument))
        {
            return null;
        }

        var constant = this.project.Constants.Evaluate(argument);
        if (constant != null)
        {
            return constant;
        }

        if (IsInterpolation(argument) && HasHoles(argument))
        {
            this.Report(SgxDiagnostics.FormattedBeforeCall, argument, "the method takes a string: the interpolated string is formatted before the call ('" + argument + "'), so the run time looks up the formatted text");
            return null;
        }

        return this.Analyze(argument)?.Constant;
    }

    private void AddGet(InvocationExpressionSyntax invocation, (AliasKind Kind, string[] ManagerParameters, string[]? CatalogParameters) shape)
    {
        var arguments = invocation.ArgumentList.Arguments;
        var managerParameters = shape.ManagerParameters;
        var catalogParameters = shape.CatalogParameters!;
        var isPlural = shape.Kind is AliasKind.LN or AliasKind.LNC;
        if (IsManagerForm(arguments, managerParameters, catalogParameters))
        {
            var bound = Bind(arguments, managerParameters, managerParameters.Length, false);
            if (isPlural)
            {
                this.AddManagerPlural(bound);
            }
            else
            {
                this.AddManagerText(bound, false);
            }

            return;
        }

        if (Fits(arguments, managerParameters, false) && arguments.Take(managerParameters.Length - (isPlural ? 1 : 0)).All(x => IsLiteralLike(x.Expression)))
        {
            this.Report(SgxDiagnostics.Assumed, arguments[0].Expression, "the call is read as the catalog form (" + string.Join(", ", catalogParameters) + ", args); write Texts.Domain or a constant for the domain of the manager form");
        }

        var catalogBound = Bind(arguments, catalogParameters, catalogParameters.Length, true);
        if (isPlural)
        {
            if (catalogBound != null && catalogBound.TryGetValue("n", out var n))
            {
                catalogBound[Count] = n;
            }

            this.AddPlural(catalogBound, null);
        }
        else
        {
            this.AddText(catalogBound, null, false);
        }
    }

    private void AddLocalizable(SeparatedSyntaxList<ArgumentSyntax> arguments)
    {
        var bound = arguments.Count == 1 ? Bind(arguments, new[] { Text }, 1, false) : Bind(arguments, new[] { Context, Text }, 2, false);
        if (bound is null || !bound.TryGetValue(Text, out var textArgument))
        {
            return;
        }

        if (IsInterpolation(textArgument) && HasHoles(textArgument) && this.project.Constants.Evaluate(textArgument) is null)
        {
            this.Report(SgxDiagnostics.FormattedBeforeCall, textArgument, "Localizable takes a string: the interpolated string is formatted before the call, so the run time looks up the formatted text");
            return;
        }

        this.AddText(bound, null, false);
    }

    private void AddEnumLookup(InvocationExpressionSyntax invocation, Dictionary<string, ExpressionSyntax>? bound)
    {
        if (bound is null || !bound.TryGetValue(Context, out var contextArgument) || contextArgument.IsKind(SyntaxKind.NullLiteralExpression))
        {
            return;
        }

        var context = this.project.Constants.Evaluate(contextArgument);
        if (context is null)
        {
            if (!this.IsPassThrough(contextArgument))
            {
                this.Report(SgxDiagnostics.NotConstant, contextArgument, "the context '" + contextArgument + "' is not a constant; the enum texts under it are not extracted");
            }

            return;
        }

        var line = contextArgument.GetLocation().GetLineSpan().StartLinePosition;
        this.EnumLookups.Add((context, this.project.GetPath(invocation.SyntaxTree), line.Line + 1));
        this.Report(SgxDiagnostics.EnumContext, contextArgument, "an enum is looked up under the context '" + context + "'; the texts of every [LocalizedEnum] enum of the project are extracted under it (Localizable(\"" + context + "\", \"...\") says it exactly)");
    }

    private bool TryGetContext(Dictionary<string, ExpressionSyntax> bound, out string? context)
    {
        context = null;
        if (!bound.TryGetValue(Context, out var contextArgument) || contextArgument.IsKind(SyntaxKind.NullLiteralExpression))
        {
            return true;
        }

        context = this.project.Constants.Evaluate(contextArgument);
        if (context != null)
        {
            return true;
        }

        if (!this.IsPassThrough(contextArgument))
        {
            this.Report(SgxDiagnostics.NotConstant, contextArgument, "the context '" + contextArgument + "' is not a constant; the text is not extracted" + this.GetWrapperHint(contextArgument, SgxDiagnostics.NotConstant));
        }

        return false;
    }

    private TextValue? Analyze(ExpressionSyntax argument)
    {
        if (this.IsPassThrough(argument))
        {
            return null;
        }

        var constant = this.project.Constants.Evaluate(argument);
        if (constant != null)
        {
            if (IsInterpolation(argument) && HasHoles(argument))
            {
                // Every hole is a constant string that sgx can see, so the compiler makes the interpolated string a constant, which binds the
                // string overload (L(string), GetString(string, ...)): the run time looks the constant up, not a named msgid.
                this.Report(SgxDiagnostics.ConstantHoles, argument, "every hole of the interpolated string is a constant string, so it is the constant '" + constant + "' and binds the string overload; that is what is extracted");
            }

            return new TextValue(constant, null);
        }

        if (IsInterpolation(argument))
        {
            var holes = new List<InterpolationSyntax>();
            var parts = SyntaxParts.TryGetParts(argument, null, holes);
            if (parts != null)
            {
                foreach (var hole in holes)
                {
                    if (hole.AlignmentClause is { } alignment && !IsIntegerLiteral(alignment.Value))
                    {
                        this.Report(SgxDiagnostics.ConstantAlignment, alignment.Value, "the alignment '" + alignment.Value + "' is not a number; the msgid does not hold it, and the indexed format uses its value only at run time");
                    }
                }

                return new TextValue(null, parts);
            }
        }

        if (argument is InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "Localizable" } or MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Localizable" } })
        {
            // L(Localizable("...")): the inner call is extracted on its own.
            return null;
        }

        if (HasHoles(argument) && argument.DescendantNodesAndSelf().OfType<InterpolatedStringExpressionSyntax>().Any())
        {
            this.Report(SgxDiagnostics.FormattedBeforeCall, argument, "the interpolated string is formatted before the call ('" + argument + "'), so the run time looks up the formatted text; pass the interpolated string alone");
            return null;
        }

        if (CSharpConstants.IsName(argument))
        {
            this.Report(SgxDiagnostics.NotExtracted, argument, "'" + argument + "' is not a constant of the project (a LocalizableText, a variable or a constant from elsewhere); nothing is extracted here" + this.GetWrapperHint(argument, SgxDiagnostics.NotExtracted));
            return null;
        }

        this.Report(SgxDiagnostics.NotConstant, argument, "the text '" + argument + "' is not a constant; nothing is extracted" + this.GetWrapperHint(argument, SgxDiagnostics.NotConstant));
        return null;
    }

    private void Add(string? domain, string? context, string msgId, string? msgIdPlural, bool isFormatted, ExpressionSyntax textArgument)
    {
        if (msgId.Length == 0)
        {
            this.Report(SgxDiagnostics.EmptyMsgId, textArgument, "the text is empty; an empty msgid is the catalog's header");
            return;
        }

        var line = textArgument.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
        this.texts.Add(new ExtractedText(domain, context, msgId, msgIdPlural, isFormatted, this.project.GetPath(textArgument.SyntaxTree), line, TranslatorComments.Get(textArgument)));
    }

    private void Report(string id, SyntaxNode node, string message)
    {
        var position = node.GetLocation().GetLineSpan().StartLinePosition;
        this.diagnostics.Add(SgxDiagnostics.Create(id, this.project.GetPath(node.SyntaxTree), position.Line + 1, position.Character + 1, message));
    }

    /// <summary>
    /// A text argument: a constant, or the parts of an interpolated string.
    /// </summary>
    /// <param name="Constant">The constant value, or <see langword="null"/>.</param>
    /// <param name="Parts">The parts, or <see langword="null"/>.</param>
    private sealed record TextValue(string? Constant, List<MsgIdPart>? Parts);

    /// <summary>
    /// A declaration of an alias in the project: a method or local function of that name whose body calls the shorthand, a manager or
    /// catalog method or another alias, with how its parameters reach the first shorthand or alias call of its body.
    /// </summary>
    private sealed class AliasDeclaration
    {
        private readonly Dictionary<string, string> roles = new Dictionary<string, string>(StringComparer.Ordinal);

        public AliasDeclaration(string name, SyntaxNode node)
        {
            this.Parameters = GetParameters(node).ToList();
            this.ContainingType = node.Ancestors().OfType<BaseTypeDeclarationSyntax>().FirstOrDefault()?.Identifier.ValueText ?? string.Empty;
            this.IsExtension = this.Parameters.Count > 0 && this.Parameters[0].Modifiers.Any(x => x.IsKind(SyntaxKind.ThisKeyword));
            var hasParams = this.Parameters.Count > 0 && this.Parameters[^1].Modifiers.Any(x => x.IsKind(SyntaxKind.ParamsKeyword));
            this.Minimum = this.Parameters.Count(x => !IsOptional(x));
            this.Maximum = hasParams ? int.MaxValue : this.Parameters.Count;
            this.Display = (this.ContainingType.Length > 0 ? this.ContainingType + "." : string.Empty) + name + "(" + string.Join(", ", this.Parameters.Select(x => (x.Type + " " + x.Identifier.ValueText).Trim())) + ")";
        }

        /// <summary>Gets the parameters.</summary>
        public List<ParameterSyntax> Parameters { get; }

        /// <summary>Gets the name of the type that declares it, or an empty string.</summary>
        public string ContainingType { get; }

        /// <summary>Gets a value indicating whether it is an extension method.</summary>
        public bool IsExtension { get; }

        /// <summary>Gets the least number of arguments it takes.</summary>
        public int Minimum { get; }

        /// <summary>Gets the most arguments it takes.</summary>
        public int Maximum { get; }

        /// <summary>Gets how it is shown in messages.</summary>
        public string Display { get; }

        /// <summary>Gets the shape of the shorthand or alias its body passes its parameters to, or <see langword="null"/> when its body calls only manager or catalog methods.</summary>
        public AliasKind? BodyKind { get; private set; }

        /// <summary>Gets the context, text and plural text its body passes that are not its parameters.</summary>
        public List<(string Role, ExpressionSyntax Value)> Fixed { get; } = new List<(string Role, ExpressionSyntax Value)>();

        /// <summary>Gets what tells its overloads apart: the body's shape, the role of each parameter and what it fixes.</summary>
        public string Signature => this.BodyKind + "|" + string.Join(",", this.Parameters.Select(x => this.roles.TryGetValue(x.Identifier.ValueText, out var role) ? role : "-")) + "|" + string.Join(",", this.Fixed.Select(x => x.Role));

        public void SetBody(AliasKind kind, Dictionary<string, ExpressionSyntax> innerArguments)
        {
            this.BodyKind = kind;
            var names = new HashSet<string>(this.Parameters.Select(x => x.Identifier.ValueText), StringComparer.Ordinal);
            foreach (var (role, value) in innerArguments)
            {
                if (Unwrap(value) is IdentifierNameSyntax identifier && names.Contains(identifier.Identifier.ValueText))
                {
                    this.roles[identifier.Identifier.ValueText] = role;
                }
                else if (role != Count)
                {
                    this.Fixed.Add((role, value));
                }
            }
        }

        public bool TryGetArguments(InvocationExpressionSyntax invocation, ExpressionSyntax? receiver, out List<(string? Name, ExpressionSyntax Expression)> arguments)
        {
            // An extension called on its receiver ("Open".Tr()) gets the receiver as its first argument; called through its type, it does not.
            arguments = GetArguments(invocation.ArgumentList.Arguments);
            if (this.IsExtension && receiver != null && GetLastName(receiver) != this.ContainingType)
            {
                arguments.Insert(0, (null, receiver));
            }

            if (arguments.Count < this.Minimum || arguments.Count > this.Maximum)
            {
                return false;
            }

            // Every name is a parameter's, no parameter is given twice, and every one without a default is given.
            var names = this.Parameters.Select(x => x.Identifier.ValueText).ToList();
            var given = arguments.Where((x, i) => x.Name != null || i < names.Count).Select((x, i) => x.Name ?? names[i]).ToList();
            return given.All(names.Contains) && given.Distinct(StringComparer.Ordinal).Count() == given.Count
                && this.Parameters.All(x => IsOptional(x) || given.Contains(x.Identifier.ValueText));
        }

        public Dictionary<string, ExpressionSyntax> BindByRoles(List<(string? Name, ExpressionSyntax Expression)> arguments)
        {
            // Each argument to its parameter (by its index, as in Bind, or name), and each parameter to the role its body gives it.
            var bound = new Dictionary<string, ExpressionSyntax>(StringComparer.Ordinal);
            for (var position = 0; position < arguments.Count; position++)
            {
                var (name, expression) = arguments[position];
                var parameter = name ?? (position < this.Parameters.Count ? this.Parameters[position].Identifier.ValueText : null);
                if (parameter != null && this.roles.TryGetValue(parameter, out var role))
                {
                    bound[role] = expression;
                }
            }

            // A context that is not given is its parameter's default.
            foreach (var parameter in this.Parameters)
            {
                if (parameter.Default is { } defaultValue && this.roles.TryGetValue(parameter.Identifier.ValueText, out var role) && role == Context)
                {
                    bound.TryAdd(role, defaultValue.Value);
                }
            }

            return bound;
        }

        public bool TakesStrings(string[] shape)
        {
            // Whether the parameters that take its text and plural text are strings: then an interpolated string is formatted before the call.
            var textParameters = this.BodyKind != null
                ? this.Parameters.Where(x => this.roles.TryGetValue(x.Identifier.ValueText, out var role) && role is Text or PluralText).ToList()
                : shape.Select((x, i) => (Role: x, Index: i)).Where(x => x.Role is Text or PluralText && x.Index < this.Parameters.Count).Select(x => this.Parameters[x.Index]).ToList();
            return textParameters.Count > 0 && textParameters.All(x => IsStringTypeSyntax(x.Type));
        }

        private static bool IsOptional(ParameterSyntax parameter)
        {
            return parameter.Default != null || parameter.Modifiers.Any(x => x.IsKind(SyntaxKind.ParamsKeyword));
        }
    }
}
