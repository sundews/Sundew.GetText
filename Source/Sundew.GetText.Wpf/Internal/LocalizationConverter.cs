// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationConverter.cs" company="Sundews">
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
/// Translates a usage with bound values: the converter of the MultiBinding whose first child is the <see cref="LocalizationSignal"/> and
/// whose other children are the bound Value, Count and arguments.
/// </summary>
internal sealed class LocalizationConverter : IMultiValueConverter
{
    private readonly LocalizationRequest request;
    private readonly LocalizationManager manager;
    private readonly ArgumentNameEntry entry;
    private readonly XamlArgumentLayout layout;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizationConverter"/> class.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="manager">The manager.</param>
    /// <param name="entry">The argument names.</param>
    /// <param name="layout">Where each value comes from.</param>
    public LocalizationConverter(LocalizationRequest request, LocalizationManager manager, ArgumentNameEntry entry, XamlArgumentLayout layout)
    {
        this.request = request;
        this.manager = manager;
        this.entry = entry;
        this.layout = layout;
    }

    /// <inheritdoc/>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        return this.request.Translate(this.manager, this.layout.CreateInput(index => index < values.Length ? Read(values[index]) : null), this.entry);
    }

    /// <inheritdoc/>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException("A translation is one way.");
    }

    private static object? Read(object? value)
    {
        // A value WPF has not resolved yet (no DataContext) is translated as null, like an unset value on WinUI.
        return value == DependencyProperty.UnsetValue || value == Binding.DoNothing ? null : value;
    }
}
