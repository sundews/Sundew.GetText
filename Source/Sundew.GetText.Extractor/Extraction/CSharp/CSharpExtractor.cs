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
    private const string Domain = CallSyntax.Domain;
    private const string Context = CallSyntax.Context;
    private const string Text = CallSyntax.Text;
    private const string PluralText = CallSyntax.PluralText;
    private const string Count = CallSyntax.Count;
    private const string Value = "value";
    private const string Arguments = CallSyntax.Arguments;
    private const string Format = "format";
    private const string FormatArguments = "arguments";

    private readonly CSharpProject project;
    private readonly List<ExtractedText> texts;
    private readonly List<SgxDiagnostic> diagnostics;
    private readonly IReadOnlyDictionary<string, AliasKind> aliases;
    private readonly AliasReader aliasReader;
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
    /// <param name="generated">The names of the aliases whose method is generated, or <see langword="null"/> for none.</param>
    public CSharpExtractor(CSharpProject project, List<ExtractedText> texts, List<SgxDiagnostic> diagnostics, IReadOnlyDictionary<string, AliasKind>? aliases = null, IReadOnlySet<string>? generated = null)
    {
        this.project = project;
        this.texts = texts;
        this.diagnostics = diagnostics;
        this.aliases = aliases ?? new Dictionary<string, AliasKind>(StringComparer.Ordinal);
        this.aliasReader = new AliasReader(this.aliases, new SyntaxAliasProject(project, this.aliases.Where(x => generated?.Contains(x.Key) == true)));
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
            var name = CallSyntax.GetMethodName(invocation.Expression, out var receiver);
            if (name != null && !CallSyntax.IsStringType(receiver))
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

    private static Dictionary<string, ExpressionSyntax> BindDeclared(IReadOnlyList<(string? Name, ExpressionSyntax Expression)> arguments, string[] parameters, IReadOnlyList<string> declaredNames)
    {
        // By position (an argument's index, as in Bind), and by name: the declaration's names mapped to the shape by position. Arguments after the shape's (params arguments, an optional caller expression) are not texts.
        var bound = new Dictionary<string, ExpressionSyntax>(StringComparer.Ordinal);
        for (var position = 0; position < arguments.Count; position++)
        {
            var (name, expression) = arguments[position];
            if (name != null)
            {
                var index = CallSyntax.IndexOf(declaredNames, name);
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

    private static string GetRoleText(string role)
    {
        return role switch
        {
            Context => "context",
            PluralText => "plural text",
            _ => "text",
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
                this.AddText(CallSyntax.Bind(arguments, new[] { Text }, 1, false), this.GetShorthandDomain(receiver), false);
                break;
            case "LC":
                this.AddText(CallSyntax.Bind(arguments, new[] { Context, Text }, 2, false), this.GetShorthandDomain(receiver), false);
                break;
            case "LN":
                this.AddPlural(CallSyntax.Bind(arguments, new[] { Text, PluralText, Count, "countExpression" }, 3, false), this.GetShorthandDomain(receiver));
                break;
            case "LNC":
                this.AddPlural(CallSyntax.Bind(arguments, new[] { Context, Text, PluralText, Count, "countExpression" }, 4, false), this.GetShorthandDomain(receiver));
                break;
            case "Localizable":
                this.AddLocalizable(arguments);
                break;
            case "Text" when arguments.Count == 2:
                this.AddManagerText(CallSyntax.Bind(arguments, new[] { Domain, Text }, 2, false), false);
                break;
            case "Particular" when arguments.Count == 3:
                this.AddManagerText(CallSyntax.Bind(arguments, new[] { Domain, Context, Text }, 3, false), false);
                break;
            case "Plural":
                this.AddManagerPlural(CallSyntax.Bind(arguments, new[] { Domain, Text, PluralText, Count, "countExpression" }, 4, false));
                break;
            case "ParticularPlural":
                this.AddManagerPlural(CallSyntax.Bind(arguments, new[] { Domain, Context, Text, PluralText, Count, "countExpression" }, 5, false));
                break;
            case "Format" when arguments.Count == 2:
                this.AddManagerText(CallSyntax.Bind(arguments, new[] { Domain, "format" }, 2, false), true);
                break;
            case "Format" when arguments.Count == 4:
                this.AddManagerText(CallSyntax.Bind(arguments, new[] { Domain, Context, "format", "argumentCount" }, 4, false), true);
                break;
            case "ParticularFormat":
                this.AddManagerText(CallSyntax.Bind(arguments, new[] { Domain, Context, "format" }, 3, false), true);
                break;
            case "GetString":
            case "GetParticularString":
            case "GetPluralString":
            case "GetParticularPluralString":
                this.AddGet(invocation, CallSyntax.GetManagerShape(name)!.Value);
                break;
            case "GetFormattedString":
                this.AddRunTimeFormat(CallSyntax.Bind(arguments, new[] { Domain, Context, Format, FormatArguments }, 4, false), Format, null);
                break;
            case "GetFormattedPluralString":
                this.AddRunTimeFormat(CallSyntax.Bind(arguments, new[] { Domain, Context, Text, PluralText, Count, FormatArguments }, 6, false), Text, PluralText);
                break;
            case "EnumText":
            case "GetEnumString":
                this.AddEnumLookup(invocation, CallSyntax.Bind(arguments, new[] { Value, Context }, 1, false));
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
        var declarations = this.aliasReader.GetDeclarations(name);
        Dictionary<string, ExpressionSyntax> bound;
        var takesStrings = false;
        if (declarations.Count == 0)
        {
            if (this.undeclaredAliases.Add(name))
            {
                this.Report(SgxDiagnostics.AliasByName, invocation, "the alias '" + name + "' has no declaration in this project that calls L, LC, LN, LNC or another alias, so its calls are read by name alone, whatever their receiver, into this project's domain; a wrapper declared in a referenced project looks its texts up in that project's domain; with Generate=\"true\" on its item, it is generated in this project");
            }

            bound = CallSyntax.BindShape(CallSyntax.GetArguments(invocation.ArgumentList.Arguments), shape);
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
                if (this.passThroughParameters != null && fitting[0].Arguments.TrueForAll(x => this.IsPassThrough(x.Expression) || (!IsInterpolation(x.Expression) && this.project.Constants.Evaluate(x.Expression) is null)))
                {
                    // One overload passes its parameters on to another: there is no text here.
                    return;
                }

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

                bound = declaration.BindByRoles(arguments, kind);
            }
            else
            {
                bound = BindDeclared(arguments, shape, declaration.Parameters.Select(x => x.Identifier.ValueText).ToList());
            }

            takesStrings = fitting.All(x => x.Declaration.TakesStrings(shape));
            var receiverName = receiver is null ? null : CallSyntax.GetLastName(receiver);
            if (receiver != null && !fitting.Any(x => x.Declaration.IsExtension) && !declarations.Any(x => x.ContainingType == receiverName)
                && ((receiverName is { Length: > 0 } && char.IsUpper(receiverName[0])) || fitting.TrueForAll(x => x.Declaration.IsStatic)))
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

            foreach (var parameter in CallSyntax.GetParameters(ancestor))
            {
                (parameters ??= new HashSet<string>(StringComparer.Ordinal)).Add(parameter.Identifier.ValueText);
            }

            if (CallSyntax.GetFunctionName(ancestor) is { } name && this.aliases.ContainsKey(name))
            {
                return parameters;
            }
        }

        return null;
    }

    private bool IsPassThrough(ExpressionSyntax argument)
    {
        return this.passThroughParameters != null && CallSyntax.Unwrap(argument) is IdentifierNameSyntax identifier && this.passThroughParameters.Contains(identifier.Identifier.ValueText);
    }

    private string GetWrapperHint(ExpressionSyntax argument, string id)
    {
        // A parameter of the enclosing method passed to the shorthand (or an alias): the method may be a wrapper the user can declare as an
        // alias, with the shape of that call, when every context, text and plural text it passes is one of its parameters.
        if (this.hintKind is null || this.currentInvocation is null || CallSyntax.Unwrap(argument) is not IdentifierNameSyntax identifier)
        {
            return string.Empty;
        }

        var function = argument.Ancestors().FirstOrDefault(x => x is MethodDeclarationSyntax or LocalFunctionStatementSyntax);
        if (function is null)
        {
            return string.Empty;
        }

        var parameters = new HashSet<string>(CallSyntax.GetParameters(function).Select(x => x.Identifier.ValueText), StringComparer.Ordinal);
        if (!parameters.Contains(identifier.Identifier.ValueText))
        {
            return string.Empty;
        }

        var name = CallSyntax.GetFunctionName(function);
        var kind = Enum.Parse<AliasKind>(this.hintKind);
        foreach (var (role, value) in CallSyntax.BindShape(CallSyntax.GetArguments(this.currentInvocation.ArgumentList.Arguments), Aliases.GetParameters(kind)))
        {
            if (role != Count && !(CallSyntax.Unwrap(value) is IdentifierNameSyntax passed && parameters.Contains(passed.Identifier.ValueText)))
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

        var shape = text.Constant is null ? MsgIdShape.Create(text.Parts!) : null;
        var isFormatted = alwaysFormatted || bound.ContainsKey(Arguments) || shape?.ArgumentCount > 0;
        this.Add(domain, context, text.Constant ?? shape!.MsgId, null, isFormatted, textArgument, shape?.Names, shape?.Suffixes);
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

        // A constant plural text gives no shape: the msgids are the texts' own (LocalizationManager.CreatePlural).
        var shape = plural.Constant != null
            ? (text.Constant != null ? null : MsgIdShape.Create(text.Parts!))
            : text.Constant != null ? MsgIdShape.CreatePlural(plural.Parts!, text.Constant) : MsgIdShape.CreatePlural(plural.Parts!, text.Parts!);
        this.Add(domain, context, text.Constant ?? shape!.MsgId, plural.Constant ?? shape!.PluralMsgId!, true, textArgument, shape?.Names, shape?.Suffixes);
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
        var names = new List<string>();
        var layout = NamedHoles.GetArgumentNames(text, pluralText, names);
        var isNamedLookup = hasArguments && layout == NamedLayout.Named;
        var msgId = isNamedLookup ? NamedHoles.GetCatalogMsgId(text, layout) : text;
        var msgIdPlural = pluralText is null ? null : (isNamedLookup ? NamedHoles.GetCatalogMsgId(pluralText, layout) : pluralText);
        this.Add(domain, context, msgId, msgIdPlural, hasArguments || pluralText != null, textArgument, names, isNamedLookup ? NamedHoles.GetSuffixes(text, pluralText, names) : null);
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
        if (CallSyntax.IsManagerForm(arguments, managerParameters, catalogParameters))
        {
            var bound = CallSyntax.Bind(arguments, managerParameters, managerParameters.Length, false);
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

        if (CallSyntax.Fits(arguments, managerParameters, false) && arguments.Take(managerParameters.Length - (isPlural ? 1 : 0)).All(x => CallSyntax.IsLiteralLike(x.Expression)))
        {
            this.Report(SgxDiagnostics.Assumed, arguments[0].Expression, "the call is read as the catalog form (" + string.Join(", ", catalogParameters) + ", args); write Texts.Domain or a constant for the domain of the manager form");
        }

        var catalogBound = CallSyntax.Bind(arguments, catalogParameters, catalogParameters.Length, true);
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
        var bound = arguments.Count == 1 ? CallSyntax.Bind(arguments, new[] { Text }, 1, false) : CallSyntax.Bind(arguments, new[] { Context, Text }, 2, false);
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

    private void Add(string? domain, string? context, string msgId, string? msgIdPlural, bool isFormatted, ExpressionSyntax textArgument, IReadOnlyList<string>? names, IReadOnlyList<string>? suffixes)
    {
        if (msgId.Length == 0)
        {
            this.Report(SgxDiagnostics.EmptyMsgId, textArgument, "the text is empty; an empty msgid is the catalog's header");
            return;
        }

        var line = textArgument.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
        this.texts.Add(new ExtractedText(domain, context, msgId, msgIdPlural, isFormatted, this.project.GetPath(textArgument.SyntaxTree), line, TranslatorComments.Get(textArgument))
        {
            Formats = names is null || suffixes is null ? Array.Empty<KeyValuePair<string, string>>() : ExtractedText.GetFormats(names, suffixes),
        });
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
}
