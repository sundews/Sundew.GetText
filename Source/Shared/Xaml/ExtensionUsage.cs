// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtensionUsage.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Collections.Generic;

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
/// <param name="Count">The Count of a plural, or <see langword="null"/>.</param>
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
    /// Returns a description for traces.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return (this.IsPlural ? "{sgt:Plural '" + this.Text + "', '" + this.PluralText + "'" : "{sgt:Localize '" + this.Text + "'")
            + (this.Context is null ? string.Empty : ", Context=" + this.Context) + "}";
    }
}
