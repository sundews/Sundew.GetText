// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtensionValues.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Model;

using Sundew.GetText.Generator.Model;

/// <summary>
/// The values written on a markup extension usage.
/// </summary>
/// <param name="Text">Text, or <see langword="null"/>.</param>
/// <param name="PluralText">PluralText, or <see langword="null"/>.</param>
/// <param name="Context">Context, or <see langword="null"/>.</param>
/// <param name="Domain">Domain, or <see langword="null"/>; the generator does not use it, sgx extracts the text into that domain.</param>
/// <param name="Count">Count (the name of the argument that holds the count), or <see langword="null"/>.</param>
/// <param name="BoundProperties">The properties whose value is a markup extension, as <c>Property=Type</c> pairs, such as <c>Text=x:Bind</c>; without
/// a property, such as <c>=x:Bind</c>, for a text that is not named.</param>
/// <param name="NullText">NullText of a plural (the text shown while its count is not set, null or not a whole number), or <see langword="null"/>.</param>
/// <param name="TextIsMarkup">Whether the Text is written as a markup extension, so <paramref name="Text"/> is unknown rather than not set.</param>
/// <param name="HasConverter">Whether a Converter is set, which maps sgt:Localizations.Value to the text to translate.</param>
/// <param name="HasConverterParameter">Whether a ConverterParameter is set.</param>
/// <param name="HasValue">Whether a Value is written on the extension, which has none on WinUI.</param>
internal sealed record ExtensionValues(string? Text, string? PluralText, string? Context, string? Domain, string? Count, EquatableArray<string> BoundProperties, string? NullText = null, bool TextIsMarkup = false, bool HasConverter = false, bool HasConverterParameter = false, bool HasValue = false);
