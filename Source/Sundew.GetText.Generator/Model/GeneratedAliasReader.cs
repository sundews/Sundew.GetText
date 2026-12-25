// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GeneratedAliasReader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Model;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.Generator.Analysis;
using Sundew.GetText.Generator.Emit;

/// <summary>
/// Reads the aliases that the project wants to have generated, and reports those that cannot be: a method that does not compile in Texts would
/// be an error in generated code, where nothing says that the item is the cause.
/// </summary>
internal static class GeneratedAliasReader
{
    private const string Separator = "||";
    private const string LocalizeFormatName = "Sundew.GetText.LocalizeFormat";
    private const string LocalizableTextName = "Sundew.GetText.LocalizableText";
    private const string TextType = "string";
    private const string CountType = "long";
    private const string Discard = "_";
    private const string NameOf = "nameof";

    // The names Texts already has besides those of the shorthand, which cannot be aliases at all.
    private static readonly string[] TextsMembers = { TextsEmitter.ClassName, "Domain", "For", "RegisterCatalogs" };

    /// <summary>
    /// Reads the aliases.
    /// </summary>
    /// <param name="items">The items with a <c>Generate</c>, which build/Sundew.GetText.targets joins to <c>Tr=L=true||LC=TrC=true</c>.</param>
    /// <param name="isTextsEnabled">Whether the project has a generated Texts at all (<c>SundewGetTextTexts</c>).</param>
    /// <param name="isGlobalUsing">Whether the members of Texts are in scope everywhere (<c>SundewGetTextGlobalUsing</c>).</param>
    /// <param name="texts">The part of Texts that the project writes itself, or <see langword="null"/>.</param>
    /// <param name="diagnostics">Receives SGT1005 for an item that gives no method.</param>
    /// <returns>The aliases to generate, in the order of the items.</returns>
    public static EquatableArray<GeneratedAlias> Read(string items, bool isTextsEnabled, bool isGlobalUsing, INamedTypeSymbol? texts, ImmutableArray<DiagnosticInfo>.Builder diagnostics)
    {
        var aliases = new List<GeneratedAlias>();
        foreach (var item in items.Split(new[] { Separator }, StringSplitOptions.RemoveEmptyEntries))
        {
            Location? location = null;
            if (ReadItem(item, isTextsEnabled, isGlobalUsing, texts, aliases, ref location) is { } problem)
            {
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.AliasNotGenerated, location, problem));
            }
        }

        return new EquatableArray<GeneratedAlias>(aliases.ToImmutableArray());
    }

    // What is wrong with the item, or null.
    private static string? ReadItem(string item, bool isTextsEnabled, bool isGlobalUsing, INamedTypeSymbol? texts, List<GeneratedAlias> aliases, ref Location? location)
    {
        var (alias, generate) = Split(item);
        var (include, asText) = Split(alias);

        // The targets write a semicolon, which would start a comment there, as one '|'.
        include = include.Replace('|', ';');
        asText = asText.Replace('|', ';');
        if (Aliases.TryParseGenerate(generate) is not { } isGenerated)
        {
            return "the alias '" + include + "' has Generate '" + generate + "': write true or false";
        }

        if (!isGenerated)
        {
            return null;
        }

        if (!isTextsEnabled)
        {
            return "SundewGetTextTexts is false, so this project has no generated Texts class for the alias '" + include + "'";
        }

        if (!Aliases.TryParse(include, asText, true, out var name, out var kind, out var problem))
        {
            return problem;
        }

        if (SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None)
        {
            return "the alias '" + name + "' is a keyword of C#";
        }

        // The global using brings the method into scope in every file, where the compiler then finds it instead of the discard or the operator.
        if (isGlobalUsing && name is Discard or NameOf)
        {
            return "the alias '" + name + "' would make every " + (name == Discard ? "discard of the project, such as '_ = Save()'," : "'nameof(...)' of the project") + " a compile error; choose another name";
        }

        if (TextsMembers.Contains(name))
        {
            return "the alias '" + name + "' has the name of the generated Texts class or of a member of it";
        }

        if (aliases.FirstOrDefault(x => x.Name == name) is { } earlier)
        {
            return earlier.Kind == kind ? null : "the alias '" + name + "' is declared again, with the shape " + kind + "; the first, with " + earlier.Kind + ", is generated";
        }

        if (texts?.GetMembers(name).FirstOrDefault(x => IsInTheWay(x, kind)) is { } member)
        {
            location = member.Locations.FirstOrDefault();
            return "'" + member.ToDisplayString() + "' already exists in the project; remove it, or leave out Generate to use it as the alias '" + name + "'";
        }

        aliases.Add(new GeneratedAlias(name, kind));
        return null;
    }

    private static (string Left, string Right) Split(string text)
    {
        var index = text.LastIndexOf('=');
        return index < 0 ? (text.Trim(), string.Empty) : (text.Substring(0, index).Trim(), text.Substring(index + 1).Trim());
    }

    // A method of the project may be another overload of the generated ones, but not the same one.
    private static bool IsInTheWay(ISymbol member, AliasKind kind)
    {
        return member is not IMethodSymbol { Arity: 0 } method
            ? member is not IMethodSymbol
            : GetSignatures(kind).Any(x => x.Length == method.Parameters.Length && x.Zip(method.Parameters, IsParameter).All(y => y));
    }

    private static bool IsParameter(string type, IParameterSymbol parameter)
    {
        return parameter.RefKind == RefKind.None && type switch
        {
            TextType => parameter.Type.SpecialType == SpecialType.System_String,
            CountType => parameter.Type.SpecialType == SpecialType.System_Int64,
            _ => parameter.Type.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString() == type,
        };
    }

    // The parameters of the overloads that TextsEmitter emits.
    private static IEnumerable<string[]> GetSignatures(AliasKind kind)
    {
        var context = kind is AliasKind.LC or AliasKind.LNC ? new[] { TextType } : Array.Empty<string>();
        var signatures = kind switch
        {
            AliasKind.L => new[] { new[] { TextType }, new[] { LocalizeFormatName }, new[] { LocalizableTextName } },
            AliasKind.LC => new[] { new[] { TextType }, new[] { LocalizeFormatName } },
            _ => new[]
            {
                new[] { TextType, TextType, CountType, TextType },
                new[] { LocalizeFormatName, LocalizeFormatName, CountType, TextType },
                new[] { TextType, LocalizeFormatName, CountType, TextType },
            },
        };
        return signatures.Select(x => context.Concat(x).ToArray());
    }
}
