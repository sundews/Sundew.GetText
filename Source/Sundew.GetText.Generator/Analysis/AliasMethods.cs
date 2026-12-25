// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AliasMethods.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Analysis;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// The user's own wrapper methods of one compilation that are declared with <c>&lt;SundewGetTextAlias Include="Tr" As="L" /&gt;</c>. How their
/// parameters reach the shorthand is read from their bodies as sgx reads it (<see cref="AliasReader"/>), but which method a call binds is the
/// compiler's answer, not its name alone.
/// </summary>
internal sealed class AliasMethods : IAliasProject
{
    /// <summary>The option with the project's aliases, which build/Sundew.GetText.targets joins from its SundewGetTextAlias items.</summary>
    public const string OptionName = "build_property.SundewGetTextAliases";

    private const string Separator = "||";

    private readonly Compilation compilation;
    private readonly LocalizationMethods methods;
    private readonly IReadOnlyDictionary<string, AliasKind> aliases;
    private readonly AliasReader reader;
    private readonly ConcurrentDictionary<IAssemblySymbol, bool> wrappingAssemblies = new ConcurrentDictionary<IAssemblySymbol, bool>(SymbolEqualityComparer.Default);
    private readonly ConcurrentDictionary<IMethodSymbol, AliasMethod?> found = new ConcurrentDictionary<IMethodSymbol, AliasMethod?>(SymbolEqualityComparer.Default);
    private readonly ConcurrentDictionary<IMethodSymbol, OtherProjectWrapper?> others = new ConcurrentDictionary<IMethodSymbol, OtherProjectWrapper?>(SymbolEqualityComparer.Default);
    private readonly LocalizationDomains domains;

    private SemanticModel? semanticModel;

    private AliasMethods(LocalizationMethods methods, IReadOnlyDictionary<string, AliasKind> aliases)
    {
        this.compilation = methods.Compilation;
        this.methods = methods;
        this.aliases = aliases;
        this.reader = new AliasReader(aliases, this);
        this.domains = new LocalizationDomains(methods.Compilation);
    }

    /// <summary>
    /// Reads the aliases of a project.
    /// </summary>
    /// <param name="methods">The symbols of the compilation.</param>
    /// <param name="options">The global analyzer config options.</param>
    /// <returns>The aliases, or <see langword="null"/> when the project declares none that can be used; sgx reports the others (SGX0021).</returns>
    public static AliasMethods? TryCreate(LocalizationMethods methods, AnalyzerConfigOptions options)
    {
        if (!options.TryGetValue(OptionName, out var value) || string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var aliases = new List<KeyValuePair<string, AliasKind>>();
        foreach (var item in value.Split(new[] { Separator }, StringSplitOptions.RemoveEmptyEntries))
        {
            var index = item.LastIndexOf('=');
            if (index > 0 && Aliases.TryParse(item.Substring(0, index).Trim(), item.Substring(index + 1).Trim(), true, out var name, out var kind, out _))
            {
                aliases.Add(new KeyValuePair<string, AliasKind>(name, kind));
            }
        }

        return aliases.Count == 0 ? null : new AliasMethods(methods, Aliases.Merge(aliases, Array.Empty<KeyValuePair<string, AliasKind>>()));
    }

    /// <summary>
    /// Finds the alias of a method.
    /// </summary>
    /// <param name="method">The method, as a call binds it.</param>
    /// <returns>
    /// The alias, or <see langword="null"/> when the method has no alias's name, wraps nothing, or cannot say what its calls look up: it fixes a
    /// part or has another shape than it is declared as, which sgx reports at its calls (SGX0008).
    /// </returns>
    public AliasMethod? Find(IMethodSymbol method)
    {
        if (!this.aliases.TryGetValue(GetName(method), out var kind))
        {
            return null;
        }

        method = (method.ReducedFrom ?? method).OriginalDefinition;
        return this.found.GetOrAdd(method.PartialDefinitionPart ?? method, x => this.Read(x, kind));
    }

    /// <summary>
    /// Determines whether a method of this project has the name of an alias.
    /// </summary>
    /// <param name="symbol">The symbol, such as the one that contains a call.</param>
    /// <returns><see langword="true"/> if it has.</returns>
    public bool IsOwnAlias(ISymbol symbol)
    {
        return symbol is IMethodSymbol method && this.IsOfProject(method) && this.aliases.ContainsKey(GetName(method));
    }

    /// <summary>
    /// Finds the wrapper of another project that a call of an alias binds to, when its texts are certainly looked up in the other project's domain.
    /// </summary>
    /// <param name="method">The method, as a call binds it.</param>
    /// <returns>The wrapper, or <see langword="null"/> when the method is of this project, has no alias's name, or may be something else.</returns>
    public OtherProjectWrapper? FindOfOtherProject(IMethodSymbol method)
    {
        if (this.IsOfProject(method) || !this.aliases.TryGetValue(method.Name, out var kind))
        {
            return null;
        }

        return this.others.GetOrAdd((method.ReducedFrom ?? method).OriginalDefinition, x => this.ReadOfOtherProject(x, kind));
    }

    /// <summary>
    /// Gets the role that a parameter has in the alias that declares it, or that declares the local function or lambda it belongs to, whose
    /// parameters are told by their names, as sgx reads them.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns>The role, or <see langword="null"/>.</returns>
    public string? GetRole(IParameterSymbol parameter)
    {
        for (var symbol = parameter.ContainingSymbol; symbol is IMethodSymbol method; symbol = symbol.ContainingSymbol)
        {
            if (this.Find(method) is { } alias)
            {
                var named = method.Parameters.FirstOrDefault(x => x.Name == parameter.Name);
                return named is null ? null : alias.GetRole(named.Ordinal);
            }
        }

        return null;
    }

    /// <summary>
    /// Determines whether an alias for plurals may show its texts otherwise than the shorthand formats them, so that a placeholder the
    /// shorthand has no value for can be right: its body gives a text to another method too, such as <c>string.Format</c>, or formats the
    /// translation again.
    /// </summary>
    /// <param name="method">The method, as a call binds it.</param>
    /// <returns><see langword="true"/> if it may.</returns>
    public bool MayFormatItself(IMethodSymbol method)
    {
        // The semantic model and the reader are not thread safe.
        lock (this.reader)
        {
            return this.MayFormatItself((method.ReducedFrom ?? method).OriginalDefinition, new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default));
        }
    }

