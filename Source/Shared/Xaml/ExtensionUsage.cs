// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtensionUsage.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Collections.Generic;
using System.Diagnostics;

/// <summary>
/// What one {sgt:Localize} or {sgt:Plural} was given in XAML, on WPF and Avalonia.
/// </summary>
/// <param name="Extension">The extension; WPF returns it for template content, so that it provides it again per instance.</param>
/// <param name="Text">The msgid, or <see langword="null"/>.</param>
/// <param name="PluralText">The msgid_plural of a plural, else <see langword="null"/>.</param>
/// <param name="IsPlural">Whether the extension is a plural.</param>
/// <param name="Context">The context, or <see langword="null"/>.</param>
/// <param name="Domain">The Domain set in XAML, or <see langword="null"/>.</param>
/// <param name="AssemblyDomain">The domain of a library's generated extension, or <see langword="null"/>.</param>
/// <param name="Value">The Value, or <see langword="null"/>.</param>
/// <param name="Count">The Count of a plural, or <see langword="null"/>; <see cref="HasCount"/> tells whether it is set.</param>
/// <param name="Positional">The positional arguments, in constructor order.</param>
/// <param name="Properties">The ArgumentN, by N; <see langword="null"/> where not set.</param>
/// <param name="Content">The content arguments.</param>
/// <param name="NullText">The NullText of a plural, or <see langword="null"/>.</param>
internal sealed record ExtensionUsage(
    object Extension,
    string? Text,
    string? PluralText,
    bool IsPlural,
    string? Context,
    string? Domain,
    string? AssemblyDomain,
    object? Value,
    object? Count,
    IReadOnlyList<object?> Positional,
    IReadOnlyList<object?> Properties,
    IReadOnlyList<object?> Content,
    string? NullText = null)
{
    /// <summary>
    /// Gets the Converter of the Value with its ConverterParameter, or <see langword="null"/>.
    /// </summary>
    public XamlValueConversion? Conversion { get; init; }

    /// <summary>
    /// Gets a value indicating whether a ConverterParameter is set, which is ignored without a Converter.
    /// </summary>
    public bool HasConverterParameter { get; init; }

    /// <summary>
    /// Gets a value indicating whether the Count of a plural is set, also to a constant null, which is a count that is not known yet. A plural
    /// without one is a mistake (SGT3011).
    /// </summary>
    public bool HasCount { get; init; }

    /// <summary>
    /// Traces a Converter that is never called, because there is no Value (SGT3020), and a ConverterParameter that is ignored, because there
    /// is no Converter (SGT3021).
    /// </summary>
    public void TraceUnusedConversion()
    {
        if (this.Conversion != null && this.Value is null)
        {
            Trace.TraceWarning($"Sundew.GetText: {this} has a Converter but no Value, so the converter is not used (SGT3020).");
        }

        if (this.Conversion is null && this.HasConverterParameter)
        {
            Trace.TraceWarning($"Sundew.GetText: {this} has a ConverterParameter but no Converter, so it is ignored (SGT3021).");
        }
    }

    /// <summary>
    /// Returns a description for traces.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return (this.IsPlural ? "{sgt:Plural '" + this.Text + "', '" + this.PluralText + "'" : "{sgt:Localize '" + this.Text + "'")
            + (this.Context is null ? string.Empty : ", Context=" + this.Context)
            + (this.Conversion is null ? string.Empty : ", Converter=" + this.Conversion) + "}";
    }
}
