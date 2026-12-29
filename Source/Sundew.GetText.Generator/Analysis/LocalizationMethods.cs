// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationMethods.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Analysis;

using System.Collections.Concurrent;
using System.Linq;
using Microsoft.CodeAnalysis;
using Sundew.GetText.Generator.Emit;

/// <summary>
/// The symbols of one compilation that the analyzer checks: the generated Texts (L, LC, LN, LNC, Localizable) and <c>Sundew.GetText.DomainTexts</c> (L, LC, LN, LNC).
/// The localization manager, Catalog and ICatalog are the dynamic API and are not analyzed, except that SGT0011 checks the count text of the manager's plurals
/// and SGT0013 finds the strings of its GetString methods that a value converter returns.
/// </summary>
internal sealed class LocalizationMethods
{
    /// <summary>The parameter name of a context.</summary>
    public const string ContextParameter = "context";

    /// <summary>The parameter name of a singular text.</summary>
    public const string TextParameter = "text";

    /// <summary>The parameter name of a plural text.</summary>
    public const string PluralTextParameter = "pluralText";

    /// <summary>The parameter name of a count.</summary>
    public const string CountParameter = "count";

    /// <summary>The parameter name of the count's source text, which the compiler fills in through [CallerArgumentExpression].</summary>
    public const string CountExpressionParameter = "countExpression";

    /// <summary>The parameter name of a hole's source text in the AppendFormatted methods of LocalizeFormat.</summary>
    public const string HoleExpressionParameter = "expression";

    private const string GeneratedCodeAttributeName = "System.CodeDom.Compiler.GeneratedCodeAttribute";
    private const string CallerArgumentExpressionAttributeName = "CallerArgumentExpressionAttribute";
    private const string CompilerServicesNamespace = "System.Runtime.CompilerServices";
    private readonly ConcurrentDictionary<INamedTypeSymbol, bool> generatedTexts = new ConcurrentDictionary<INamedTypeSymbol, bool>(SymbolEqualityComparer.Default);
    private readonly INamedTypeSymbol? domainTexts;
    private readonly INamedTypeSymbol? localizationManager;
    private readonly INamedTypeSymbol? generatedCodeAttribute;
    private readonly INamedTypeSymbol? catalog;

    private LocalizationMethods(Compilation compilation, INamedTypeSymbol localizeFormat, INamedTypeSymbol localizableText, INamedTypeSymbol? localized)
    {
        this.Compilation = compilation;
        this.LocalizeFormat = localizeFormat;
        this.LocalizableText = localizableText;
        this.Localized = localized;
        this.domainTexts = compilation.GetTypeByMetadataName("Sundew.GetText.DomainTexts");
        this.localizationManager = compilation.GetTypeByMetadataName("Sundew.GetText.LocalizationManager");
        this.catalog = compilation.GetTypeByMetadataName("Sundew.GetText.ICatalog");
        this.generatedCodeAttribute = compilation.GetTypeByMetadataName(GeneratedCodeAttributeName);
    }

    /// <summary>
    /// Gets the compilation.
    /// </summary>
    public Compilation Compilation { get; }

    /// <summary>
    /// Gets the interpolated string handler type.
    /// </summary>
    public INamedTypeSymbol LocalizeFormat { get; }

    /// <summary>
    /// Gets the mark-only key type.
    /// </summary>
    public INamedTypeSymbol LocalizableText { get; }

    /// <summary>
    /// Gets the interface of the live translations, if the core has it.
    /// </summary>
    public INamedTypeSymbol? Localized { get; }

    /// <summary>
    /// Resolves the symbols of a compilation.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <returns>The methods, or <see langword="null"/> when the compilation does not reference Sundew.GetText.</returns>
    public static LocalizationMethods? TryCreate(Compilation compilation)
    {
        var localizeFormat = compilation.GetTypeByMetadataName("Sundew.GetText.LocalizeFormat");
        var localizableText = compilation.GetTypeByMetadataName("Sundew.GetText.LocalizableText");
        if (localizeFormat is null || localizableText is null)
        {
            return null;
        }

        return new LocalizationMethods(compilation, localizeFormat, localizableText, compilation.GetTypeByMetadataName("Sundew.GetText.ILocalized"));
    }

    /// <summary>
    /// Determines whether a method is a localization method.
    /// </summary>
    /// <param name="method">The method.</param>
    /// <returns><see langword="true"/> for L, LC, LN, LNC and Localizable of a generated Texts, and L, LC, LN, LNC of DomainTexts.</returns>
    public bool IsLocalizationMethod(IMethodSymbol method)
    {
        var name = method.Name;
        var isShorthand = name == "L" || name == "LC" || name == "LN" || name == "LNC";
        if (!isShorthand && name != "Localizable")
        {
            return false;
        }

        var type = method.ContainingType;
        if (type is null)
        {
            return false;
        }

        if (isShorthand && SymbolEqualityComparer.Default.Equals(type, this.domainTexts))
        {
            return true;
        }

        return this.IsGeneratedTexts(type);
    }

