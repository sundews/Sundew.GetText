// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LanguageScope.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

using System;
using System.Globalization;

/// <summary>
/// Sets the language of <see cref="LocalizationManager.Default"/>, which XAML uses outside a scope, and restores it.
/// </summary>
public sealed class LanguageScope : IDisposable
{
    private readonly CultureInfo previous;

    public LanguageScope(string cultureName)
    {
        this.previous = LocalizationManager.Default.Culture;
        LocalizationManager.Default.Culture = CultureInfo.GetCultureInfo(cultureName);
    }

    public static void Set(string cultureName)
    {
        LocalizationManager.Default.Culture = CultureInfo.GetCultureInfo(cultureName);
    }

    public void Dispose()
    {
        LocalizationManager.Default.Culture = this.previous;
    }
}
