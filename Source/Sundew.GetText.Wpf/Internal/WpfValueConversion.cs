// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WpfValueConversion.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

/// <summary>
/// The Converter of a {sgt:Localize} on WPF: a <see cref="IValueConverter"/>, called with <c>targetType</c> object, because its result is
/// the text to translate, not the target's value.
/// </summary>
internal sealed class WpfValueConversion : XamlValueConversion
{
    private readonly IValueConverter converter;

    private WpfValueConversion(IValueConverter converter, object? parameter)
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
        return converter is null ? null : new WpfValueConversion(converter, parameter);
    }

    /// <inheritdoc/>
    public override object? Convert(object? value, CultureInfo culture, out Exception? error)
    {
        error = null;
        var result = this.converter.Convert(value, typeof(object), this.Parameter, culture);
        return result == DependencyProperty.UnsetValue || result == Binding.DoNothing ? null : result;
    }
}
