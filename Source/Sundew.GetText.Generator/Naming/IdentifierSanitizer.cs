// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IdentifierSanitizer.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Naming;

using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// Turns a root namespace into a valid C# namespace name.
/// </summary>
internal static class IdentifierSanitizer
{
    /// <summary>
    /// Sanitizes each dot-separated part: invalid identifier characters become <c>_</c>, a leading digit gets <c>_</c> in front, and C# keywords get <c>@</c>.
    /// </summary>
    /// <param name="rootNamespace">The root namespace, or an assembly name.</param>
    /// <returns>The namespace name; empty for the global namespace.</returns>
    public static string SanitizeNamespace(string rootNamespace)
    {
        var parts = rootNamespace.Split('.').Select(x => x.Trim()).Where(x => x.Length != 0).Select(SanitizeIdentifier);
        return string.Join(".", parts);
    }

    /// <summary>
    /// Sanitizes one identifier.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>A valid identifier.</returns>
    public static string SanitizeIdentifier(string name)
    {
        var builder = new StringBuilder(name.Length + 1);
        foreach (var character in name)
        {
            builder.Append(SyntaxFacts.IsIdentifierPartCharacter(character) ? character : '_');
        }

        if (builder.Length == 0 || !SyntaxFacts.IsIdentifierStartCharacter(builder[0]))
        {
            builder.Insert(0, '_');
        }

        var identifier = builder.ToString();

        // "global" would read as the global alias; the other contextual keywords are valid namespace names.
        return SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None || identifier == "global"
            ? "@" + identifier
            : identifier;
    }
}