    /// <inheritdoc/>
    IEnumerable<SyntaxNode> IAliasProject.GetFunctions(string name)
    {
        return this.GetMethods(name).SelectMany(GetNodes);
    }

    /// <inheritdoc/>
    bool IAliasProject.IsLocalizationCall(InvocationExpressionSyntax invocation, string name)
    {
        // A call that does not compile yet binds nothing: it is read by its name, as sgx does.
        return this.GetCalledMethod(invocation) is not { } method
            || (this.aliases.ContainsKey(name) ? this.MayWrap(method) : this.methods.IsLocalizationMethod(method) || this.methods.IsManagerOrCatalogMethod(method));
    }

    /// <inheritdoc/>
    IEnumerable<SyntaxNode> IAliasProject.GetTargets(InvocationExpressionSyntax invocation, string name, SyntaxNode wrapper)
    {
        if (this.GetCalledMethod(invocation) is not { } method)
        {
            return Array.Empty<SyntaxNode>();
        }

        return method.IsAbstract ? this.GetImplementations(method, name).SelectMany(GetNodes) : GetNodes(method);
    }

    /// <inheritdoc/>
    Dictionary<string, ExpressionSyntax>? IAliasProject.BindReferenced(InvocationExpressionSyntax invocation, string name)
    {
        if (this.GetCalledMethod(invocation) is not { } method || this.IsOfProject(method) || !this.MayWrap(method) || this.ReadShape(method, this.aliases[name]) is not { } alias)
        {
            return null;
        }

        var bound = new Dictionary<string, ExpressionSyntax>(StringComparer.Ordinal);
        var arguments = CallSyntax.GetArguments(invocation.ArgumentList.Arguments);
        CallSyntax.GetMethodName(invocation.Expression, out var receiver);
        if (method.IsExtensionMethod && receiver != null && this.GetSymbol(receiver) is not ITypeSymbol)
        {
            arguments.Insert(0, (null, receiver));
        }

        for (var position = 0; position < arguments.Count; position++)
        {
            var (argumentName, expression) = arguments[position];
            var ordinal = argumentName is null ? position : method.Parameters.FirstOrDefault(x => x.Name == argumentName)?.Ordinal ?? -1;
            if (ordinal >= 0 && alias.GetRole(ordinal) is { } role)
            {
                bound[role] = expression;
            }
        }

        return bound;
    }

    private static string GetName(IMethodSymbol method)
    {
        return method.ExplicitInterfaceImplementations.IsEmpty ? method.Name : method.ExplicitInterfaceImplementations[0].Name;
    }

