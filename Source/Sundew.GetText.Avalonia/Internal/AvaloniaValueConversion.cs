// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AvaloniaValueConversion.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data;
using Avalonia.Data.Converters;

/// <summary>
/// The Converter of a {sgt:Localize} on Avalonia: an <see cref="IValueConverter"/>, called with <c>targetType</c> object, because its result
/// is the text to translate, not the target's value. NativeAOT safe: nothing is reflected.
/// </summary>
internal sealed class AvaloniaValueConversion : XamlValueConversion
{
    private readonly IValueConverter converter;

    private AvaloniaValueConversion(IValueConverter converter, object? parameter)
        : base(converter, parameter)
    {
        this.converter = converter;
    }

    /// <summary>
    /// Creates the conversion of a converter.
    /// </summary>
    /// <param name="converter">The converter, or <see langword="null"/>.</param>
    /// <param name="parameter">The ConverterParameter, or <see langword="null"/>.</param>
    /// <returns>The conversion, or <see langword="null"/> without a converter.</returns>
    public static XamlValueConversion? Create(IValueConverter? converter, object? parameter)
    {
        return converter is null ? null : new AvaloniaValueConversion(converter, parameter);
    }

    /// <inheritdoc/>
    public override object? Convert(object? value, CultureInfo culture, out Exception? error)
    {
        error = null;
        return Unwrap(this.converter.Convert(value, typeof(object), this.Parameter, culture), ref error);
    }

    private static object? Unwrap(object? result, ref Exception? error)
    {
        if (result is BindingNotification notification)
        {
            error ??= notification.Error;
            return notification.HasValue ? Unwrap(notification.Value, ref error) : null;
        }

        return result == AvaloniaProperty.UnsetValue || result == BindingOperations.DoNothing ? null : result;
    }
}
