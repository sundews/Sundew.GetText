// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Arg.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using Microsoft.UI.Xaml;
using Sundew.GetText.Internal;

/// <summary>
/// A named argument in element form, the escape hatch for a value whose binding path gives no clear name and for XAML the generator does
/// not see (XamlReader.Load, a library built without the generator):
/// <c>&lt;sgt:Localizations.Arguments&gt;&lt;sgt:Arg Placeholder="Done" Value="{x:Bind ViewModel.Done, Mode=OneWay}"/&gt;&lt;/sgt:Localizations.Arguments&gt;</c>.
/// </summary>
/// <remarks>A dependency object, so <c>{x:Bind}</c> and <c>{Binding}</c> can target <see cref="Value"/>; it learns its element when it is added to the element's <see cref="ArgCollection"/>.</remarks>
public sealed partial class Arg : DependencyObject
{
    /// <summary>Identifies the <see cref="Placeholder"/> dependency property.</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(Arg),
        new PropertyMetadata(null, OnChanged));

    /// <summary>Identifies the <see cref="Value"/> dependency property.</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(object),
        typeof(Arg),
        new PropertyMetadata(null, OnChanged));

    private WeakReference<DependencyObject>? owner;

    /// <summary>
    /// Gets or sets the name of the placeholder the argument fills, as written in the text (<c>{Done}</c> is <c>Done</c>; names match case-sensitively).
    /// </summary>
    /// <remarks>
    /// It is not called Name, because XAML Hot Reload takes a Name for an x:Name, and then stops for a file in which two arguments, or an
    /// argument and an element, have the same one.
    /// </remarks>
    public string? Placeholder
    {
        get => (string?)this.GetValue(PlaceholderProperty);
        set => this.SetValue(PlaceholderProperty, value);
    }

    /// <summary>
    /// Gets or sets the argument's value.
    /// </summary>
    public object? Value
    {
        get => this.GetValue(ValueProperty);
        set => this.SetValue(ValueProperty, value);
    }

    /// <summary>
    /// Gets or sets the element whose translations use the argument; held weakly.
    /// </summary>
    internal DependencyObject? Owner
    {
        get => this.owner != null && this.owner.TryGetTarget(out var element) ? element : null;
        set => this.owner = value is null ? null : new WeakReference<DependencyObject>(value);
    }

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (((Arg)d).Owner is { } element)
        {
            LocalizationTargets.Refresh(element);
        }
    }
}
