// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CultureNumberConverter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.Converters;

using System;
using System.Globalization;
using global::Avalonia.Data.Converters;

/// <summary>
/// Q4: formats a number with two decimals in the culture it is given, which is the language's, so the text follows a language change
/// although the number does not change.
/// </summary>
public sealed class CultureNumberConverter : IValueConverter
{
    /// <inheritdoc/>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is IFormattable number ? number.ToString("N2", culture) : value;
    }

    /// <inheritdoc/>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException("A text cannot be converted back.");
    }
}
