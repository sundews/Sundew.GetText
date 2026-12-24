// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MarkupExtensionReturnTypeTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System;
using System.Windows.Markup;
using AwesomeAssertions;
using TUnit.Core;

/// <summary>
/// The Visual Studio XAML editor checks the declared return type of a markup extension against the place it is written in. What these
/// extensions return depends on that place, so a declared type gives false errors somewhere: object as an argument inside
/// sgt:Localize and sgt:Plural, BindingBase on a property such as TextBlock.Text.
/// </summary>
public class MarkupExtensionReturnTypeTest
{
    [Test]
    [Arguments(typeof(ArgExtension))]
    [Arguments(typeof(LocalizeExtension))]
    [Arguments(typeof(PluralExtension))]
    public void MarkupExtension_When_ItsResultDependsOnTheTarget_Then_NoReturnTypeIsDeclared(Type extensionType)
    {
        Attribute.IsDefined(extensionType, typeof(MarkupExtensionReturnTypeAttribute), inherit: true).Should().BeFalse();
    }
}
