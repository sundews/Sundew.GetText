// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgumentNameDeriver.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Xaml;

using System;
using System.Xml.Linq;

/// <summary>
/// Derives the name of an argument from its binding (named placeholders, rule 3): the last segment of the <c>{x:Bind}</c> or
/// <c>{Binding}</c> path, so <c>ViewModel.Done</c>, <c>((local:T)X).Done</c> and <c>Items[0].Done</c> are all <c>Done</c>, or the property of a
/// <c>{TemplateBinding Done}</c>, which a theme dictionary without code-behind needs for a NativeAOT-safe binding.
/// </summary>
internal static class ArgumentNameDeriver
{
    /// <summary>
    /// Derives the name.
    /// </summary>
    /// <param name="scope">The element whose namespace prefixes apply.</param>
    /// <param name="raw">The attribute value.</param>
    /// <param name="error">Why no name can be derived.</param>
    /// <returns>The name, or <see langword="null"/>.</returns>
    public static string? Derive(XElement scope, string raw, out string? error)
    {
        error = null;
        var value = raw.Trim();
        if (!MarkupExtensionSyntax.IsMarkupExtension(value))
        {
            error = "a literal value has no name";
            return null;
        }

        if (!MarkupExtensionSyntax.TryParse(value, out var syntax, out var parseError))
        {
            error = parseError;
            return null;
        }

        var type = XamlNamespaces.ResolvePrefixed(scope, syntax!.Type);
        var isBind = type.XmlNamespace == XamlNamespaces.Xaml && type.Name == "Bind";
        var isBinding = type.XmlNamespace == XamlNamespaces.Presentation && type.Name == "Binding";
        var isTemplateBinding = type.XmlNamespace == XamlNamespaces.Presentation && type.Name == "TemplateBinding";
        if (!isBind && !isBinding && !isTemplateBinding)
        {
            error = "{" + syntax.Type + "} is not {x:Bind}, {Binding} or {TemplateBinding}";
            return null;
        }

        var path = (syntax.Get(isTemplateBinding ? "Property" : "Path") ?? (syntax.Positional.Count > 0 ? syntax.Positional[0] : null))?.Trim();
        return Derive(path, "{" + syntax.Type + "}", out error);
    }

    /// <summary>
    /// Derives the name from a binding path.
    /// </summary>
    /// <param name="path">The path, or <see langword="null"/>.</param>
    /// <param name="binding">The binding, for the message.</param>
    /// <param name="error">Why no name can be derived.</param>
    /// <returns>The name, or <see langword="null"/>.</returns>
    public static string? Derive(string? path, string binding, out string? error)
    {
        error = null;
        if (path is null || path.Length == 0)
        {
            error = binding + " has no path";
            return null;
        }

        if (path.StartsWith("!", StringComparison.Ordinal))
        {
            error = "the path '" + path + "' is a negation";
            return null;
        }

        if (path.EndsWith(")", StringComparison.Ordinal))
        {
            error = "the path '" + path + "' ends in a function call or an attached property";
            return null;
        }

        if (path.EndsWith("]", StringComparison.Ordinal))
        {
            error = "the path '" + path + "' ends in an indexer";
            return null;
        }

        var last = path.Substring(path.LastIndexOf('.') + 1);
        var close = last.LastIndexOf(')');
        if (close >= 0)
        {
            last = last.Substring(close + 1);
        }

        if (!IsIdentifier(last))
        {
            error = "the last segment of the path '" + path + "' is not a name";
            return null;
        }

        return last;
    }

    /// <summary>
    /// Determines whether a text is an identifier.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> for an identifier.</returns>
    public static bool IsIdentifier(string text)
    {
        if (text.Length == 0 || !(char.IsLetter(text[0]) || text[0] == '_'))
        {
            return false;
        }

        foreach (var character in text)
        {
            if (!char.IsLetterOrDigit(character) && character != '_')
            {
                return false;
            }
        }

        return true;
    }
}
