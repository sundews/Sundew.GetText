// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlElementScan.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Model;

using Sundew.GetText.Generator.Model;

/// <summary>
/// An element that has markup extension usages from <c>using:</c> or <c>clr-namespace:</c> namespaces, with the arguments on it.
/// </summary>
/// <param name="Type">The element type.</param>
/// <param name="ElementName">The x:Name (or Name), or <see langword="null"/>.</param>
/// <param name="Usages">The usages whose values the element's arguments feed.</param>
/// <param name="Arguments">The attached arguments.</param>
/// <param name="ElementArguments">The element form arguments.</param>
internal sealed record XamlElementScan(
    XamlTypeName Type,
    string? ElementName,
    EquatableArray<ExtensionUsage> Usages,
    EquatableArray<ArgumentUse> Arguments,
    EquatableArray<ElementArgument> ElementArguments);
