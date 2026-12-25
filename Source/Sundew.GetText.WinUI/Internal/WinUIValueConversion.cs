// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WinUIValueConversion.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

/// <summary>
/// The Converter of a {sgt:Localize} on WinUI: an <see cref="IValueConverter"/>, called with <c>targetType</c> object, because its result is
/// the text to translate, and with the name of the culture as its language.
/// </summary>
internal sealed class WinUIValueConversion : XamlValueConversion
{
    private readonly IValueConverter converter;

    private WinUIValueConversion(IValueConverter converter, object? parameter)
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
        return converter is null ? null : new WinUIValueConversion(converter, parameter);
    }

    /// <inheritdoc/>
    public override object? Convert(object? value, CultureInfo culture, out Exception? error)
    {
        error = null;
        var result = this.converter.Convert(value!, typeof(object), this.Parameter!, culture.Name);
        return ReferenceEquals(result, DependencyProperty.UnsetValue) ? null : result;
    }
}
