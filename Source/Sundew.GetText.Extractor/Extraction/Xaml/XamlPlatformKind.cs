// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlPlatformKind.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction.Xaml;

/// <summary>
/// The XAML platform of a file, which picks the scanner.
/// </summary>
internal enum XamlPlatformKind
{
    /// <summary>WPF XAML.</summary>
    Wpf,

    /// <summary>Avalonia XAML and AXAML.</summary>
    Avalonia,

    /// <summary>WinUI XAML.</summary>
    WinUI,
}