    private static IEnumerable<SyntaxNode> GetNodes(IMethodSymbol method)
    {
        return (method.PartialImplementationPart ?? method).DeclaringSyntaxReferences.Select(x => x.GetSyntax()).Where(x => CallSyntax.GetFunctionName(x) != null);
    }

    private static bool IsInGenericType(IMethodSymbol method)
    {
        for (var type = method.ContainingType; type != null; type = type.ContainingType)
        {
            if (type.IsGenericType)
            {
                return true;
            }
        }

        return false;
    }

    private static bool Implements(IMethodSymbol candidate, IMethodSymbol method)
    {
        if (method.ContainingType.TypeKind == TypeKind.Interface)
        {
            return candidate.ContainingType.AllInterfaces.Where(x => SymbolEqualityComparer.Default.Equals(x.OriginalDefinition, method.ContainingType))
                .SelectMany(x => x.GetMembers(method.Name))
                .Any(x => SymbolEqualityComparer.Default.Equals(x.OriginalDefinition, method) && SymbolEqualityComparer.Default.Equals(candidate.ContainingType.FindImplementationForInterfaceMember(x), candidate));
        }

        for (var overridden = candidate.OverriddenMethod; overridden != null; overridden = overridden.OverriddenMethod)
        {
            if (SymbolEqualityComparer.Default.Equals(overridden.OriginalDefinition, method))
            {
                return true;
            }
        }

        return false;
    }

    // The body is not seen, so everything the method shows must fit: an object or a type argument may know a domain, and so may a parameter.
    private OtherProjectWrapper? ReadOfOtherProject(IMethodSymbol method, AliasKind kind)
    {
        if (!method.IsStatic || method.IsGenericMethod || IsInGenericType(method) || !this.MayWrap(method) || this.methods.IsGeneratedTexts(method.ContainingType)
            || this.ReadShape(method, kind) is not { } alias)
        {
            return null;
        }

        var takesNamedHoles = false;
        foreach (var parameter in method.Parameters)
        {
            if (alias.GetRole(parameter.Ordinal) is null or LocalizationMethods.CountParameter && !this.IsWithoutADomain(parameter))
            {
                return null;
            }

            takesNamedHoles |= SymbolEqualityComparer.Default.Equals(parameter.Type, this.methods.LocalizeFormat);
        }

        // Without a wrapper of its own, the project can mean only this method with the alias, and with one in Texts, which is generated for the
        // item, the name means a translation. With one it writes elsewhere, the method may just have its name, unless its types say that it translates.
        var own = this.GetDeclarations(method.Name).Where(x => !x.IsReferenced).ToList();
        var ownTypes = this.GetMethods(method.Name).Select(x => x.ContainingType).Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default)
            .Where(x => own.Any(y => y.ContainingType == x.Name))
            .OrderBy(x => this.methods.IsGeneratedTexts(x) ? 0 : 1)
            .ToImmutableArray();
        var mayBeUnrelated = own.Count != 0 && !ownTypes.Any(this.methods.IsGeneratedTexts);
        if (!takesNamedHoles && !this.methods.IsLiveTranslation(method.ReturnType) && (mayBeUnrelated || method.ReturnType.SpecialType != SpecialType.System_String))
        {
            return null;
        }

        if (LocalizationDomains.MayBeGivenADomain(method.ContainingType) || this.domains.GetOtherDomain(method.ContainingAssembly) is not { } domain)
        {
            return null;
        }

