// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UnusedManagers.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Infrastructure;

using System;

/// <summary>
/// The managers of earlier tests. While they are not collected, those that read <see cref="LocalizationManager.CatalogMode"/> or
/// <see cref="LocalizationManager.AvailableCultures"/> ask every source that is registered, and so start to watch its files.
/// </summary>
public static class UnusedManagers
{
    /// <summary>
    /// Collects them.
    /// </summary>
    public static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }
}
