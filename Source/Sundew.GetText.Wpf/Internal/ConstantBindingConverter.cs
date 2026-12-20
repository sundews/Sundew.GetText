// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConstantBindingConverter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.ComponentModel;
using System.Globalization;

/// <summary>
/// Turns a text written in XAML for a property WPF types as <c>BindingBase</c> (<c>Value</c>, <c>ArgumentN</c>) into a
/// <see cref="ConstantBinding"/>: WPF hands a binding to a markup extension only through such a property, and without a converter it rejects
/// a literal.
/// </summary>
internal sealed class ConstantBindingConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
    {
        return sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
    }

    /// <inheritdoc/>
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        return value is string text ? new ConstantBinding(text) : base.ConvertFrom(context, culture, value);
    }
}
