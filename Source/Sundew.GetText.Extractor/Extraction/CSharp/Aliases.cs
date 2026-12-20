// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Aliases.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction.CSharp;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// The user's own wrapper methods that sgx extracts like the shorthand of the generated <c>Texts</c>: declared with
/// <c>&lt;SundewGetTextAlias Include="Tr" As="L" /&gt;</c> in the project or with <c>--alias Tr=L</c>.
/// </summary>
internal static class Aliases
{
    /// <summary>
    /// The method names sgx already extracts, which cannot be aliases.
    /// </summary>
    public static readonly IReadOnlySet<string> BuiltInNames = new HashSet<string>(StringComparer.Ordinal)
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
    /// Checks an alias.
    /// </summary>
    /// <param name="name">The method name.</param>
    /// <param name="kindText">The kind as written, or <see langword="null"/>.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="problem">What is wrong, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the alias can be used.</returns>
    public static bool TryParse(string name, string? kindText, out AliasKind kind, out string? problem)
    {
        kind = AliasKind.L;
        if (string.IsNullOrWhiteSpace(name) || !SyntaxFacts.IsValidIdentifier(name))
        {
            problem = "the alias '" + name + "' is not a method name";
            return false;
        }

        if (BuiltInNames.Contains(name))
        {
            problem = "the alias '" + name + "' is a method name sgx already extracts";
            return false;
        }

        if (kindText is null)
        {
            problem = "the alias '" + name + "' has no As: write As=\"L\", \"LC\", \"LN\" or \"LNC\"";
            return false;
        }

        switch (kindText)
        {
            case "L":
                kind = AliasKind.L;
                break;
            case "LC":
                kind = AliasKind.LC;
                break;
            case "LN":
                kind = AliasKind.LN;
                break;
            case "LNC":
                kind = AliasKind.LNC;
                break;
            default:
                problem = "the alias '" + name + "' has As '" + kindText + "': As must be L, LC, LN or LNC";
                return false;
        }

        problem = null;
        return true;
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
            merged.TryAdd(pair.Key, pair.Value);
        }

        return merged;
    }
}
