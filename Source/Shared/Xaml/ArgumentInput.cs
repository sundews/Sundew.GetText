// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgumentInput.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;

/// <summary>
/// The values a usage gives its translation: on WinUI read from the attached <c>sgt:Localizations</c> properties, on WPF and Avalonia from
/// the extension's own constants and the values of its MultiBinding. Free of any UI framework, so the rules that turn them into arguments
/// can be tested without a UI thread.
/// </summary>
internal sealed class ArgumentInput
{
    /// <summary>The number of attached ArgumentN properties.</summary>
    public const int ArgumentCount = 10;

    /// <summary>
    /// Initializes a new instance of the <see cref="ArgumentInput"/> class.
    /// </summary>
    /// <param name="value">The Value (Localizations.Value on WinUI).</param>
    /// <param name="hasValue">Whether the Value is set.</param>
    /// <param name="arguments">The arguments by index (Localizations.Argument0 to Argument9 on WinUI).</param>
    /// <param name="count">The Count (Localizations.Count on WinUI).</param>
    /// <param name="hasCount">Whether the Count is set.</param>
    /// <param name="named">The element form arguments, by name, in document order.</param>
    /// <param name="elementName">The x:Name of the element, or <see langword="null"/>.</param>
    public ArgumentInput(object? value, bool hasValue, object?[] arguments, object? count, bool hasCount, IReadOnlyList<KeyValuePair<string, object?>> named, string? elementName)
    {
        this.Value = value;
        this.HasValue = hasValue;
        this.Arguments = arguments;
        this.Count = count;
        this.HasCount = hasCount;
        this.Named = named;
        this.ElementName = elementName;
    }

    /// <summary>
    /// Gets the input of a translation without an element: nothing set.
    /// </summary>
    public static ArgumentInput Empty { get; } = new ArgumentInput(null, false, new object?[ArgumentCount], null, false, Array.Empty<KeyValuePair<string, object?>>(), null);

    /// <summary>Gets the Value (Localizations.Value on WinUI).</summary>
    public object? Value { get; }

    /// <summary>Gets a value indicating whether the Value is set.</summary>
    public bool HasValue { get; }

    /// <summary>Gets the arguments by index (Localizations.Argument0 to Argument9 on WinUI).</summary>
    public object?[] Arguments { get; }

    /// <summary>Gets the Count (Localizations.Count on WinUI).</summary>
    public object? Count { get; }

    /// <summary>Gets a value indicating whether the Count is set.</summary>
    public bool HasCount { get; }

    /// <summary>Gets the element form arguments (<c>&lt;sgt:Arg Placeholder="..." Value="..."/&gt;</c>), by name, in document order.</summary>
    public IReadOnlyList<KeyValuePair<string, object?>> Named { get; }

    /// <summary>Gets the x:Name of the element, or <see langword="null"/>.</summary>
    public string? ElementName { get; }

    /// <summary>
    /// Creates the same input with another Value, such as the Value converted by the extension's Converter.
    /// </summary>
    /// <param name="value">The Value.</param>
    /// <returns>The input.</returns>
    public ArgumentInput WithValue(object? value)
    {
        return new ArgumentInput(value, this.HasValue, this.Arguments, this.Count, this.HasCount, this.Named, this.ElementName);
    }
}
