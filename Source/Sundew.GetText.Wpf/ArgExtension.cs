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
[MarkupExtensionReturnType(typeof(object))]
public sealed class ArgExtension : MarkupExtension
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ArgExtension"/> class.
    /// </summary>
    public ArgExtension()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ArgExtension"/> class.
    /// </summary>
    /// <param name="name">The name of the hole the argument fills.</param>
    /// <param name="value">The value: a binding or a constant.</param>
    public ArgExtension(string name, object? value)
    {
        this.Name = name;
        this.Value = value as BindingBase ?? new ConstantBinding(value!);
    }

    /// <summary>
    /// Gets or sets the name of the hole the argument fills.
    /// </summary>
    [ConstructorArgument("name")]
    public string? Name { get; set; }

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
        var marker = new MultiBinding { Mode = BindingMode.OneWay, Converter = new ArgumentNameConverter(this.Name ?? string.Empty, constant?.Value) };
        if (this.Value != null && constant is null)
        {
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
