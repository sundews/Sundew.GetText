// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CountConverter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Globalization;
using System.Numerics;

/// <summary>
/// Converts the value a plural is counted by, as XAML binds it, to the count.
/// </summary>
internal static class CountConverter
{
    /// <summary>
    /// Converts a bound count: any integral type (native, 128-bit and <see cref="BigInteger"/> included), a floating point or decimal with an
    /// integral value, or an integer string; in the range of <see cref="long"/>.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="count">The count, 0 when the value is not one.</param>
    /// <returns><see langword="true"/> when the value is a count.</returns>
    public static bool TryConvert(object? value, out long count)
    {
        count = 0;
        switch (value)
        {
            case long longValue:
                count = longValue;
                return true;
            case int intValue:
                count = intValue;
                return true;
            case short shortValue:
                count = shortValue;
                return true;
            case sbyte sbyteValue:
                count = sbyteValue;
                return true;
            case byte byteValue:
                count = byteValue;
                return true;
            case ushort ushortValue:
                count = ushortValue;
                return true;
            case uint uintValue:
                count = uintValue;
                return true;
            case ulong ulongValue when ulongValue <= long.MaxValue:
                count = (long)ulongValue;
                return true;
            case nint nativeValue:
                count = nativeValue;
                return true;
            case nuint nativeValue when (ulong)nativeValue <= long.MaxValue:
                count = (long)nativeValue;
                return true;
            case Int128 int128Value when int128Value >= long.MinValue && int128Value <= long.MaxValue:
                count = (long)int128Value;
                return true;
            case UInt128 uint128Value when uint128Value <= (ulong)long.MaxValue:
                count = (long)uint128Value;
                return true;
            case BigInteger bigValue when bigValue >= long.MinValue && bigValue <= long.MaxValue:
                count = (long)bigValue;
                return true;
            case double doubleValue when IsIntegral(doubleValue):
                count = (long)doubleValue;
                return true;
            case float floatValue when IsIntegral(floatValue):
                count = (long)floatValue;
                return true;
            case Half halfValue when IsIntegral((double)halfValue):
                count = (long)(double)halfValue;
                return true;
            case decimal decimalValue when decimal.Truncate(decimalValue) == decimalValue && decimalValue >= long.MinValue && decimalValue <= long.MaxValue:
                count = (long)decimalValue;
                return true;
            case string text:
                return long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out count);
            default:
                return false;
        }
    }

    private static bool IsIntegral(double value)
    {
        return Math.Floor(value) == value && value >= long.MinValue && value <= long.MaxValue;
    }
}
