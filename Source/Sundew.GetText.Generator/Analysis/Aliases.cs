// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Aliases.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Analysis;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// The user's own wrapper methods that sgx extracts and the analyzer checks like the shorthand of the generated <c>Texts</c>: declared with
/// <c>&lt;SundewGetTextAlias Include="Tr" As="L" /&gt;</c> in the project, or for sgx alone with <c>--alias Tr=L</c>. The two sides may be
/// written in either order, because one of them is always the shape of the shorthand.
/// </summary>
internal static class Aliases
{
    private const char NameSeparator = ';';

    /// <summary>
    /// The method names sgx already extracts, which cannot be aliases.
    /// </summary>
    public static readonly ICollection<string> BuiltInNames = new HashSet<string>(StringComparer.Ordinal)
    {
        "L", "LC", "LN", "LNC", "Localizable", "Text", "Particular", "Plural", "ParticularPlural", "Format", "ParticularFormat",
        "GetString", "GetParticularString", "GetPluralString", "GetParticularPluralString", "GetFormattedString", "GetFormattedPluralString",
        "EnumText", "GetEnumString",
    };

    /// <summary>
    /// Gets the canonical parameter names of an alias kind, by position.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The names.</returns>
    public static string[] GetParameters(AliasKind kind)
    {
        return kind switch
        {
            AliasKind.L => new[] { "text" },
            AliasKind.LC => new[] { "context", "text" },
            AliasKind.LN => new[] { "text", "pluralText", "count" },
            _ => new[] { "context", "text", "pluralText", "count" },
        };
    }

    /// <summary>
    /// Gets the shape of the shorthand that a text names.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The shape, or <see langword="null"/> when the text is not <c>L</c>, <c>LC</c>, <c>LN</c> or <c>LNC</c>.</returns>
    public static AliasKind? GetKind(string? text)
    {
        return text switch
        {
            "L" => AliasKind.L,
            "LC" => AliasKind.LC,
            "LN" => AliasKind.LN,
            "LNC" => AliasKind.LNC,
            _ => null,
        };
    }

    /// <summary>
    /// Reads an alias, whose two sides may be in either order: <c>Tr</c> and <c>L</c>, or <c>L</c> and <c>Tr</c>.
    /// </summary>
    /// <param name="include">The first side: the <c>Include</c> of an item, or what is before the <c>=</c>.</param>
    /// <param name="asText">The second side: the <c>As</c> of an item, or what is after the <c>=</c>; <see langword="null"/> or empty when it is missing.</param>
    /// <param name="isItem">Whether the alias is an item of a project, for what the problem says to write; otherwise it is an option of sgx.</param>
    /// <param name="name">The name of the user's own method.</param>
    /// <param name="kind">The shape.</param>
    /// <param name="problem">What is wrong, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the alias can be used.</returns>
    public static bool TryParse(string include, string? asText, bool isItem, out string name, out AliasKind kind, out string? problem)
    {
        name = include;
        kind = AliasKind.L;
        var includeKind = GetKind(include);
        if (string.IsNullOrEmpty(asText))
        {
            problem = includeKind is not null
                ? "the alias '" + include + "' has no As: write the name of your own method there"
                : GetNameProblem(include, kind, isItem) ?? "the alias '" + include + "' has no As: write As=\"L\", \"LC\", \"LN\" or \"LNC\"";
            return false;
        }

        var shapeKind = GetKind(asText);
        if (includeKind is not null && shapeKind is not null)
        {
            problem = "the alias '" + include + "' has As '" + asText + "', and both are built in: one of them must be the name of your own method";
            return false;
        }

        if ((includeKind ?? shapeKind) is not { } found)
        {
            problem = "the alias '" + include + "' has As '" + asText + "': one of them must be L, LC, LN or LNC";
            return false;
        }

        kind = found;
        name = includeKind is null ? include : asText!;
        problem = GetNameProblem(name, kind, isItem);
        return problem is null;
    }

    /// <summary>
    /// Reads the <c>Generate</c> of an alias, which says whether the wrapper method is generated into the project's Texts.
    /// </summary>
    /// <param name="text">The text, or <see langword="null"/> or empty when it is missing.</param>
    /// <returns>Whether the method is generated, or <see langword="null"/> when the text is neither <c>true</c> nor <c>false</c>, in any case.</returns>
    public static bool? TryParseGenerate(string? text)
    {
        text = text?.Trim();
        if (string.IsNullOrEmpty(text) || string.Equals(text, "false", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return string.Equals(text, "true", StringComparison.OrdinalIgnoreCase) ? true : null;
    }

    /// <summary>
    /// Merges the aliases of a project with those of the command line; the project's win for the same name.
    /// </summary>
    /// <param name="project">The project's aliases.</param>
    /// <param name="commandLine">The command line's aliases.</param>
    /// <returns>The aliases by name.</returns>
    public static Dictionary<string, AliasKind> Merge(IEnumerable<KeyValuePair<string, AliasKind>> project, IEnumerable<KeyValuePair<string, AliasKind>> commandLine)
    {
        var merged = new Dictionary<string, AliasKind>(StringComparer.Ordinal);
        foreach (var pair in project.Concat(commandLine))
        {
            if (!merged.ContainsKey(pair.Key))
            {
                merged.Add(pair.Key, pair.Value);
            }
        }

        return merged;
    }

    private static string? GetNameProblem(string name, AliasKind kind, bool isItem)
    {
        if (name.IndexOf(NameSeparator) >= 0)
        {
            // MSBuild splits an Include at semicolons, but not an As.
            var names = name.Split(NameSeparator).Select(x => x.Trim()).Where(x => x.Length != 0);
            return "the alias '" + name + "' is more than one method name: declare each on its own, "
                + (isItem ? "or write Include=\"" + string.Join(";", names) + "\" As=\"" + kind + "\"" : "as in --alias " + string.Join(" ", names.Select(x => kind + "=" + x)));
        }

        if (!SyntaxFacts.IsValidIdentifier(name))
        {
            return "the alias '" + name + "' is not a method name";
        }

        return BuiltInNames.Contains(name) ? "the alias '" + name + "' is a method name sgx already extracts" : null;
    }
}
