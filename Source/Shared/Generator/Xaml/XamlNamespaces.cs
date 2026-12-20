// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlNamespaces.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Xaml;

using System;
using System.Collections.Generic;
using System.Xml.Linq;
using Sundew.GetText.Xaml.Generator.Model;

/// <summary>
/// The XML namespaces of WPF and Avalonia XAML and how prefixed names resolve.
/// </summary>
internal static class XamlNamespaces
{
    /// <summary>The WPF presentation XML namespace.</summary>
    public const string WpfPresentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The Avalonia XML namespace.</summary>
    public const string Avalonia = "https://github.com/avaloniaui";

    /// <summary>The XAML language XML namespace (x:).</summary>
    public const string Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The XML namespace of Sundew.GetText (XmlnsDefinition).</summary>
    public const string SundewGetText = "https://github.com/sundews/Sundew.GetText";

    /// <summary>The CLR namespace of the markup extensions.</summary>
    public const string SundewGetTextClrNamespace = "Sundew.GetText";

    private static readonly HashSet<string> Ignored = new HashSet<string>(StringComparer.Ordinal)
    {
        "http://schemas.microsoft.com/expression/blend/2008",
        "http://schemas.openxmlformats.org/markup-compatibility/2006",
    };

    /// <summary>
    /// Gets the presentation XML namespace of a dialect, where Binding, Setter and the controls live.
    /// </summary>
    /// <param name="dialect">The dialect.</param>
    /// <returns>The XML namespace.</returns>
    public static string GetPresentation(XamlDialect dialect)
    {
        return dialect == XamlDialect.Avalonia ? Avalonia : WpfPresentation;
    }

    /// <summary>
    /// Determines whether an XML namespace holds no types the generator looks at (d:, mc:).
    /// </summary>
    /// <param name="xmlNamespace">The XML namespace.</param>
    /// <returns><see langword="true"/> when ignored.</returns>
    public static bool IsIgnored(string xmlNamespace)
    {
        return Ignored.Contains(xmlNamespace);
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
            return xmlNamespace.Substring(6).Trim();
        }

        if (xmlNamespace.StartsWith("clr-namespace:", StringComparison.Ordinal))
        {
            var rest = xmlNamespace.Substring(14);
            var semicolon = rest.IndexOf(';');
            return (semicolon < 0 ? rest : rest.Substring(0, semicolon)).Trim();
        }

        return null;
    }

    /// <summary>
    /// Determines whether an XML namespace maps the markup extensions of Sundew.GetText: its URI, or its CLR namespace.
    /// </summary>
    /// <param name="xmlNamespace">The XML namespace.</param>
    /// <returns><see langword="true"/> for Sundew.GetText.</returns>
    public static bool IsSundewGetText(string xmlNamespace)
    {
        return xmlNamespace == SundewGetText || GetClrNamespace(xmlNamespace) == SundewGetTextClrNamespace;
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
            return new XamlTypeName(scope.GetDefaultNamespace().NamespaceName, qualified);
        }

        var xmlNamespace = scope.GetNamespaceOfPrefix(qualified.Substring(0, colon))?.NamespaceName ?? string.Empty;
        return new XamlTypeName(xmlNamespace, qualified.Substring(colon + 1));
    }
}
