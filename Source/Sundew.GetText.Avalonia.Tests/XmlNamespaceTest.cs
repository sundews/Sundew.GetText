// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XmlNamespaceTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests;

using System.Reflection;
using AwesomeAssertions;
using global::Avalonia.Metadata;
using TUnit.Core;

/// <summary>
/// The XML namespace that XAML files declare for sgt. Every XAML file that uses the markup extensions contains it, so it must not change.
/// </summary>
public class XmlNamespaceTest
{
    private const string XmlNamespace = "http://sundew.dev/gettext";

    [Test]
    public void XmlnsDefinition_Then_TheXmlNamespaceMapsTheNamespaceOfTheMarkupExtensions()
    {
        var definitions = typeof(LocalizeExtension).Assembly.GetCustomAttributes<XmlnsDefinitionAttribute>();

        definitions.Should().ContainSingle().Which.Should().BeEquivalentTo(new { XmlNamespace, ClrNamespace = typeof(LocalizeExtension).Namespace });
    }

    [Test]
    public void XmlnsPrefix_Then_EditorsSuggestSgt()
    {
        var prefixes = typeof(LocalizeExtension).Assembly.GetCustomAttributes<XmlnsPrefixAttribute>();

        prefixes.Should().ContainSingle().Which.Should().BeEquivalentTo(new { XmlNamespace, Prefix = "sgt" });
    }
}