        return new OtherProjectWrapper(alias, kind, domain, own.Count != 0, ownTypes);
    }

    private bool IsWithoutADomain(IParameterSymbol parameter)
    {
        var type = parameter.Type;
        return type.SpecialType is >= SpecialType.System_Boolean and <= SpecialType.System_Double
            || LocalizationMethods.IsCallerArgumentExpression(parameter)
            || (type.SpecialType == SpecialType.System_String && parameter.Name == LocalizationMethods.ContextParameter)
            || (parameter.IsParams && type is IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_Object })
            || this.methods.IsManager(type)
            || type.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString() is "System.Globalization.CultureInfo" or "System.IFormatProvider";
    }

    private AliasMethod? Read(IMethodSymbol method, AliasKind kind)
    {
        var name = GetName(method);
        if (!this.IsOfProject(method))
        {
            // A wrapper of a referenced assembly has no body to read, so its calls are read by the shape it is declared as, as sgx does. Not when
            // the project declares the wrapper itself: then this is another method that only has its name.
            return this.MayWrap(method) && this.GetDeclarations(name).All(x => x.IsReferenced) ? this.ReadShape(method, kind) : null;
        }

        var alias = this.ReadBody(method, name, kind, out _);
        if (alias != null || !method.IsAbstract)
        {
            return alias;
        }

        // An abstract or interface method is the wrapper its implementations are, when they all use its parameters alike. One that wraps
        // nothing, such as a fake for tests, looks up nothing, so it does not matter.
        AliasMethod? common = null;
        foreach (var candidate in this.GetImplementations(method, name))
        {
            var implementation = this.ReadBody(candidate, name, kind, out var isWrapper);
            if (!isWrapper)
            {
                continue;
            }

            if (implementation is null || (common != null && Enumerable.Range(0, method.Parameters.Length).Any(x => common.GetRole(x) != implementation.GetRole(x))))
            {
                return null;
            }

            common ??= implementation;
        }

        return common;
    }

    private AliasMethod? ReadBody(IMethodSymbol method, string name, AliasKind kind, out bool isWrapper)
    {
        AliasDeclaration? declaration = null;
        lock (this.reader)
        {
            foreach (var node in GetNodes(method))
            {
                declaration ??= this.reader.Read(name, node);
            }
        }

        isWrapper = declaration != null;
        if (declaration is null || !declaration.CanBeRead(kind))
        {
            return null;
        }

        var roles = declaration.GetRoles(kind);
        if (declaration.BodyKind is null && !this.TakesTexts(method, roles))
        {
            return null;
        }

        var count = Array.IndexOf(roles, LocalizationMethods.CountParameter);
        for (var index = 0; index < method.Parameters.Length && index < roles.Length && count >= 0; index++)
        {
            // The parameter the compiler fills in with the text of the count, when the wrapper passes it on.
            var parameter = method.Parameters[index];
            if (roles[index] is null
                && LocalizationMethods.GetCallerArgumentExpressionName(parameter) == method.Parameters[count].Name
                && declaration.PassesOn(declaration.Parameters[index].Identifier.ValueText))
            {
                roles[index] = LocalizationMethods.CountExpressionParameter;
            }
        }

        return new AliasMethod(roles.ToImmutableArray(), !declaration.CallsCatalog);
    }

    private bool MayFormatItself(IMethodSymbol method, HashSet<IMethodSymbol> visited)
    {
        if (!visited.Add(method))
        {
            return false;
        }

        if (method.IsAbstract)
        {
            // An implementation that wraps nothing is no alias.
            return this.GetImplementations(method, GetName(method)).Where(x => this.Find(x) != null).Any(x => this.MayFormatItself(x, visited));
        }

        if (this.Find(method) is not { } alias || !this.IsOfProject(method))
        {
            return true;
        }

        var texts = new HashSet<string>(
            method.Parameters.Where(x => alias.GetRole(x.Ordinal) is LocalizationMethods.TextParameter or LocalizationMethods.PluralTextParameter).Select(x => x.Name),
            StringComparer.Ordinal);
        return GetNodes(method).SelectMany(x => x.DescendantNodes().OfType<IdentifierNameSyntax>())
            .Any(x => texts.Contains(x.Identifier.ValueText) && this.IsUsedOtherwise(x, visited));
    }

    // Whether a text is used for anything but a plural of the shorthand, the manager or another alias. Checks of the text do not matter.
    private bool IsUsedOtherwise(IdentifierNameSyntax text, HashSet<IMethodSymbol> visited)
    {
        ExpressionSyntax expression = text;
        while (expression.Parent is ParenthesizedExpressionSyntax or CastExpressionSyntax || expression.Parent.IsKind(SyntaxKind.SuppressNullableWarningExpression))
        {
            expression = (ExpressionSyntax)expression.Parent!;
        }

        switch (expression.Parent)
        {
            case NameColonSyntax or IsPatternExpressionSyntax or MemberAccessExpressionSyntax { Name.Identifier.ValueText: nameof(string.Length) }:
                return false;
            case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.EqualsExpression) || binary.IsKind(SyntaxKind.NotEqualsExpression):
                return false;
            case ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax invocation }:
                return this.FormatsOtherwise(invocation, text.Identifier.ValueText, visited);
            default:
                return !text.Ancestors().Any(x => x is ThrowStatementSyntax or ThrowExpressionSyntax);
        }
    }

    private bool FormatsOtherwise(InvocationExpressionSyntax invocation, string text, HashSet<IMethodSymbol> visited)
    {
        if (this.GetCalledMethod(invocation) is not { } called)
        {
            return CallSyntax.GetMethodName(invocation.Expression, out _) != "nameof";
        }

        var isPlural = this.methods.IsPluralMethod(called)
            || (called.MethodKind == MethodKind.LocalFunction ? called.Parameters.Any(x => x.Name == text) : this.aliases.ContainsKey(GetName(called)) && !this.MayFormatItself(called, visited));
        if (isPlural)
        {
            return this.GetSemanticModel(invocation).GetOperation(invocation) is not { } operation || FormattedAgain.IsFormattedAgain(operation);
        }

        // A check or a log entry, such as ArgumentException.ThrowIfNullOrEmpty(text), returns no text to show.
        return called.ReturnType.SpecialType is not (SpecialType.System_Void or SpecialType.System_Boolean) || called.Parameters.Any(x => x.Name == FormattedAgain.FormatParameter);
    }

    private AliasMethod? ReadShape(IMethodSymbol method, AliasKind kind)
    {
        var shape = Aliases.GetParameters(kind);
        var names = method.Parameters.Select(x => x.Name).ToList();
        var isNamed = shape.All(x => x == LocalizationMethods.CountParameter || names.Contains(x));
        var roles = names.Select((x, i) => isNamed ? (shape.Contains(x) ? x : null) : i < shape.Length ? shape[i] : null).ToArray();
        return this.TakesTexts(method, roles) ? new AliasMethod(roles.ToImmutableArray(), false) : null;
    }

    // Whether the method has parameters for its texts, of a type that texts have.
    private bool TakesTexts(IMethodSymbol method, string?[] roles)
    {
        var hasText = false;
        for (var index = 0; index < roles.Length && index < method.Parameters.Length; index++)
        {
            if (roles[index] is LocalizationMethods.ContextParameter or LocalizationMethods.TextParameter or LocalizationMethods.PluralTextParameter)
            {
                var type = method.Parameters[index].Type;
                if (type.SpecialType != SpecialType.System_String
                    && !SymbolEqualityComparer.Default.Equals(type, this.methods.LocalizeFormat)
                    && !SymbolEqualityComparer.Default.Equals(type, this.methods.LocalizableText))
                {
                    return false;
                }

                hasText |= roles[index] == LocalizationMethods.TextParameter;
            }
        }

        return hasText;
    }

    private IReadOnlyList<AliasDeclaration> GetDeclarations(string name)
    {
        lock (this.reader)
        {
            return this.reader.GetDeclarations(name);
        }
    }

    private IEnumerable<IMethodSymbol> GetImplementations(IMethodSymbol method, string name)
    {
        return this.GetMethods(name).Where(x => !x.IsAbstract && Implements(x, method));
    }

    private bool IsOfProject(IMethodSymbol method)
    {
        return SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, this.compilation.Assembly);
    }

    // Whether a method can be a wrapper at all: an assembly that does not reference Sundew.GetText has none, such as Console.Write.
    private bool MayWrap(IMethodSymbol method)
    {
        return this.IsOfProject(method)
            || (method.ContainingAssembly is { } assembly && this.wrappingAssemblies.GetOrAdd(assembly, x => x.Modules.Any(module => module.ReferencedAssemblies.Any(y => y.Name == this.methods.LocalizeFormat.ContainingAssembly.Name))));
    }

    private IMethodSymbol? GetCalledMethod(InvocationExpressionSyntax invocation)
    {
        return this.GetSymbol(invocation) is IMethodSymbol method ? (method.ReducedFrom ?? method).OriginalDefinition : null;
    }

    private ISymbol? GetSymbol(ExpressionSyntax expression)
    {
        return this.GetSemanticModel(expression).GetSymbolInfo(expression).Symbol;
    }

    private SemanticModel GetSemanticModel(SyntaxNode node)
    {
        // The body of a wrapper may be in another file than the call that is checked, or than the wrapper it calls. The model is kept because the
        // calls of a body are asked for one after the other, always under the lock of the reader.
        if (this.semanticModel?.SyntaxTree != node.SyntaxTree)
        {
            this.semanticModel = this.compilation.GetSemanticModel(node.SyntaxTree);
        }

        return this.semanticModel;
    }

    private IEnumerable<IMethodSymbol> GetMethods(string name)
    {
        // An explicit interface implementation is named by its interface too: Company.IStrings.Tr.
        var explicitName = "." + name;
        return this.compilation.GetSymbolsWithName(x => x == name || x.EndsWith(explicitName, StringComparison.Ordinal), SymbolFilter.Member).OfType<IMethodSymbol>();
    }
}
