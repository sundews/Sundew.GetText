// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlArgumentLayout.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;

/// <summary>
/// Where the values of a translation come from: each argument, Value and Count is either a child of the MultiBinding (by its index in the
/// converter's values) or a constant written in XAML.
/// </summary>
internal sealed class XamlArgumentLayout
{
    private static readonly KeyValuePair<string, object?>[] NoNamedArguments = Array.Empty<KeyValuePair<string, object?>>();
    private readonly XamlValueSource[] arguments;
    private readonly XamlValueSource? value;
    private readonly XamlValueSource? count;

    /// <summary>
    /// Initializes a new instance of the <see cref="XamlArgumentLayout"/> class.
    /// </summary>
    /// <param name="arguments">The source of each argument, by argument index.</param>
    /// <param name="value">The source of Value, or <see langword="null"/>.</param>
    /// <param name="count">The source of the count of a plural (a bound or constant Count, or the only argument of a plural without one), or <see langword="null"/>.</param>
    public XamlArgumentLayout(XamlValueSource[] arguments, XamlValueSource? value, XamlValueSource? count)
    {
        this.arguments = arguments;
        this.value = value;
        this.count = count;
    }

    /// <summary>
    /// Creates the input of a translation.
    /// </summary>
    /// <param name="readChild">Reads a child of the MultiBinding by its index in the converter's values.</param>
    /// <returns>The input.</returns>
    public ArgumentInput CreateInput(Func<int, object?> readChild)
    {
        // At least as many slots as WinUI passes, so a numbered plural whose arguments are not set is formatted with its count, as there.
        var values = new object?[Math.Max(ArgumentInput.ArgumentCount, this.arguments.Length)];
        for (var index = 0; index < this.arguments.Length; index++)
        {
            values[index] = this.arguments[index].Read(readChild);
        }

        return new ArgumentInput(this.value?.Read(readChild), this.value != null, values, this.count?.Read(readChild), this.count != null, NoNamedArguments, null);
    }
}
