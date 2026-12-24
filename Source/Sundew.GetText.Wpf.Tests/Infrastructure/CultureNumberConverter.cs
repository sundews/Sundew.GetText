// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CultureNumberConverter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests.Infrastructure;

using System;
using System.Globalization;
using System.Windows.Data;

/// <summary>
/// Formats a number with two decimals in the culture it is given.
/// </summary>
public sealed class CultureNumberConverter : IValueConverter
{
    /// <summary>
    /// Gets an instance, for {x:Static}.
    /// </summary>
    public static CultureNumberConverter Instance { get; } = new CultureNumberConverter();

    /// <inheritdoc/>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is IFormattable number ? number.ToString("N2", culture) : value;
    }

    /// <inheritdoc/>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
