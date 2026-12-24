// --------------------------------------------------------------------------------------------------------------------
// <copyright file="JobProgressConverter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

using System;
using System.Globalization;
using global::Avalonia.Data.Converters;

/// <summary>
/// Returns the progress of a <see cref="LiveJob"/>: a live text owned by the bound job.
/// </summary>
public sealed class JobProgressConverter : IValueConverter
{
    /// <summary>
    /// Gets the instance.
    /// </summary>
    public static JobProgressConverter Instance { get; } = new JobProgressConverter();

    /// <inheritdoc/>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is LiveJob job ? job.Progress : null;
    }

    /// <inheritdoc/>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
