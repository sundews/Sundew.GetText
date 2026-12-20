// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CountBindingConverter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.ComponentModel;
using System.Globalization;

/// <summary>
/// Turns the text written for <c>Count</c> of a plural into a <see cref="ConstantBinding"/>: a name (<c>Count=Total</c>) into a
/// <see cref="CountName"/>, an integer into the count, anything else into the text.
/// </summary>
internal sealed class CountBindingConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
    {
        return sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
    }

    /// <inheritdoc/>
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        if (value is not string text)
        {
            return base.ConvertFrom(context, culture, value);
        }

        text = text.Trim();
        if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var count))
        {
            return new ConstantBinding(count);
        }

        return BindingPathName.IsIdentifier(text) ? new ConstantBinding(new CountName(text)) : new ConstantBinding(text);
    }
}
