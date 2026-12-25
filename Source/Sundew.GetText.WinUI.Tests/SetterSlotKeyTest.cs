// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SetterSlotKeyTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Tests;

using System;
using System.Globalization;
using AwesomeAssertions;
using Sundew.GetText.Internal;
using TUnit.Core;

/// <summary>
/// The key of a WinUI Setter slot: slots are never removed, so the key must not hold a converter, which can be a new instance per page.
/// </summary>
public class SetterSlotKeyTest
{
    private static readonly object Property = new object();

    [Test]
    public void Equals_When_OnlyTheConverterOrItsParameterDiffers_Then_TheKeysNameTheSameSlot()
    {
        var first = new SetterSlotKey(Property, Request("Open", new Conversion(new object(), "Short")));
        var second = new SetterSlotKey(Property, Request("Open", new Conversion(new object(), "Long")));
        var none = new SetterSlotKey(Property, Request("Open", null));

        first.Should().Be(second);
        first.GetHashCode().Should().Be(second.GetHashCode());
        first.Should().Be(none);
    }

    [Test]
    public void Equals_When_ThePropertyOrTheTextDiffers_Then_TheKeysNameOtherSlots()
    {
        var key = new SetterSlotKey(Property, Request("Open", null));

        key.Should().NotBe(new SetterSlotKey(new object(), Request("Open", null)));
        key.Should().NotBe(new SetterSlotKey(Property, Request("Close", null)));
        key.Should().NotBe(new SetterSlotKey(Property, new LocalizationRequest("Domain", "Menu", "Open", null, null)));
    }

    private static LocalizationRequest Request(string text, XamlValueConversion? conversion)
    {
        return new LocalizationRequest("Domain", null, text, null, null, null, conversion);
    }

    private sealed class Conversion : XamlValueConversion
    {
        public Conversion(object converter, object? parameter)
            : base(converter, parameter)
        {
        }

        public override object? Convert(object? value, CultureInfo culture, out Exception? error)
        {
            error = null;
            return value;
        }
    }
}
