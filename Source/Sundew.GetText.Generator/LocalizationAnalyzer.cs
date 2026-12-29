// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationAnalyzer.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Sundew.GetText.Generator.Analysis;
using Sundew.GetText.Internal;

/// <summary>
/// Checks the calls of the localization shorthand, and of the user's own wrapper methods that are declared as aliases: texts must be extractable, plurals must fit their arguments, holes should
/// have names, live translations must not be static, another assembly's Texts must not be imported with using static, and the count text
/// of a plural must be the one the compiler fills in, a wrapper of another project must not be called for a text of this one, and a value converter must not return a translated string.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LocalizationAnalyzer : DiagnosticAnalyzer
{
    private const string InvalidFormat = "it is not a valid composite format; escape braces as {{ }}";
    private const string LocalizableMethod = "Localizable";

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(
        Diagnostics.NonConstantText,
        Diagnostics.MethodGroup,
        Diagnostics.PluralPlaceholders,
        Diagnostics.CountNotAnArgument,
        Diagnostics.SingularArguments,
        Diagnostics.StaticLiveTranslation,
        Diagnostics.ForeignTexts,
        Diagnostics.UnnamedHole,
        Diagnostics.HoleNameTaken,
        Diagnostics.ConstantInterpolation,
        Diagnostics.WrittenCountText,
        Diagnostics.WrapperOfAnotherProject,
        Diagnostics.TranslatedByConverter);

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static compilationContext =>
        {
            var methods = LocalizationMethods.TryCreate(compilationContext.Compilation);
            if (methods is null)
            {
                return;
            }

            var aliases = AliasMethods.TryCreate(methods, compilationContext.Options.AnalyzerConfigOptionsProvider.GlobalOptions);
            compilationContext.RegisterOperationAction(x => AnalyzeInvocation(x, methods, aliases), OperationKind.Invocation);
            compilationContext.RegisterOperationAction(x => AnalyzeMethodReference(x, methods, aliases), OperationKind.MethodReference);
            compilationContext.RegisterSymbolAction(x => AnalyzeStatic(x, methods), SymbolKind.Field, SymbolKind.Property);
            compilationContext.RegisterSyntaxNodeAction(x => AnalyzeUsing(x, methods), SyntaxKind.UsingDirective);
            if (ValueConverters.TryCreate(methods, aliases) is { } converters)
            {
                compilationContext.RegisterOperationAction(x => AnalyzeReturn(x, converters), OperationKind.Return);
            }
        });
    }

    private static void AnalyzeReturn(OperationAnalysisContext context, ValueConverters converters)
    {
        var translated = converters.FindTranslatedStrings(((IReturnOperation)context.Operation).ReturnedValue);
        if (translated.Count == 0 || converters.FindConverterName(context.Operation, context.ContainingSymbol) is not { } name)
        {
            return;
        }

        foreach (var value in translated)
        {
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.TranslatedByConverter, value.Syntax.GetLocation(), name));
        }
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context, LocalizationMethods methods, AliasMethods? aliases)
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;
        if (aliases?.FindOfOtherProject(method) is { } other && !IsTranslated(invocation, other.Alias, methods))
        {
            // The text is looked up in the wrong catalog whatever else is wrong with the call.
            var remedy = aliases.IsOwnAlias(context.ContainingSymbol) ? "call '" + other.Kind + "' in this wrapper" : OtherProjectRemedy.Describe(invocation, other, methods);
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.WrapperOfAnotherProject, invocation.Syntax.GetLocation(), method.Name, method.ContainingAssembly.Name, other.Domain, remedy));
            return;
        }

        var alias = aliases?.Find(method);
        if (alias is null && !methods.MayTakeCountText(method))
        {
            return;
        }

        ReportWrittenCountTexts(context, invocation, alias);
        if (alias is null && !methods.IsLocalizationMethod(method))
        {
            return;
        }

        var isShorthand = method.Name != LocalizableMethod;
        IArgumentOperation? text = null;
        IArgumentOperation? pluralText = null;
        IArgumentOperation? count = null;
        IArgumentOperation? countExpression = null;
        foreach (var argument in invocation.Arguments)
        {
            var parameter = argument.Parameter;
            if (parameter is null)
            {
                continue;
            }

            var role = GetRole(parameter, alias);
            switch (role)
            {
                case LocalizationMethods.CountParameter:
                    count = argument;
                    continue;
                case LocalizationMethods.CountExpressionParameter:
                    countExpression = argument;
                    continue;
                case LocalizationMethods.TextParameter:
                    text = argument;
                    break;
                case LocalizationMethods.PluralTextParameter:
                    pluralText = argument;
                    break;
                case LocalizationMethods.ContextParameter:
                    break;
                default:
                    continue;
            }

            if (alias is null ? !IsExtractable(argument, parameter.Type, methods) : !IsExtractableInAlias(argument, parameter.Type, role, methods))
            {
                if (aliases != null && IsPassedOn(invocation, alias, aliases))
                {
                    continue;
                }

                context.ReportDiagnostic(Diagnostic.Create(Diagnostics.NonConstantText, argument.Syntax.GetLocation(), parameter.Name, method.Name));
            }
            else if (isShorthand && role != LocalizationMethods.ContextParameter && GetConstantInterpolation(argument) is { } constant)
            {
                context.ReportDiagnostic(Diagnostic.Create(Diagnostics.ConstantInterpolation, argument.Syntax.GetLocation(), parameter.Name, method.Name, constant));
            }
        }

        if (pluralText is not null)
        {
            if (alias?.FormatsPlural ?? count is not null)
            {
                // SGT0003 is an error, so it is asked last whether the text can be right as it is.
                AnalyzePlural(
                    context,
                    text,
                    pluralText,
                    count,
                    GetCountText(count, countExpression, alias, out var countTextKnown),
                    countTextKnown,
                    methods,
                    () => FormattedAgain.IsFormattedAgain(invocation) || (alias is not null && aliases!.MayFormatItself(method)));
            }
        }
        else if (text is not null && HandlerParts.TryRead(text.Value) is { } parts)
        {
            var shape = MsgIdShape.Create(parts.Parts);
            ReportFallbacks(context, shape, parts, null);
            ReportSharedNames(context, shape, parts, null);
        }
    }

    // A text that is translated already, such as in Show(L("Save")), is looked up nowhere again. A live text in a hole of an interpolated text
    // is only an argument.
    private static bool IsTranslated(IInvocationOperation invocation, AliasMethod alias, LocalizationMethods methods)
    {
        return invocation.Arguments.Any(x => x.Parameter is { } parameter
            && alias.GetRole(parameter.Ordinal) is LocalizationMethods.TextParameter or LocalizationMethods.PluralTextParameter
            && !IsInterpolated(x.Value.Syntax)
            && x.Value.DescendantsAndSelf().Any(y => y.Type is { } type && (methods.IsLiveTranslation(type) || SymbolEqualityComparer.Default.Equals(type, methods.LocalizableText))));
    }

    // The count text is filled in by the compiler, so writing it in the call is wrong use. The runtime cannot tell a
    // written text from the compiler's, so SGT0011 is an error. A method of your own may pass on its own [CallerArgumentExpression]
    // parameter, which its callers' compiler fills in, but only when that text names the holes of this call: the texts and the count are
    // its own parameters passed on too, the compiler fills the parameter in with the text of that count, and nothing assigns it.
    private static void ReportWrittenCountTexts(OperationAnalysisContext context, IInvocationOperation invocation, AliasMethod? alias)
    {
        foreach (var argument in invocation.Arguments)
        {
            if (argument.ArgumentKind != ArgumentKind.Explicit
                || argument.Parameter is not { } parameter
                || !(alias is null ? LocalizationMethods.IsCallerArgumentExpression(parameter) : alias.GetRole(parameter.Ordinal) == LocalizationMethods.CountExpressionParameter)
                || GetForwardingProblem(invocation, parameter, argument.Value, alias) is not { } problem)
            {
                continue;
            }

            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.WrittenCountText, argument.Syntax.GetLocation(), parameter.Name, invocation.TargetMethod.Name, problem));
        }
    }

    // Null when the argument passes on a [CallerArgumentExpression] parameter that holds the count text of this call's holes; otherwise the
    // remedy, and why the parameter passed on does not hold it.
    private static string? GetForwardingProblem(IInvocationOperation invocation, IParameterSymbol parameter, IOperation value, AliasMethod? alias)
    {
        const string Remove = "remove the argument";
        if (SkipConversions(value, false) is not IParameterReferenceOperation { Parameter: var forwarded })
        {
            return Remove;
        }

        var source = GetCallerArgumentExpressionSource(forwarded, out var reason);
        if (source is null)
        {
            return reason is null ? Remove : Remove + ": the parameter '" + forwarded.Name + "' passed on " + reason;
        }

        var problem = GetCountProblem(invocation, parameter, source) ?? GetTextProblem(invocation, source, alias) ?? GetAssignment(invocation, forwarded);
        return problem is null ? null : Remove + ": the parameter '" + forwarded.Name + "' passed on " + problem;
    }

    // The count passed in this call must be the parameter whose text the compiler fills the forwarded parameter in with.
    private static string? GetCountProblem(IInvocationOperation invocation, IParameterSymbol parameter, IParameterSymbol source)
    {
        var countName = LocalizationMethods.GetCallerArgumentExpressionName(parameter);
        var count = invocation.Arguments.FirstOrDefault(x => x.Parameter?.Name == countName);
        if (count is not null && SkipConversions(count.Value, true) is IParameterReferenceOperation reference && SymbolEqualityComparer.Default.Equals(reference.Parameter, source))
        {
            return null;
        }

        return "is filled in with the text of '" + source.Name + "', which is not the count passed here";
    }

    // The texts must come from the same caller as the count text: a text written here, or passed on from another method, has holes the
    // caller's count text cannot name, so setting Count would change only the form.
    private static string? GetTextProblem(IInvocationOperation invocation, IParameterSymbol source, AliasMethod? alias)
    {
        foreach (var argument in invocation.Arguments)
        {
            if (argument.Parameter is null || GetRole(argument.Parameter, alias) is not (LocalizationMethods.TextParameter or LocalizationMethods.PluralTextParameter))
            {
                continue;
            }

            if (SkipConversions(argument.Value, true) is not IParameterReferenceOperation reference
                || !SymbolEqualityComparer.Default.Equals(reference.Parameter.ContainingSymbol, source.ContainingSymbol))
            {
                return "holds the count text of its own caller, whose holes are not the '" + argument.Parameter.Name
                    + "' of this call; pass the texts on as parameters too, or leave the argument out so that the compiler fills in the count text of this call";
            }
        }

        return null;
    }

    // The parameter must hold the text the compiler filled in: nothing in its method assigns it, takes it by ref or out, or makes a ref to it.
    private static string? GetAssignment(IInvocationOperation invocation, IParameterSymbol forwarded)
    {
        var model = invocation.SemanticModel;
        if (model is null)
        {
            return null;
        }

        foreach (var reference in forwarded.ContainingSymbol.DeclaringSyntaxReferences)
        {
            if (reference.SyntaxTree != model.SyntaxTree)
            {
                continue;
            }

            foreach (var identifier in reference.GetSyntax().DescendantNodes().OfType<IdentifierNameSyntax>())
            {
                if (identifier.Identifier.ValueText == forwarded.Name
                    && IsWritten(identifier)
                    && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(identifier).Symbol, forwarded))
                {
                    return "is assigned or taken by reference at '" + identifier.Parent!.ToString() + "', so it may not hold the text the compiler filled in";
                }
            }
        }

        return null;
    }

    private static bool IsWritten(ExpressionSyntax expression)
    {
        SyntaxNode node = expression;
        while (node.Parent is ParenthesizedExpressionSyntax || node.Parent.IsKind(SyntaxKind.SuppressNullableWarningExpression))
        {
            node = node.Parent!;
        }

        switch (node.Parent)
        {
            case AssignmentExpressionSyntax assignment:
                return assignment.Left == node;
            case PrefixUnaryExpressionSyntax prefix:
                return prefix.IsKind(SyntaxKind.PreIncrementExpression) || prefix.IsKind(SyntaxKind.PreDecrementExpression) || prefix.IsKind(SyntaxKind.AddressOfExpression);
            case PostfixUnaryExpressionSyntax postfix:
                return postfix.IsKind(SyntaxKind.PostIncrementExpression) || postfix.IsKind(SyntaxKind.PostDecrementExpression);
            case RefExpressionSyntax:
                return true;
            case ArgumentSyntax argument:
                return argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword) || argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword)
                    || (argument.Parent is TupleExpressionSyntax tuple && IsWritten(tuple));
            default:
                return false;
        }
    }

    // The parameter whose argument text the compiler passes for a [CallerArgumentExpression] parameter. Null, with the reason, when the
    // compiler passes none: on a lambda, with a name that is not another parameter, with another caller info attribute that takes
    // precedence, or with the attribute only on the implementing part of a partial method or an explicit interface implementation.
    private static IParameterSymbol? GetCallerArgumentExpressionSource(IParameterSymbol parameter, out string? reason)
    {
        reason = null;
        if (parameter.ContainingSymbol is not IMethodSymbol method)
        {
            return null;
        }

        if (method.MethodKind == MethodKind.AnonymousFunction)
        {
            reason = "belongs to a lambda, and the compiler fills in no [CallerArgumentExpression] of a lambda's parameter";
            return null;
        }

        var callee = method;
        var calleeParameter = parameter;
        if (method.MethodKind == MethodKind.ExplicitInterfaceImplementation && method.ExplicitInterfaceImplementations.FirstOrDefault() is { } implemented)
        {
            // Callers call the interface's method, so its attribute is the one the compiler applies (CS8966 for the implementation's).
            callee = implemented;
            calleeParameter = implemented.Parameters[parameter.Ordinal];
            if (!LocalizationMethods.IsCallerArgumentExpression(calleeParameter))
            {
                reason = LocalizationMethods.IsCallerArgumentExpression(parameter)
                    ? "belongs to an explicit interface implementation, whose [CallerArgumentExpression] the compiler ignores; put it on the interface's parameter"
                    : null;
                return null;
            }
        }

        var attributes = calleeParameter.GetAttributes();
        if (!attributes.Any(LocalizationMethods.IsCallerArgumentExpression))
        {
            return null;
        }

        if (method.PartialDefinitionPart is not null)
        {
            // The compiler ignores the caller info attributes of the implementing part (CS8966).
            var implementation = method.DeclaringSyntaxReferences;
            attributes = attributes.Where(x => x.ApplicationSyntaxReference is not { } application
                || !implementation.Any(y => y.SyntaxTree == application.SyntaxTree && y.Span.Contains(application.Span))).ToImmutableArray();
        }

        var attribute = attributes.FirstOrDefault(LocalizationMethods.IsCallerArgumentExpression);
        if (attribute is null)
        {
            reason = "has its [CallerArgumentExpression] only on the implementing part of the partial method '" + method.Name + "', where the compiler ignores it; put it on the defining part";
            return null;
        }

        if (attributes.Any(LocalizationMethods.IsOtherCallerInfo))
        {
            reason = "also has a caller info attribute that the compiler applies instead of [CallerArgumentExpression]";
            return null;
        }

        var name = attribute.ConstructorArguments.Length == 1 ? attribute.ConstructorArguments[0].Value as string : null;
        var named = callee.Parameters.FirstOrDefault(x => x.Name == name);
        if (named is null || named.Ordinal == calleeParameter.Ordinal)
        {
            reason = "has a [CallerArgumentExpression] that names '" + name + "', which is not another parameter of '" + method.Name + "', so the compiler fills in nothing";
            return null;
        }

        return method.Parameters[named.Ordinal];
    }

    // The value under implicit and identity conversions, such as the ! of a nullable text and (string?)text; with any conversion, the value
    // under a cast of the count, such as (long)count.
    private static IOperation SkipConversions(IOperation value, bool anyConversion)
    {
        while (value is IConversionOperation conversion && (anyConversion || conversion.IsImplicit || conversion.Conversion.IsIdentity))
        {
            value = conversion.Operand;
        }

        return value;
    }

    // The role of a parameter: its name in the shorthand, and in an alias what its body passes it as.
    private static string? GetRole(IParameterSymbol parameter, AliasMethod? alias)
    {
        return alias is null ? parameter.Name : alias.GetRole(parameter.Ordinal);
    }

    // Inside an alias, its own context, text and plural text passed on as what they are to the caller: the texts are written at its calls, which
    // are checked instead. Not when another part of the call is not the caller's, or the wrapper changes the text: then the call looks up what is
    // extracted from no call.
    private static bool IsPassedOn(IInvocationOperation invocation, AliasMethod? alias, AliasMethods aliases)
    {
        foreach (var argument in invocation.Arguments)
        {
            var role = argument.Parameter is null ? null : GetRole(argument.Parameter, alias);
            if (role is not (LocalizationMethods.ContextParameter or LocalizationMethods.TextParameter or LocalizationMethods.PluralTextParameter)
                || IsNullContext(argument, role))
            {
                continue;
            }

            if (SkipConversions(argument.Value, false) is not IParameterReferenceOperation { Parameter: var parameter }
                || aliases.GetRole(parameter) != role
                || GetAssignment(invocation, parameter) is not null)
            {
                return false;
            }
        }

        return true;
    }

    // The parameters of an alias may have other types than those of the shorthand, and a context that is null is none. The default of a
    // parameter is the wrapper's own, not a text of the call.
    private static bool IsExtractableInAlias(IArgumentOperation argument, ITypeSymbol parameterType, string? role, LocalizationMethods methods)
    {
        return argument.ArgumentKind == ArgumentKind.DefaultValue
            || IsNullContext(argument, role)
            || IsExtractable(argument, parameterType, methods)
            || GetConstantText(argument) is not null;
    }

    private static bool IsNullContext(IArgumentOperation argument, string? role)
    {
        return role == LocalizationMethods.ContextParameter && SkipConversions(argument.Value, false).ConstantValue is { HasValue: true, Value: null };
    }

    private static bool IsExtractable(IArgumentOperation argument, ITypeSymbol parameterType, LocalizationMethods methods)
    {
        if (SymbolEqualityComparer.Default.Equals(parameterType, methods.LocalizableText))
        {
            return true;
        }

        var value = argument.Value;
        if (SymbolEqualityComparer.Default.Equals(parameterType, methods.LocalizeFormat))
        {
            if (value is IInterpolatedStringHandlerCreationOperation)
            {
                return true;
            }

            return value is IConversionOperation conversion && GetConstantString(conversion.Operand) is not null;
        }

        return GetConstantString(value) is not null;
    }

    private static string? GetConstantString(IOperation operation)
    {
        return operation.ConstantValue.HasValue ? operation.ConstantValue.Value as string : null;
    }

    private static string? GetConstantText(IArgumentOperation argument)
    {
        var value = argument.Value;
        return GetConstantString(value) ?? (value is IConversionOperation { IsImplicit: true } conversion ? GetConstantString(conversion.Operand) : null);
    }

    // A constant text written with an interpolated string, such as $"{nameof(x)} files" or $"a {Constant}": the compiler folds it to a
    // string, so it binds the string overload and its msgid is the value, not a text with named holes.
    private static string? GetConstantInterpolation(IArgumentOperation argument)
    {
        var constant = GetConstantText(argument);
        return constant is not null && IsInterpolated(argument.Value.Syntax) ? constant : null;
    }

    // The count rule and the named msgids: the holes are read from the IOperation tree as the texts the compiler passes to LocalizeFormat
    // (the literals, the [CallerArgumentExpression] texts, the alignments and the formats), and MsgIdShape, which the runtime uses, turns
    // them into the argument list. So whatever SGT0004 and SGT0005 accept, LocalizedPlural finds, and the names reported by SGT0008 and
    // SGT0009 are the runtime's.
    private static void AnalyzePlural(OperationAnalysisContext context, IArgumentOperation? text, IArgumentOperation pluralText, IArgumentOperation? count, string? countText, bool countTextKnown, LocalizationMethods methods, Func<bool> isFormattedOtherwise)
    {
        var pluralParts = HandlerParts.TryRead(pluralText.Value);
        var shape = pluralParts is null ? null : MsgIdShape.Create(pluralParts.Parts);
        if (pluralParts is null && GetConstantText(pluralText) is null && SymbolEqualityComparer.Default.Equals(pluralText.Parameter!.Type, methods.LocalizeFormat))
        {
            // The holes of a plural made elsewhere, such as in a variable, are not known, and the singular may use any of them.
            return;
        }

        if (pluralParts is null || shape is null || shape.ArgumentCount == 0)
        {
            // A constant plural is formatted with the count alone, as a numbered format.
            ReportCountFormat(context, text, isFormattedOtherwise);
            ReportCountFormat(context, pluralText, isFormattedOtherwise);
            return;
        }

        var singularParts = text is null ? null : HandlerParts.TryRead(text.Value);
        if (singularParts is not null)
        {
            shape = MsgIdShape.CreatePlural(pluralParts.Parts, singularParts.Parts);
            ReportSingularOnly(context, text!, shape, singularParts);
        }
        else if (text is not null && GetConstantText(text) is { } singular)
        {
            // The runtime converts a constant singular with the plural's arguments, by name or by index, and shows it as written otherwise.
            shape = MsgIdShape.CreatePlural(pluralParts.Parts, singular);
            if (NamedHoles.TryConvert(singular, shape.Names, null, shape.IsNumbered) is null)
            {
                ReportPlaceholders(
                    context,
                    text,
                    singular,
                    shape.ArgumentCount,
                    "it has malformed braces or a hole that is not one of the plural's arguments (" + string.Join(", ", shape.Names) + ")",
                    isFormattedOtherwise);
            }
        }

        if (count is not null && countTextKnown)
        {
            ReportCount(context, shape, count, countText, pluralParts, singularParts);
        }

        ReportFallbacks(context, shape, pluralParts, singularParts);
        ReportSharedNames(context, shape, pluralParts, singularParts);
    }

    private static void ReportCount(OperationAnalysisContext context, MsgIdShape shape, IArgumentOperation count, string? countText, HandlerParts pluralParts, HandlerParts? singularParts)
    {
        var countArguments = shape.FindCountArguments(countText);
        if (countArguments != 0)
        {
            ReportCountOfAnotherValue(context, shape, count, countText!, countArguments, pluralParts, singularParts);
        }
        else if (shape.HoleArguments.Any(x => shape.Expressions[x] is not null))
        {
            var later = Enumerable.Range(MsgIdShape.MaximumCountArguments, Math.Max(0, shape.ArgumentCount - MsgIdShape.MaximumCountArguments))
                .Where(x => ExpressionText.Matches(shape.Expressions[x], countText))
                .Select(x => x + 1)
                .FirstOrDefault();
            var detail = later == 0
                ? "is not written like any hole of the plural, so no translation can show the count and setting Count changes only the form; write the count exactly as in the text"
                : "is written like the plural's argument " + later.ToString(CultureInfo.InvariantCulture) + ", but only the first " + MsgIdShape.MaximumCountArguments.ToString(CultureInfo.InvariantCulture)
                    + " arguments follow Count, so setting Count changes the form but not the number shown; write the count's hole among the first " + MsgIdShape.MaximumCountArguments.ToString(CultureInfo.InvariantCulture) + " distinct values";
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.CountNotAnArgument, count.Syntax.GetLocation(), countText, detail));
        }
    }

    // The count matches a hole by its name, as at run time, but the count's text cannot tell a parameter n from the field
    // this.n. When a matched argument binds another value than the count, the form follows the count while the text shows the argument's
    // value, until setting Count replaces it. SGT0004, not SGT0009: the msgid and its names are right, it is the count that is not the value
    // of any hole. The count text is always the compiler's here (GetCountText).
    private static void ReportCountOfAnotherValue(OperationAnalysisContext context, MsgIdShape shape, IArgumentOperation count, string countText, ulong countArguments, HandlerParts pluralParts, HandlerParts? singularParts)
    {
        if (ValuePath.TryRead(count.Value) is not { } countPath)
        {
            return;
        }

        for (var argument = 0; argument < shape.ArgumentCount && argument < MsgIdShape.MaximumCountArguments; argument++)
        {
            if ((countArguments & (1UL << argument)) == 0 || GetSourcePath(shape, argument, pluralParts, singularParts) is not { } path || path.IsSameValue(countPath))
            {
                continue;
            }

            var detail = "is written like the hole " + Describe(shape, argument) + " but refers to another value (" + countPath.DescribeDifference(path)
                + "), so the form follows the count while the text shows the hole's value until Count is set; write the hole and the count with the same value";
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.CountNotAnArgument, count.Syntax.GetLocation(), countText, detail));
            return;
        }
    }

    // The runtime joins name paths by their names, as it sees only texts, so this.n and a parameter n, or base.Name and the
    // override Name, are one argument and both holes show the first hole's value. SGT0009 at each later hole whose symbols differ, once per
    // value of an argument.
    private static void ReportSharedNames(OperationAnalysisContext context, MsgIdShape shape, HandlerParts textParts, HandlerParts? singularParts)
    {
        var reported = new List<(int Argument, ValuePath Path)>();
        ReportSharedNames(context, shape, textParts, shape.HoleArguments, false, textParts, singularParts, reported);
        if (singularParts is not null)
        {
            ReportSharedNames(context, shape, singularParts, shape.SingularHoleArguments, true, textParts, singularParts, reported);
        }
    }

    private static void ReportSharedNames(OperationAnalysisContext context, MsgIdShape shape, HandlerParts parts, int[] holeArguments, bool isSingular, HandlerParts textParts, HandlerParts? singularParts, List<(int Argument, ValuePath Path)> reported)
    {
        for (var hole = 0; hole < holeArguments.Length && hole < parts.Holes.Count; hole++)
        {
            var argument = holeArguments[hole];
            var source = shape.Sources[argument];
            if ((isSingular ? source == ~hole : source == hole)
                || HoleNames.Derive(shape.Expressions[argument]) is not { } name
                || GetSourcePath(shape, argument, textParts, singularParts) is not { } first
                || ValuePath.TryRead(parts.GetValue(hole)) is not { } path
                || path.IsSameValue(first)
                || reported.Any(x => x.Argument == argument && x.Path.IsSameValue(path)))
            {
                continue;
            }

            reported.Add((argument, path));
            var written = "{" + parts.GetExpression(hole) + shape.Suffixes[argument] + "}";
            var msgId = isSingular || shape.PluralMsgId is null ? shape.MsgId : shape.PluralMsgId;
            var detail = "has the name '" + name + "' of the earlier hole " + Describe(shape, argument) + " but refers to another value (" + path.DescribeDifference(first)
                + "), so it shows the earlier hole's value as the one argument {" + shape.Names[argument] + "}";
            context.ReportDiagnostic(Diagnostic.Create(
                Diagnostics.HoleNameTaken,
                parts.Holes[hole].Syntax.GetLocation(),
                written,
                detail,
                msgId,
                "assign one of the values to a local variable with a name of its own and write that in the text"));
        }
    }

    // The symbols of the hole an argument's value comes from: its first hole.
    private static ValuePath? GetSourcePath(MsgIdShape shape, int argument, HandlerParts textParts, HandlerParts? singularParts)
    {
        var source = shape.Sources[argument];
        var parts = source >= 0 ? textParts : singularParts;
        var hole = source >= 0 ? source : ~source;
        return parts is null || hole >= parts.Holes.Count ? null : ValuePath.TryRead(parts.GetValue(hole));
    }

    private static void ReportCountFormat(OperationAnalysisContext context, IArgumentOperation? argument, Func<bool> isFormattedOtherwise)
    {
        var constant = argument is null ? null : GetConstantText(argument);
        if (constant is null)
        {
            return;
        }

        string? detail = null;
        if (!FormatPlaceholders.TryGetHighestIndex(constant, out var highestIndex))
        {
            detail = InvalidFormat;
        }
        else if (highestIndex >= 1)
        {
            detail = "placeholder {" + highestIndex.ToString(CultureInfo.InvariantCulture) + "} has no argument";
        }

        if (detail is not null)
        {
            ReportPlaceholders(context, argument!, constant, 1, detail, isFormattedOtherwise);
        }
    }

    private static void ReportPlaceholders(OperationAnalysisContext context, IArgumentOperation argument, string constant, int argumentCount, string detail, Func<bool> isFormattedOtherwise)
    {
        // Braces that an interpolated string escapes, as in $"{{x}} files", are meant to be shown, and so they are: SGT0010 tells about the text.
        if (HasInterpolation(argument.Value) || isFormattedOtherwise())
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            Diagnostics.PluralPlaceholders,
            argument.Syntax.GetLocation(),
            argument.Parameter!.Name,
            constant,
            argumentCount.ToString(CultureInfo.InvariantCulture),
            detail));
    }

    // Whether a constant text is written with an interpolated string, in the call or where the constant it names is declared.
    private static bool HasInterpolation(IOperation value)
    {
        return IsInterpolated(value.Syntax)
            || value.DescendantsAndSelf()
                .Select(x => x is IFieldReferenceOperation field ? field.Field : x is ILocalReferenceOperation local ? local.Local : (ISymbol?)null)
                .Any(x => x is not null && x.DeclaringSyntaxReferences.Any(y => IsInterpolated(y.GetSyntax())));
    }

    private static bool IsInterpolated(SyntaxNode syntax)
    {
        return syntax.DescendantNodesAndSelf().OfType<InterpolatedStringExpressionSyntax>().Any();
    }

    // SGT0005: the singular may use the plural's arguments in any order, but an argument that only the singular has is missing from the
    // plural forms.
    private static void ReportSingularOnly(OperationAnalysisContext context, IArgumentOperation text, MsgIdShape shape, HandlerParts singularParts)
    {
        var singularOnly = new List<string>();
        var holeArguments = shape.SingularHoleArguments;
        for (var hole = 0; hole < holeArguments.Length && hole < singularParts.Holes.Count; hole++)
        {
            if (shape.Sources[holeArguments[hole]] < 0)
            {
                var written = singularParts.Holes[hole].Syntax.ToString();
                if (!singularOnly.Contains(written))
                {
                    singularOnly.Add(written);
                }
            }
        }

        if (singularOnly.Count == 0)
        {
            return;
        }

        var pluralArguments = Enumerable.Range(0, shape.ArgumentCount).Where(x => shape.Sources[x] >= 0).Select(x => Describe(shape, x));
        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.SingularArguments, text.Syntax.GetLocation(), string.Join(", ", singularOnly), string.Join(", ", pluralArguments)));
    }

    // SGT0008 and SGT0009: the holes the shape names by their argument index (no name path; a name an earlier argument has with another
    // cast, or with another alignment or format), each reported once, at its first hole.
    private static void ReportFallbacks(OperationAnalysisContext context, MsgIdShape shape, HandlerParts? textParts, HandlerParts? singularParts)
    {
        foreach (var fallback in shape.Fallbacks)
        {
            var parts = fallback.IsInSingular ? singularParts : textParts;
            if (parts is null || fallback.Hole >= parts.Holes.Count || fallback.Expression is null)
            {
                // Without [CallerArgumentExpression] the compiler passes no texts, so every hole is numbered and nothing can be named.
                continue;
            }

            var hole = parts.Holes[fallback.Hole].Syntax;
            var written = "{" + fallback.Expression + shape.Suffixes[fallback.Argument] + "}";
            var index = fallback.Argument.ToString(CultureInfo.InvariantCulture);
            var msgId = fallback.IsInSingular || shape.PluralMsgId is null ? shape.MsgId : shape.PluralMsgId;
            if (fallback.Reason == MsgIdFallbackReason.NotANamePath)
            {
                var advice = parts.IsConstant(fallback.Hole)
                    ? "it is a constant: write its text in the string, or assign it to a local variable with a meaningful name and write that in the text"
                    : "assign the value to a local variable with a meaningful name and write that in the text";
                context.ReportDiagnostic(Diagnostic.Create(Diagnostics.UnnamedHole, hole.GetLocation(), written, index, msgId, advice));
                continue;
            }

            var name = HoleNames.Derive(fallback.Expression);
            var earlier = name is null ? -1 : Array.IndexOf(shape.Names, name);
            if (earlier < 0)
            {
                continue;
            }

            var isOtherCast = fallback.Reason == MsgIdFallbackReason.NameWithAnotherCast;
            var detail = isOtherCast ? DescribeCasts(name!, shape.Expressions[earlier], fallback.Expression) : "with another alignment or format";
            var remedy = isOtherCast
                ? "assign the cast value to a local variable with a meaningful name and write that in the text"
                : "write the same alignment and format in every hole of the value, or give it a local variable with another name";
            var taken = "would be named '" + name + "', but the earlier hole " + Describe(shape, earlier) + " has that name " + detail + ", so translators see it as {" + index + "}";
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.HoleNameTaken, hole.GetLocation(), written, taken, msgId, remedy));
        }
    }

    // How the casts of two holes with the same name differ, such as "without the cast (int), which can give another value than 'ratio'".
    private static string DescribeCasts(string name, string? earlierExpression, string? expression)
    {
        HoleNames.Derive(earlierExpression, out var earlierCast);
        HoleNames.Derive(expression, out var cast);
        var another = "another value than '" + name + "'";
        if (earlierCast is null)
        {
            return "without the cast " + cast + ", which can give " + another;
        }

        return cast is null
            ? "with the cast " + earlierCast + ", which can give " + another
            : "with the cast " + earlierCast + " instead of " + cast + ", and a cast can give " + another;
    }

    // The count's text: the constant the compiler filled in. Unknown when the method has no such parameter, and when the call passes one:
    // a text written in the call is SGT0011, and one passed on from a [CallerArgumentExpression] parameter is known only at run time. An alias
    // without such a parameter is checked with what the compiler would pass: the source text of the count.
    private static string? GetCountText(IArgumentOperation? count, IArgumentOperation? countExpression, AliasMethod? alias, out bool known)
    {
        if (alias is not null && countExpression is null)
        {
            var expression = count is { ArgumentKind: ArgumentKind.Explicit } ? (count.Syntax as ArgumentSyntax)?.Expression ?? count.Syntax as ExpressionSyntax : null;
            known = expression is not null;
            return expression?.ToString();
        }

        var value = countExpression is { ArgumentKind: ArgumentKind.DefaultValue } ? countExpression.Value.ConstantValue : default;
        known = value.HasValue && value.Value is string;
        return known ? (string)value.Value! : null;
    }

    private static string Describe(MsgIdShape shape, int argument)
    {
        return "{" + (shape.Expressions[argument] ?? shape.Names[argument]) + shape.Suffixes[argument] + "}";
    }

    private static void AnalyzeMethodReference(OperationAnalysisContext context, LocalizationMethods methods, AliasMethods? aliases)
    {
        var reference = (IMethodReferenceOperation)context.Operation;
        var method = reference.Method;
        var alias = aliases?.Find(method);
        if (alias is not null || methods.IsLocalizationMethod(method))
        {
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.MethodGroup, reference.Syntax.GetLocation(), method.Name));
        }

        // A delegate has no [CallerArgumentExpression], so every call through one made from a plural writes the count text, or null.
        var countText = alias is not null
            ? method.Parameters.FirstOrDefault(x => alias.GetRole(x.Ordinal) == LocalizationMethods.CountExpressionParameter)
            : methods.MayTakeCountText(method) ? method.Parameters.FirstOrDefault(LocalizationMethods.IsCallerArgumentExpression) : null;
        if (countText is not null)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Diagnostics.WrittenCountText,
                reference.Syntax.GetLocation(),
                countText.Name,
                method.Name,
                "call '" + method.Name + "' directly instead of making a delegate of it: a delegate passes no count text, so every call through it writes one"));
        }
    }

    private static void AnalyzeStatic(SymbolAnalysisContext context, LocalizationMethods methods)
    {
        ITypeSymbol type;
        switch (context.Symbol)
        {
            case IFieldSymbol { IsStatic: true, IsConst: false, IsImplicitlyDeclared: false } field:
                type = field.Type;
                break;
            case IPropertySymbol { IsStatic: true } property when IsAutoProperty(property):
                type = property.Type;
                break;
            default:
                return;
        }

        if (methods.IsLiveTranslation(type))
        {
            var symbol = context.Symbol;
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.StaticLiveTranslation, symbol.Locations.FirstOrDefault(), symbol.Name, symbol.ContainingType.Name));
        }
    }

    private static bool IsAutoProperty(IPropertySymbol property)
    {
        return property.ContainingType.GetMembers().OfType<IFieldSymbol>().Any(x => SymbolEqualityComparer.Default.Equals(x.AssociatedSymbol, property));
    }

    private static void AnalyzeUsing(SyntaxNodeAnalysisContext context, LocalizationMethods methods)
    {
        var directive = (UsingDirectiveSyntax)context.Node;
        if (directive.StaticKeyword.IsKind(SyntaxKind.None) || directive.NamespaceOrType is null)
        {
            return;
        }

        if (context.SemanticModel.GetSymbolInfo(directive.NamespaceOrType, context.CancellationToken).Symbol is not INamedTypeSymbol type
            || SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, context.Compilation.Assembly)
            || !methods.IsGeneratedTexts(type))
        {
            return;
        }

        var domain = type.GetMembers("Domain").OfType<IFieldSymbol>().FirstOrDefault()?.ConstantValue as string ?? type.ContainingAssembly.Name;
        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.ForeignTexts, directive.GetLocation(), type.ToDisplayString(), domain));
    }
}
