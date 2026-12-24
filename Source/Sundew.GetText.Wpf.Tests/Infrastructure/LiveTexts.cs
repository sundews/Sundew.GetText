// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveTexts.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests.Infrastructure;

/// <summary>
/// A live text for {x:Static}.
/// </summary>
public static class LiveTexts
{
    /// <summary>
    /// Gets the live text of a name.
    /// </summary>
    public static LocalizedText Carol => LocalizationManager.Default.Text("WpfNamedByPath", "Carol");
}
