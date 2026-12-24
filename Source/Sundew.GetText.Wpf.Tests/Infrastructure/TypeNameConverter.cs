// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TypeNameConverter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests.Infrastructure;

using System;
using System.Globalization;
using System.Windows.Data;

/// <summary>
/// Returns the name of the type of its value, so a test sees what a converter gets.
/// </summary>
public sealed class TypeNameConverter : IValueConverter
{
    /// <summary>
    /// Gets the converter.
    /// </summary>
    public static TypeNameConverter Instance { get; } = new();

    /// <inheritdoc/>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value?.GetType().Name;
    }

    /// <inheritdoc/>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
