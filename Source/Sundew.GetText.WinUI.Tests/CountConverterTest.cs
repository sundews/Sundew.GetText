// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CountConverterTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Tests;

using AwesomeAssertions;
using Sundew.GetText.Internal;
using TUnit.Core;

/// <summary>
/// The count of a plural from a bound value.
/// </summary>
public class CountConverterTest
{
    [Test]
    public void TryConvert_When_TheValueIsIntegral_Then_ItIsTheCount()
    {
        Convert(3).Should().Be(3);
        Convert(4L).Should().Be(4);
        Convert(5u).Should().Be(5);
        Convert((short)6).Should().Be(6);
        Convert((byte)7).Should().Be(7);
        Convert(8.0).Should().Be(8);
        Convert(9.0m).Should().Be(9);
        Convert("10").Should().Be(10);
    }

    [Test]
    public void TryConvert_When_TheValueIsANativeWideOrHalfWholeNumber_Then_ItIsTheCount()
    {
        Convert((nint)3).Should().Be(3);
        Convert((nuint)4).Should().Be(4);
        Convert((System.Int128)5).Should().Be(5);
        Convert((System.UInt128)6).Should().Be(6);
        Convert(new System.Numerics.BigInteger(7)).Should().Be(7);
        Convert((System.Half)2).Should().Be(2);
        Convert((System.Int128)(-1)).Should().Be(-1);
    }

    [Test]
    public void TryConvert_When_TheValueIsOutOfRangeOrAHalfFraction_Then_ItFails()
    {
        CountConverter.TryConvert(ulong.MaxValue, out _).Should().BeFalse();
        CountConverter.TryConvert(System.Int128.MaxValue, out _).Should().BeFalse();
        CountConverter.TryConvert(System.UInt128.MaxValue, out _).Should().BeFalse();
        CountConverter.TryConvert(System.Numerics.BigInteger.Pow(10, 30), out _).Should().BeFalse();
        CountConverter.TryConvert((System.Half)2.5, out _).Should().BeFalse();
        CountConverter.TryConvert(System.Half.NaN, out _).Should().BeFalse();
        CountConverter.TryConvert(System.DayOfWeek.Tuesday, out _).Should().BeFalse();
        CountConverter.TryConvert(true, out _).Should().BeFalse();
    }

    [Test]
    public void TryConvert_When_TheValueIsNotIntegral_Then_ItFails()
    {
        CountConverter.TryConvert(1.5, out _).Should().BeFalse();
        CountConverter.TryConvert("many", out _).Should().BeFalse();
        CountConverter.TryConvert(null, out _).Should().BeFalse();
        CountConverter.TryConvert(new object(), out _).Should().BeFalse();
    }

    private static long? Convert(object value)
    {
        return CountConverter.TryConvert(value, out var count) ? count : null;
    }
}
