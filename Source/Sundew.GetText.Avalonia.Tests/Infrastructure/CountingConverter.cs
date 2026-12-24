// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CountingConverter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

using System;
using System.Globalization;
using global::Avalonia.Data.Converters;

/// <summary>
/// Counts its calls, so a test sees how often a usage translated: returns the progress of a <see cref="LiveJob"/>, else the value.
/// </summary>
public sealed class CountingConverter : IValueConverter
{
    /// <summary>
    /// Gets the number of calls.
    /// </summary>
    public int Calls { get; private set; }

    /// <summary>
    /// Starts counting again from zero.
    /// </summary>
    public void Reset()
    {
        this.Calls = 0;
    }

    /// <inheritdoc/>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        this.Calls++;
        return value is LiveJob job ? job.Progress : value;
    }

    /// <inheritdoc/>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
