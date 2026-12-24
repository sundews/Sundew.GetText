// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlUsage.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Model;

using Sundew.GetText.Generator.Model;
using Sundew.GetText.Xaml.Generator.Xaml;

/// <summary>
/// A markup extension that may be {sgt:Localize}, {sgt:Plural} or a library's {l:Localize} or {l:Plural}; which one is decided against the
/// project facts.
/// </summary>
/// <param name="Line">The 1-based line.</param>
/// <param name="Column">The 1-based column.</param>
/// <param name="Extension">The extension's XAML type, as written.</param>
/// <param name="Context">Where the usage sits.</param>
/// <param name="Property">The property it sets, for messages.</param>
/// <param name="Text">Text (the msgid), or <see langword="null"/>.</param>
/// <param name="PluralText">PluralText, or <see langword="null"/>.</param>
/// <param name="TextContext">Context (the msgctxt), or <see langword="null"/>.</param>
/// <param name="Domain">Domain, or <see langword="null"/>.</param>
/// <param name="Count">Count, or <see langword="null"/>.</param>
/// <param name="Value">Value, or <see langword="null"/>.</param>
/// <param name="Arguments">The arguments.</param>
/// <param name="Error">Why the usage could not be read, or <see langword="null"/>.</param>
internal sealed record XamlUsage(
    int Line,
    int Column,
    XamlTypeName Extension,
    XamlUsageContext Context,
    string Property,
    string? Text,
    string? PluralText,
    string? TextContext,
    string? Domain,
    XamlValue? Count,
    XamlValue? Value,
    EquatableArray<XamlArgument> Arguments,
    string? Error)
{
    /// <summary>
    /// Gets the property the usage sets, or <see langword="null"/> when there is none that could be unbindable, such as for a resource, the
    /// Source of a binding, or a value of another {sgt:Localize}.
    /// </summary>
    public XamlTarget? Target { get; init; }

    /// <summary>
    /// Gets a value indicating whether the usage is the Source of a compiled binding that names a path but no DataType, which Avalonia
    /// cannot compile.
    /// </summary>
    public bool IsSourceWithPathWithoutDataType { get; init; }

    /// <summary>
    /// Gets the Mode of the binding the usage is the Source of when that mode writes back (<c>TwoWay</c>, <c>OneWayToSource</c>) and is
    /// written after Source, which the extension cannot make one way, else <see langword="null"/>.
    /// </summary>
    public string? WritingSourceMode { get; init; }

    /// <summary>
    /// Gets the NullText of a plural (the text shown while its count is not set, null or not a whole number), or <see langword="null"/>.
    /// </summary>
    public string? NullText { get; init; }

    /// <summary>
    /// Gets the Converter of {sgt:Localize}, which maps its Value to the text to translate, or <see langword="null"/>.
    /// </summary>
    public XamlValue? Converter { get; init; }

    /// <summary>
    /// Gets the ConverterParameter of {sgt:Localize}, or <see langword="null"/>.
    /// </summary>
    public XamlValue? ConverterParameter { get; init; }
}
