// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ValueConverters.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Analysis;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

/// <summary>
/// Finds the strings that a value converter of Avalonia, WPF or WinUI translates itself. Only a returned value that Localizable(...) or a live text can
/// take the place of is found: not a string put together from a translation, nor one that comes from a variable or a helper method.
/// </summary>
internal sealed class ValueConverters
{
    private const string ConvertMethod = "Convert";
    private const string AvaloniaConverters = "Avalonia.Data.Converters";
    private const string FuncValueConverter = "FuncValueConverter";
    private static readonly string[] ConverterInterfaces =
    {
        AvaloniaConverters + ".IValueConverter",
        "System.Windows.Data.IValueConverter",
        "Microsoft.UI.Xaml.Data.IValueConverter",
    };

    private readonly LocalizationMethods methods;
    private readonly AliasMethods? aliases;
    private readonly List<IMethodSymbol> convertMethods;

    private ValueConverters(LocalizationMethods methods, AliasMethods? aliases, List<IMethodSymbol> convertMethods)
    {
        this.methods = methods;
        this.aliases = aliases;
        this.convertMethods = convertMethods;
    }

    /// <summary>
    /// Resolves the converter interfaces of a compilation.
    /// </summary>
    /// <param name="methods">The localization methods.</param>
    /// <param name="aliases">The aliases, if the project declares any.</param>
    /// <returns>The converters, or <see langword="null"/> when the compilation knows no value converter.</returns>
    public static ValueConverters? TryCreate(LocalizationMethods methods, AliasMethods? aliases)
    {
        var convertMethods = ConverterInterfaces
            .SelectMany(x => methods.Compilation.GetTypesByMetadataName(x))
            .SelectMany(x => x.GetMembers(ConvertMethod).OfType<IMethodSymbol>())
            .ToList();
        return convertMethods.Count == 0 ? null : new ValueConverters(methods, aliases, convertMethods);
    }

    /// <summary>
    /// Finds the translated strings among the values that an expression can have.
    /// </summary>
    /// <param name="value">The returned value.</param>
    /// <returns>The operations that give a translated string.</returns>
    public IReadOnlyList<IOperation> FindTranslatedStrings(IOperation? value)
    {
        List<IOperation>? found = null;
        this.AddTranslatedStrings(value, ref found);
        return found is null ? Array.Empty<IOperation>() : found;
    }

    /// <summary>
    /// Finds the converter whose result a return statement gives.
    /// </summary>
    /// <param name="operation">The return operation.</param>
    /// <param name="containingSymbol">The member that contains it.</param>
    /// <returns>The name of the converter's type, or of the member that holds a FuncValueConverter; <see langword="null"/> when it is no converter's result.</returns>
    public string? FindConverterName(IOperation operation, ISymbol containingSymbol)
    {
        for (var parent = operation.Parent; parent is not null; parent = parent.Parent)
        {
            switch (parent)
            {
                case ILocalFunctionOperation:
                    return null;
                case IAnonymousFunctionOperation function:
                    return IsFunctionOfConverter(function) ? GetName(containingSymbol) : null;
            }
        }

        return containingSymbol is IMethodSymbol method && this.IsConvert(method) ? method.ContainingType.Name : null;
    }

    private static string GetName(ISymbol containingSymbol)
    {
        return containingSymbol is IMethodSymbol { MethodKind: not MethodKind.Ordinary } method ? method.AssociatedSymbol?.Name ?? method.ContainingType.Name : containingSymbol.Name;
    }

    private static bool IsFunctionOfConverter(IAnonymousFunctionOperation function)
    {
        IOperation? parent = function.Parent;
        while (parent is IDelegateCreationOperation or IConversionOperation)
        {
            parent = parent.Parent;
        }

        // The first parameter of the constructor, also when a derived class calls it: the second one converts back.
        return parent is IArgumentOperation { Parameter: { Ordinal: 0, ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor, ContainingType: var type } } }
            && type.Name == FuncValueConverter
            && type.ContainingNamespace.ToDisplayString() == AvaloniaConverters;
    }

    private bool IsConvert(IMethodSymbol method)
    {
        for (var current = method.PartialDefinitionPart ?? method; current is not null; current = current.OverriddenMethod)
        {
            foreach (var convert in this.convertMethods)
            {
                if (SymbolEqualityComparer.Default.Equals(current.ContainingType.FindImplementationForInterfaceMember(convert), current))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void AddTranslatedStrings(IOperation? value, ref List<IOperation>? found)
    {
        switch (value)
        {
            case IConversionOperation { OperatorMethod: null } conversion:
                this.AddTranslatedStrings(conversion.Operand, ref found);
                return;
            case IConditionalOperation conditional:
                this.AddTranslatedStrings(conditional.WhenTrue, ref found);
                this.AddTranslatedStrings(conditional.WhenFalse, ref found);
                return;
            case ICoalesceOperation coalesce:
                if (coalesce.Type?.SpecialType == SpecialType.System_String && coalesce.Value.Type is { } type && this.methods.IsLiveTranslation(type))
                {
                    // live ?? "none": the live text becomes a string, which is no conversion of its own in the tree.
                    (found ??= new List<IOperation>()).Add(coalesce.Value);
                }
                else
                {
                    this.AddTranslatedStrings(coalesce.Value, ref found);
                }

                this.AddTranslatedStrings(coalesce.WhenNull, ref found);
                return;
            case ISwitchExpressionOperation switchExpression:
                foreach (var arm in switchExpression.Arms)
                {
                    this.AddTranslatedStrings(arm.Value, ref found);
                }

                return;
            case IConditionalAccessOperation access:
                var count = found?.Count ?? 0;
                this.AddTranslatedStrings(access.WhenNotNull, ref found);
                if (found is not null && found.Count > count)
                {
                    // The whole x?.Text, not only its .Text.
                    found.RemoveRange(count, found.Count - count);
                    found.Add(access);
                }

                return;
        }

        if (value is not null && this.IsTranslatedString(value))
        {
            (found ??= new List<IOperation>()).Add(value);
        }
    }

    private bool IsTranslatedString(IOperation value)
    {
        if (value.Type?.SpecialType != SpecialType.System_String)
        {
            return false;
        }

        return value switch
        {
            IPropertyReferenceOperation { Property: { Name: "Text" } property } => this.methods.IsLiveTranslation(property.ContainingType),
            IConversionOperation { Operand.Type: { } type } => this.methods.IsLiveTranslation(type),
            IInvocationOperation { TargetMethod: { Name: "ToString", Parameters.Length: 0 }, Instance.Type: { } type } => this.methods.IsLiveTranslation(type),
            IInvocationOperation { TargetMethod: var method } => this.methods.IsGetString(method) || this.aliases?.Find(method) is not null,
            _ => false,
        };
    }
}
