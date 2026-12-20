// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlDialect.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator;

/// <summary>
/// The XAML dialect a generator reads.
/// </summary>
internal enum XamlDialect
{
    /// <summary>WPF XAML (.xaml).</summary>
    Wpf,

    /// <summary>Avalonia XAML (.axaml, and .xaml in the AvaloniaXaml item group).</summary>
    Avalonia,
}
