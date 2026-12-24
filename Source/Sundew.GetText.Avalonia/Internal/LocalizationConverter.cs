// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationConverter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Data;
using Avalonia.Data.Converters;

/// <summary>
/// Translates a usage with bound values: the converter of the MultiBinding whose first child is the <see cref="LocalizationSignal"/> and
/// whose other children are the bound Value, Count and arguments; a usage that may show a live text ends with its element and the element's
/// <see cref="LiveTextSignal.VersionProperty"/>, so the live texts it shows are followed on that element.
/// </summary>
internal sealed class LocalizationConverter : IMultiValueConverter
{
    private readonly LocalizationRequest request;
    private readonly LocalizationManager manager;
    private readonly ArgumentNameEntry entry;
    private readonly XamlArgumentLayout layout;
    private readonly int followIndex;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizationConverter"/> class.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="manager">The manager.</param>
    /// <param name="entry">The argument names.</param>
    /// <param name="layout">Where each value comes from.</param>
    /// <param name="followIndex">The index of the element in the converter's values (its signal follows it), or -1 when the usage shows no live text.</param>
    public LocalizationConverter(LocalizationRequest request, LocalizationManager manager, ArgumentNameEntry entry, XamlArgumentLayout layout, int followIndex)
    {
        this.request = request;
        this.manager = manager;
        this.entry = entry;
        this.layout = layout;
        this.followIndex = followIndex;
    }

    /// <inheritdoc/>
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        var input = this.layout.CreateInput(index => index < values.Count ? Read(values[index]) : null, index => index < values.Count && IsResolved(values[index]));
        if (this.followIndex < 0 || this.followIndex >= values.Count || Read(values[this.followIndex]) is not AvaloniaObject element)
        {
            return this.request.Translate(this.manager, input, this.entry);
        }

        // Be lenient: a live text the usage shows is shown as its text and followed on this element, which replaces what it followed before.
        var shown = new LiveTextCollector(this.manager);
        var translation = this.request.Translate(this.manager, input, this.entry, shown);
        LiveTextSignal.Follow(element, this, shown);
        return translation;
    }

    private static object? Read(object? value)
    {
        // A value Avalonia has not resolved yet (no DataContext) or could not read is translated as null, like an unset value on WinUI.
        if (value is BindingNotification notification)
        {
            return notification.HasValue ? Read(notification.Value) : null;
        }

        return value == AvaloniaProperty.UnsetValue || value == BindingOperations.DoNothing ? null : value;
    }

    private static bool IsResolved(object? value)
    {
        if (value is BindingNotification notification)
        {
            return notification.HasValue && IsResolved(notification.Value);
        }

        return value != AvaloniaProperty.UnsetValue && value != BindingOperations.DoNothing;
    }
}
