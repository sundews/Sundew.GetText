// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlValueConversion.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Globalization;
using System.Runtime.CompilerServices;

/// <summary>
/// The Converter and ConverterParameter of a {sgt:Localize}: maps its Value to the text to translate, such as a <see cref="LocalizableText"/>.
/// Free of any UI framework; each platform calls its own IValueConverter.
/// </summary>
internal abstract class XamlValueConversion : IEquatable<XamlValueConversion>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="XamlValueConversion"/> class.
    /// </summary>
    /// <param name="converter">The converter.</param>
    /// <param name="parameter">The ConverterParameter, or <see langword="null"/>.</param>
    protected XamlValueConversion(object converter, object? parameter)
    {
        this.Converter = converter;
        this.Parameter = parameter;
    }

    /// <summary>
    /// Gets the converter.
    /// </summary>
    public object Converter { get; }

    /// <summary>
    /// Gets the ConverterParameter, or <see langword="null"/>.
    /// </summary>
    public object? Parameter { get; }

    /// <summary>
    /// Converts a value with a culture.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="culture">The culture of the language.</param>
    /// <param name="error">The error the converter returned, or <see langword="null"/>. Only Avalonia has converters that return one (a
    /// BindingNotification); on WPF and WinUI a converter throws.</param>
    /// <returns>The converted value; the platform's "no value" results (UnsetValue, DoNothing) are <see langword="null"/>.</returns>
    public abstract object? Convert(object? value, CultureInfo culture, out Exception? error);

    /// <summary>
    /// Determines whether another conversion has the same converter (by reference) and an equal parameter.
    /// </summary>
    /// <param name="other">The other conversion.</param>
    /// <returns><see langword="true"/> when they convert the same way.</returns>
    public bool Equals(XamlValueConversion? other)
    {
        return other != null && ReferenceEquals(this.Converter, other.Converter) && Equals(this.Parameter, other.Parameter);
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return this.Equals(obj as XamlValueConversion);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return HashCode.Combine(RuntimeHelpers.GetHashCode(this.Converter), this.Parameter);
    }

    /// <summary>
    /// Returns a description for traces.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return this.Converter.GetType().Name + (this.Parameter is null ? string.Empty : ", ConverterParameter=" + this.Parameter);
    }
}
