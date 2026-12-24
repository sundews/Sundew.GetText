// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgumentNameConverter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Globalization;
using System.Windows.Data;

/// <summary>
/// The converter of the marker <see cref="MultiBinding"/> an <see cref="ArgExtension"/> provides, so a named argument fits where WPF takes
/// only bindings (the Arguments content, ArgumentN). The extensions unwrap it; used as a binding on its own, it passes its value through.
/// </summary>
internal sealed class ArgumentNameConverter : IMultiValueConverter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ArgumentNameConverter"/> class.
    /// </summary>
    /// <param name="name">The argument name.</param>
    /// <param name="constant">The value when the argument is a constant.</param>
    /// <param name="translation">The converter of a nested translation, whose children the marker then has.</param>
    public ArgumentNameConverter(string name, object? constant, LocalizationConverter? translation)
    {
        this.Name = name;
        this.Constant = constant;
        this.Translation = translation;
    }

    /// <summary>
    /// Gets the argument name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the value when the argument is a constant (the marker then has no binding), else <see langword="null"/>.
    /// </summary>
    public object? Constant { get; }

    /// <summary>
    /// Gets the converter of the nested translation that is the argument (the marker then has the children of its MultiBinding, because WPF
    /// does not take a MultiBinding as a child), else <see langword="null"/>.
    /// </summary>
    public LocalizationConverter? Translation { get; }

    /// <inheritdoc/>
    public object? Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (this.Translation != null)
        {
            return this.Translation.Convert(values, targetType, parameter, culture);
        }

        return values.Length == 0 ? this.Constant : values[0];
    }

    /// <inheritdoc/>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException("A named XAML argument is one way.");
    }
}
