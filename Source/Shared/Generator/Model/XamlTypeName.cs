// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlTypeName.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Model;

/// <summary>
/// A XAML type name: the XML namespace (without a conditional part) and the local name.
/// </summary>
/// <param name="XmlNamespace">The XML namespace.</param>
/// <param name="Name">The local name.</param>
internal sealed record XamlTypeName(string XmlNamespace, string Name);
