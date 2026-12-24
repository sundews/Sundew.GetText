// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgExtension.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;
using Sundew.GetText.Internal;

/// <summary>
/// {sgt:Arg}: an argument with a name of its own, for a value whose binding path does not end in the name of its hole, as in
/// <c>{sgt:Localize '{}{Who} signed in', {sgt:Arg Who, {Binding}}}</c>.
/// </summary>
public sealed class ArgExtension : MarkupExtension
{
    // No MarkupExtensionReturnType: the result depends on the target. The Visual Studio XAML editor reports object as an error in the
    // content of sgt:Localize and sgt:Plural, and BindingBase as one on a property such as TextBlock.Text.

    /// <summary>
    /// Initializes a new instance of the <see cref="ArgExtension"/> class.
    /// </summary>
    public ArgExtension()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ArgExtension"/> class.
    /// </summary>
    /// <param name="placeholder">The name of the placeholder the argument fills, such as <c>Who</c> for <c>{Who}</c>.</param>
    /// <param name="value">The value: a binding or a constant.</param>
    public ArgExtension(string placeholder, object? value)
    {
        this.Placeholder = placeholder;
        this.Value = value switch
        {
            BindingBase binding => binding,
            TemplateBindingExpression expression => WpfLocalization.CreateTemplatedParentBinding(expression.TemplateBindingExtension),
            _ => WpfLocalization.GetPositionalBinding(value) ?? new ConstantBinding(value!),
        };
    }

    /// <summary>
    /// Gets or sets the name of the placeholder the argument fills, such as <c>Who</c> for <c>{Who}</c>.
    /// </summary>
    [ConstructorArgument("placeholder")]
    public string? Placeholder { get; set; }

    /// <summary>
    /// Gets or sets the value: a binding or a constant.
    /// </summary>
    [TypeConverter(typeof(ConstantBindingConverter))]
    public BindingBase? Value { get; set; }

    /// <inheritdoc/>
    public override object? ProvideValue(IServiceProvider serviceProvider)
    {
        // A marker MultiBinding fits where WPF takes only bindings (the Arguments content, ArgumentN); the extensions unwrap it.
        var constant = this.Value as ConstantBinding;
        var nested = this.Value as MultiBinding;
        var translation = nested?.Converter as LocalizationConverter;
        var name = (this.Placeholder ?? string.Empty).Trim();
        var marker = new MultiBinding { Mode = BindingMode.OneWay, Converter = new ArgumentNameConverter(name, constant?.Value, translation) };
        if (translation != null)
        {
            // WPF does not take a MultiBinding as a child, so the marker gets the children of the nested translation.
            foreach (var child in nested!.Bindings)
            {
                marker.Bindings.Add(child);
            }
        }
        else if (this.Value != null && constant is null)
        {
            WpfLocalization.ThrowIfItCannotBeAChild(this.Value, $"{{sgt:Arg {name}}}");
            marker.Bindings.Add(this.Value);
        }

        var target = serviceProvider?.GetService(typeof(IProvideValueTarget)) as IProvideValueTarget;
        if (target?.TargetObject is DependencyObject && target.TargetProperty is DependencyProperty)
        {
            // Not in an extension: the value itself.
            return marker.Bindings.Count == 0 ? constant?.Value : marker.ProvideValue(serviceProvider!);
        }

        return marker;
    }
}
