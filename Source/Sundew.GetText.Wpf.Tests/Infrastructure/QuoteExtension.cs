// --------------------------------------------------------------------------------------------------------------------
// <copyright file="QuoteExtension.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests.Infrastructure;

using System;
using System.Windows.Markup;

/// <summary>
/// A markup extension of another package, whose constructor takes a string.
/// </summary>
public sealed class QuoteExtension : MarkupExtension
{
    private readonly string text;

    public QuoteExtension(string text)
    {
        this.text = text;
    }

    /// <inheritdoc/>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return "'" + this.text + "'";
    }
}
