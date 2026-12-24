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
using System.Windows;
using System.Windows.Data;

/// <summary>
/// Translates a usage with bound values: the converter of the MultiBinding whose first child is the <see cref="LocalizationSignal"/> and
/// whose other children are the bound Value, Count and arguments; a usage that may show a live text ends with its element and the element's
/// <see cref="LiveTextSignal.VersionProperty"/>, so the live texts it shows are followed on that element.
/// </summary>
/// <remarks>
/// WPF does not take a MultiBinding as the child of another one. The children of a nested translation are therefore children of the outer
/// MultiBinding, and the outer converter lets the nested converter translate them, before it translates its own text.
/// </remarks>
internal sealed class LocalizationConverter : IMultiValueConverter
{
    private readonly LocalizationRequest request;
    private readonly LocalizationManager manager;
    private readonly ArgumentNameEntry entry;
    private readonly XamlArgumentLayout layout;
    private readonly IReadOnlyDictionary<int, LocalizationConverter>? nested;
    private readonly int followIndex;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizationConverter"/> class.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="manager">The manager.</param>
    /// <param name="entry">The argument names.</param>
    /// <param name="layout">Where each value comes from.</param>
    /// <param name="nested">The nested translations, by the index of their first child in the converter's values, or <see langword="null"/>.</param>
    /// <param name="hasBoundValues">Whether the usage, or a translation nested in it, has a bound value.</param>
    /// <param name="followIndex">The index of the element in the converter's values (its signal follows it), or -1 when the usage shows no live text.</param>
    public LocalizationConverter(LocalizationRequest request, LocalizationManager manager, ArgumentNameEntry entry, XamlArgumentLayout layout, IReadOnlyDictionary<int, LocalizationConverter>? nested, bool hasBoundValues, int followIndex)
    {
        this.request = request;
        this.manager = manager;
        this.entry = entry;
        this.layout = layout;
        this.nested = nested;
        this.HasBoundValues = hasBoundValues;
        this.followIndex = followIndex;
    }

    /// <summary>
    /// Gets a value indicating whether the usage, or a translation nested in it, has a bound value.
    /// </summary>
    public bool HasBoundValues { get; }

    /// <inheritdoc/>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        return this.Translate(values, 0);
    }

    /// <inheritdoc/>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException("A translation is one way.");
    }

    /// <summary>
    /// Translates once, with the constants and without the bound values.
    /// </summary>
    /// <returns>The translation.</returns>
    public string TranslateOnce()
    {
        return this.Translate(Array.Empty<object>(), 0);
    }

    /// <summary>
    /// Creates the live translation with the constants and without the bound values, for a Binding's Source.
    /// </summary>
    /// <param name="uiThread">The UI thread to raise changes on.</param>
    /// <returns>The live translation.</returns>
    public ConstantTranslation CreateConstantTranslation(IUiThread uiThread)
    {
        // A nested translation is created first, so it is told of a language change before the outer one reads its text.
        var input = this.layout.CreateInput(index => this.GetNested(index)?.CreateConstantTranslation(uiThread), index => this.GetNested(index) != null);
        return new ConstantTranslation(this.request, this.manager, input, this.entry, uiThread);
    }

    private static object? Read(object? value)
    {
        // A value WPF has not resolved yet (no DataContext) is translated as null, like an unset value on WinUI.
        return IsResolved(value) ? value : null;
    }

    private static bool IsResolved(object? value)
    {
        return value != DependencyProperty.UnsetValue && value != Binding.DoNothing;
    }

    private LocalizationConverter? GetNested(int index)
    {
        return this.nested != null && this.nested.TryGetValue(index, out var translation) ? translation : null;
    }

    private string Translate(object[] values, int start)
    {
        var input = this.layout.CreateInput(
            index => this.GetNested(index) is { } translation ? translation.Translate(values, start + index) : start + index < values.Length ? Read(values[start + index]) : null,
            index => this.GetNested(index) != null || (start + index < values.Length && IsResolved(values[start + index])));
        if (this.followIndex < 0 || start + this.followIndex >= values.Length || values[start + this.followIndex] is not DependencyObject element)
        {
            return this.request.Translate(this.manager, input, this.entry);
        }

        // Be lenient: a live text the usage shows is shown as its text and followed on this element, which replaces what it followed before.
        var shown = new LiveTextCollector(this.manager);
        var translation = this.request.Translate(this.manager, input, this.entry, shown);
        LiveTextSignal.Follow(element, this, shown);
        return translation;
    }
}
