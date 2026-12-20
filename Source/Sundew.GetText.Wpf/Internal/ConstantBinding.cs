// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConstantBinding.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Windows.Data;

/// <summary>
/// A constant written in XAML for a property WPF types as <see cref="BindingBase"/>, such as <c>Argument0=Carol</c>: a OneTime binding to the
/// value, so it also works where WPF applies it as a binding, which the extensions read as a constant.
/// </summary>
internal sealed class ConstantBinding : Binding
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ConstantBinding"/> class.
    /// </summary>
    /// <param name="value">The value.</param>
    public ConstantBinding(object value)
    {
        this.Source = value;
        this.Mode = BindingMode.OneTime;
        this.Value = value;
    }

    /// <summary>
    /// Gets the value.
    /// </summary>
    public object Value { get; }
}
