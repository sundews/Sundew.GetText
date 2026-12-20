// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UsageKind.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Model;

/// <summary>
/// How a markup extension is used in XAML, which decides the property it sets.
/// </summary>
internal enum UsageKind
{
    /// <summary>An attribute of the element: the element's property.</summary>
    Attribute,

    /// <summary>An attached attribute (<c>Owner.Property="..."</c>): the owner's property.</summary>
    AttachedAttribute,

    /// <summary>An object element in a property element (<c>&lt;Owner.Property&gt;</c>): the owner's property.</summary>
    PropertyElement,

    /// <summary>An object element as content: the element's [ContentProperty].</summary>
    ContentProperty,

    /// <summary>The Value of a Style Setter (decision 20).</summary>
    SetterValue,

    /// <summary>Inside another markup extension.</summary>
    Nested,
}
