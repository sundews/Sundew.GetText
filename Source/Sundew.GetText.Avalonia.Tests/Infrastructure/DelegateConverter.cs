// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DelegateConverter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

using System;
using System.Globalization;
using global::Avalonia.Data.Converters;

/// <summary>
/// Converts with a function, so that a test decides what the converter returns or throws.
/// </summary>
public sealed class DelegateConverter : IValueConverter
{
    private readonly Func<object?, object?> convert;

    /// <summary>
    /// Initializes a new instance of the <see cref="DelegateConverter"/> class.
    /// </summary>
    /// <param name="convert">Converts a value.</param>
    public DelegateConverter(Func<object?, object?> convert)
    {
        this.convert = convert;
    }

    /// <inheritdoc/>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return this.convert(value);
    }

    /// <inheritdoc/>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
