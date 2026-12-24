// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlTarget.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Xaml;

using Sundew.GetText.Xaml.Generator.Model;

/// <summary>
/// The property a markup extension usage sets, as the XAML names it; what it is, the compilation decides.
/// </summary>
/// <param name="Type">The type of the element or outer markup extension that has the property.</param>
/// <param name="Owner">The type written before the dot, as in <c>Card.Title</c>, or <see langword="null"/> when there is none.</param>
/// <param name="Member">The property, or <see langword="null"/> for the content property of <paramref name="Type"/>.</param>
/// <param name="IsExtension">Whether <paramref name="Type"/> is written as a markup extension, in braces.</param>
internal sealed record XamlTarget(XamlTypeName Type, XamlTypeName? Owner, string? Member, bool IsExtension);
