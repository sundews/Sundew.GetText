// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EnumModel.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Model;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// A [LocalizedEnum] enum: its type, context and switch arms, or the reason it is skipped.
/// </summary>
/// <param name="FullyQualifiedName">The fully qualified type name, such as <c>global::LibA.Status</c>.</param>
/// <param name="Context">The msgctxt: the enum's simple type name.</param>
/// <param name="Members">The switch arms, one per distinct value.</param>
/// <param name="IsGenerated">Whether a registration is generated; false when the enum cannot be registered.</param>
/// <param name="Diagnostics">Diagnostics about the enum.</param>
internal sealed record EnumModel(string FullyQualifiedName, string Context, EquatableArray<EnumMemberModel> Members, bool IsGenerated, EquatableArray<DiagnosticInfo> Diagnostics)
{
    /// <summary>The metadata name of [Localized].</summary>
    public const string LocalizedAttributeName = "Sundew.GetText.LocalizedAttribute";

    /// <summary>The metadata name of [LocalizedEnum].</summary>
    public const string LocalizedEnumAttributeName = "Sundew.GetText.LocalizedEnumAttribute";

    private const string ObsoleteAttributeName = "System.ObsoleteAttribute";

    /// <summary>
    /// Creates the model of an enum.
    /// </summary>
    /// <param name="type">The enum type.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The model.</returns>
    public static EnumModel Create(INamedTypeSymbol type, CancellationToken cancellationToken)
    {
        var fullyQualifiedName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var location = type.Locations.FirstOrDefault();
        if (IsInGenericType(type))
        {
            return Skipped(fullyQualifiedName, type, DiagnosticInfo.Create(Generator.Diagnostics.EnumInGenericType, location, type.ToDisplayString()));
        }

        if (!IsAccessibleInAssembly(type))
        {
            return Skipped(fullyQualifiedName, type, DiagnosticInfo.Create(Generator.Diagnostics.EnumNotAccessible, location, type.ToDisplayString()));
        }

        var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();
        var arms = new List<(object? Value, IFieldSymbol Field, string Text, bool HasLocalized)>();
        foreach (var field in type.GetMembers().OfType<IFieldSymbol>().Where(x => x.HasConstantValue))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var localized = GetLocalizedText(field);
            var text = localized ?? field.Name;
            var index = arms.FindIndex(x => Equals(x.Value, field.ConstantValue));
            if (index < 0)
            {
                arms.Add((field.ConstantValue, field, text, localized is not null));
                continue;
            }

            var existing = arms[index];
            if (localized is null)
            {
                continue;
            }

            if (!existing.HasLocalized)
            {
                // The first declared member with [Localized] wins over an earlier member without it.
                arms[index] = (field.ConstantValue, field, text, true);
            }
            else if (existing.Text != text)
            {
                diagnostics.Add(DiagnosticInfo.Create(Generator.Diagnostics.ConflictingTexts, field.Locations.FirstOrDefault(), field.Name, existing.Field.Name));
            }
        }

        var fields = type.GetMembers().OfType<IFieldSymbol>().Where(x => x.HasConstantValue).ToList();
        var members = arms.Select(x => new EnumMemberModel(GetArmPattern(fullyQualifiedName, x.Field, fields), x.Text)).ToImmutableArray();
        return new EnumModel(fullyQualifiedName, type.Name, new EquatableArray<EnumMemberModel>(members), true, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
    }

    /// <summary>
    /// Gets the text of a [Localized] attribute on a field.
    /// </summary>
    /// <param name="field">The field.</param>
    /// <returns>The text, or <see langword="null"/> when the field has no [Localized] text.</returns>
    public static string? GetLocalizedText(IFieldSymbol field)
    {
        foreach (var attribute in field.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() == LocalizedAttributeName && attribute.ConstructorArguments.Length == 1)
            {
                return attribute.ConstructorArguments[0].Value as string;
            }
        }

        return null;
    }

    private static string EscapeKeyword(string name) => SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : "@" + name;

    // The member's name, or a member with the same value that is not [Obsolete]; else a cast constant, because naming an obsolete member
    // gives CS0618 in the consumer's build, or the error CS0619, which no pragma suppresses.
    private static string GetArmPattern(string fullyQualifiedName, IFieldSymbol field, IReadOnlyList<IFieldSymbol> fields)
    {
        var named = IsObsolete(field) ? fields.FirstOrDefault(x => Equals(x.ConstantValue, field.ConstantValue) && !IsObsolete(x)) : field;
        if (named is not null)
        {
            return fullyQualifiedName + "." + EscapeKeyword(named.Name);
        }

        return "(" + fullyQualifiedName + ")(" + SymbolDisplay.FormatPrimitive(field.ConstantValue!, quoteStrings: false, useHexadecimalNumbers: false) + ")";
    }

    private static bool IsObsolete(IFieldSymbol field)
    {
        return field.GetAttributes().Any(x => x.AttributeClass?.ToDisplayString() == ObsoleteAttributeName);
    }

    private static EnumModel Skipped(string fullyQualifiedName, INamedTypeSymbol type, DiagnosticInfo diagnostic)
    {
        return new EnumModel(fullyQualifiedName, type.Name, EquatableArray<EnumMemberModel>.Empty, false, new EquatableArray<DiagnosticInfo>(ImmutableArray.Create(diagnostic)));
    }

    private static bool IsInGenericType(INamedTypeSymbol type)
    {
        for (var containing = type.ContainingType; containing is not null; containing = containing.ContainingType)
        {
            if (containing.IsGenericType)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAccessibleInAssembly(INamedTypeSymbol type)
    {
        for (ISymbol? current = type; current is INamedTypeSymbol named; current = named.ContainingType)
        {
            switch (named.DeclaredAccessibility)
            {
                case Accessibility.Private:
                case Accessibility.Protected:
                case Accessibility.ProtectedAndInternal:
                    return false;
            }
        }

        return true;
    }
}
