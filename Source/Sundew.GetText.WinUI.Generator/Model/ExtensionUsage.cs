// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtensionUsage.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Model;

/// <summary>
/// A markup extension from a <c>using:</c> or <c>clr-namespace:</c> XML namespace in a XAML file; whether it is {sgt:Localize} or {sgt:Plural}
/// is resolved later against the compilation.
/// </summary>
/// <param name="Line">The 1-based line.</param>
/// <param name="Column">The 1-based column.</param>
/// <param name="Kind">The usage kind.</param>
/// <param name="Extension">The extension's XAML type, as written.</param>
/// <param name="Element">The element type: the element of an attribute, the parent element of an object element.</param>
/// <param name="Owner">The owner of an attached attribute or property element, or of a Setter's property; otherwise <see langword="null"/>.</param>
/// <param name="PropertyName">The property: the attribute, attached or property element name; empty for content.</param>
/// <param name="Outer">The outer extension of a nested usage, or the Style TargetType of a Setter value, or <see langword="null"/>.</param>
/// <param name="OuterProperty">The property of the outer extension a nested usage sets, such as Source; or the Setter's Property.</param>
/// <param name="InSetter">Whether a nested usage sits in the Value of a Setter.</param>
/// <param name="Values">The values written on the extension, or <see langword="null"/> when it could not be parsed.</param>
/// <param name="ParseError">Why the extension could not be parsed, or <see langword="null"/>.</param>
internal sealed record ExtensionUsage(
    int Line,
    int Column,
    UsageKind Kind,
    XamlTypeName Extension,
    XamlTypeName? Element,
    XamlTypeName? Owner,
    string PropertyName,
    XamlTypeName? Outer,
    string? OuterProperty,
    bool InSetter,
    ExtensionValues? Values,
    string? ParseError);
