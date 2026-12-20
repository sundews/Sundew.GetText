// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlNamespaces.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Xaml;

using System;
using System.Collections.Generic;
using System.Xml.Linq;
using Sundew.GetText.WinUI.Generator.Model;

/// <summary>
/// The XML namespaces of WinUI XAML and how prefixed names resolve.
/// </summary>
internal static class XamlNamespaces
{
    /// <summary>The default (presentation) XML namespace.</summary>
    public const string Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The XAML language XML namespace (x:).</summary>
    public const string Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static readonly HashSet<string> Ignored = new HashSet<string>(StringComparer.Ordinal)
    {
        Xaml,
        "http://schemas.microsoft.com/expression/blend/2008",
        "http://schemas.openxmlformats.org/markup-compatibility/2006",
    };

    /// <summary>
    /// Determines whether an XML namespace holds no types the generator looks at (x:, d:, mc:).
    /// </summary>
    /// <param name="xmlNamespace">The XML namespace, without a conditional part.</param>
    /// <returns><see langword="true"/> when ignored.</returns>
    public static bool IsIgnored(string xmlNamespace)
    {
        return Ignored.Contains(xmlNamespace);
    }

    /// <summary>
    /// Determines whether an XML namespace maps a CLR namespace (<c>using:</c> or <c>clr-namespace:</c>), where markup extensions of libraries live.
    /// </summary>
    /// <param name="xmlNamespace">The XML namespace, without a conditional part.</param>
    /// <returns><see langword="true"/> for a CLR namespace.</returns>
    public static bool IsClrNamespace(string xmlNamespace)
    {
        return xmlNamespace.StartsWith("using:", StringComparison.Ordinal) || xmlNamespace.StartsWith("clr-namespace:", StringComparison.Ordinal);
    }

    /// <summary>
    /// Gets the CLR namespace of a <c>using:</c> or <c>clr-namespace:</c> XML namespace.
    /// </summary>
    /// <param name="xmlNamespace">The XML namespace.</param>
    /// <returns>The CLR namespace, or <see langword="null"/>.</returns>
    public static string? GetClrNamespace(string xmlNamespace)
    {
        if (xmlNamespace.StartsWith("using:", StringComparison.Ordinal))
        {
            return xmlNamespace.Substring(6);
        }

        if (xmlNamespace.StartsWith("clr-namespace:", StringComparison.Ordinal))
        {
            var rest = xmlNamespace.Substring(14);
            var semicolon = rest.IndexOf(';');
            return semicolon < 0 ? rest : rest.Substring(0, semicolon);
        }

        return null;
    }

    /// <summary>
    /// Removes the conditional part of a WinUI conditional XML namespace (<c>using:X?IsApiContractPresent(...)</c>).
    /// </summary>
    /// <param name="xmlNamespace">The XML namespace.</param>
    /// <returns>The XML namespace without the condition.</returns>
    public static string StripCondition(string xmlNamespace)
    {
        var question = xmlNamespace.IndexOf('?');
        return question < 0 ? xmlNamespace : xmlNamespace.Substring(0, question);
    }

    /// <summary>
    /// Resolves a prefixed name, such as <c>sgt:Localize</c>, in the scope of an element; without a prefix, in its default namespace.
    /// </summary>
    /// <param name="scope">The element.</param>
    /// <param name="qualified">The prefixed name.</param>
    /// <returns>The XAML type name.</returns>
    public static XamlTypeName ResolvePrefixed(XElement scope, string qualified)
    {
        var colon = qualified.IndexOf(':');
        if (colon < 0)
        {
            return new XamlTypeName(StripCondition(scope.GetDefaultNamespace().NamespaceName), qualified);
        }

        var xmlNamespace = scope.GetNamespaceOfPrefix(qualified.Substring(0, colon))?.NamespaceName ?? string.Empty;
        return new XamlTypeName(StripCondition(xmlNamespace), qualified.Substring(colon + 1));
    }
}