    /// <summary>
    /// Determines whether a method belongs to the dynamic API: the localization manager, or a catalog, also one of another assembly.
    /// </summary>
    /// <param name="method">The method.</param>
    /// <returns><see langword="true"/> if it does.</returns>
    public bool IsManagerOrCatalogMethod(IMethodSymbol method)
    {
        return SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, this.LocalizeFormat.ContainingAssembly)
            || (this.catalog is not null && method.ContainingType is { } type && type.AllInterfaces.Contains(this.catalog, SymbolEqualityComparer.Default));
    }

    /// <summary>
    /// Determines whether a method formats a plural with the holes of its texts or the count, and nothing else: LN and LNC, and the plurals of
    /// the localization manager that take no arguments of their own.
    /// </summary>
    /// <param name="method">The method.</param>
    /// <returns><see langword="true"/> if it does.</returns>
    public bool IsPluralMethod(IMethodSymbol method)
    {
        return method.Name is "LN" or "LNC"
            ? this.IsLocalizationMethod(method)
            : method.Name is "Plural" or "ParticularPlural" or "GetPluralString" or "GetParticularPluralString" && SymbolEqualityComparer.Default.Equals(method.ContainingType, this.localizationManager);
    }

    /// <summary>
    /// Determines whether a parameter has [CallerArgumentExpression], the system's attribute or a polyfill, which the compiler recognizes by name.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns><see langword="true"/> if the compiler fills it in with the source text of another argument.</returns>
    public static bool IsCallerArgumentExpression(IParameterSymbol parameter)
    {
        return parameter.GetAttributes().Any(IsCallerArgumentExpression);
    }

    /// <summary>
    /// Determines whether an attribute is [CallerArgumentExpression], the system's attribute or a polyfill, which the compiler recognizes by name.
    /// </summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    public static bool IsCallerArgumentExpression(AttributeData attribute)
    {
        return IsCompilerServicesAttribute(attribute, CallerArgumentExpressionAttributeName);
    }

    /// <summary>
    /// Gets the name in the [CallerArgumentExpression] of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns>The name of the parameter whose argument text the compiler passes, or <see langword="null"/> without the attribute.</returns>
    public static string? GetCallerArgumentExpressionName(IParameterSymbol parameter)
    {
        var attribute = parameter.GetAttributes().FirstOrDefault(IsCallerArgumentExpression);
        return attribute is { ConstructorArguments.Length: 1 } ? attribute.ConstructorArguments[0].Value as string : null;
    }

    /// <summary>
    /// Determines whether an attribute is one of the other caller info attributes, which the compiler applies instead of [CallerArgumentExpression].
    /// </summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns><see langword="true"/> for [CallerLineNumber], [CallerFilePath] and [CallerMemberName].</returns>
    public static bool IsOtherCallerInfo(AttributeData attribute)
    {
        return IsCompilerServicesAttribute(attribute, "CallerLineNumberAttribute")
            || IsCompilerServicesAttribute(attribute, "CallerFilePathAttribute")
            || IsCompilerServicesAttribute(attribute, "CallerMemberNameAttribute");
    }

    /// <summary>
    /// Determines whether a method may take a count text that the compiler fills in, which SGT0011 checks: every method of the localization
    /// manager and of DomainTexts, and the localization methods of a generated Texts.
    /// </summary>
    /// <param name="method">The method.</param>
    /// <returns><see langword="true"/> if the method belongs to Sundew.GetText's localization API.</returns>
    public bool MayTakeCountText(IMethodSymbol method)
    {
        var type = method.ContainingType;
        return type is not null
            && (SymbolEqualityComparer.Default.Equals(type, this.localizationManager) || SymbolEqualityComparer.Default.Equals(type, this.domainTexts) || this.IsLocalizationMethod(method));
    }

    /// <summary>
    /// Determines whether a type is a Texts class generated by Sundew.GetText.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    public bool IsGeneratedTexts(INamedTypeSymbol type)
    {
        if (type.Name != TextsEmitter.ClassName || !type.IsStatic)
        {
            return false;
        }

        return this.generatedTexts.GetOrAdd(type, x => x.GetAttributes().Any(attribute =>
            attribute.AttributeClass is not null
            && (this.generatedCodeAttribute is null ? attribute.AttributeClass.ToDisplayString() == GeneratedCodeAttributeName : SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, this.generatedCodeAttribute))
            && attribute.ConstructorArguments.Length != 0
            && attribute.ConstructorArguments[0].Value as string == CodeWriter.ToolName));
    }

    /// <summary>
    /// Determines whether a type is the localization manager.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    public bool IsManager(ITypeSymbol type)
    {
        return SymbolEqualityComparer.Default.Equals(type, this.localizationManager);
    }

    /// <summary>
    /// Determines whether a method of the localization manager returns a translated string, such as GetString and GetPluralString.
    /// </summary>
    /// <param name="method">The method.</param>
    /// <returns><see langword="true"/> if it does.</returns>
    public bool IsGetString(IMethodSymbol method)
    {
        return SymbolEqualityComparer.Default.Equals(method.ContainingType, this.localizationManager)
            && method.ReturnType.SpecialType == SpecialType.System_String
            && method.Name.StartsWith("Get", System.StringComparison.Ordinal)
            && method.Name.EndsWith("String", System.StringComparison.Ordinal);
    }

    /// <summary>
    /// Determines whether a type is a live translation.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> if it is or implements ILocalized.</returns>
    public bool IsLiveTranslation(ITypeSymbol type)
    {
        return this.Localized is not null
            && (SymbolEqualityComparer.Default.Equals(type, this.Localized) || type.AllInterfaces.Contains(this.Localized, SymbolEqualityComparer.Default));
    }

    private static bool IsCompilerServicesAttribute(AttributeData attribute, string name)
    {
        return attribute.AttributeClass is { } attributeClass && attributeClass.Name == name && attributeClass.ContainingNamespace.ToDisplayString() == CompilerServicesNamespace;
    }
}
