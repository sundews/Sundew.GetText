// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlUsageContext.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Model;

/// <summary>
/// Where a markup extension usage sits.
/// </summary>
internal enum XamlUsageContext
{
    /// <summary>An attribute or property element of an element.</summary>
    Property,

    /// <summary>The Value of a Style Setter.</summary>
    SetterValue,

    /// <summary>The Source of a <c>{Binding}</c> (decision 20).</summary>
    BindingSource,

    /// <summary>Inside another markup extension, such as an argument.</summary>
    Nested,
}
