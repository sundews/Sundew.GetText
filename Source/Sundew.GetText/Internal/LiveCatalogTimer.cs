// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveCatalogTimer.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;

/// <summary>
/// A timer that runs out once each time it is started.
/// </summary>
internal abstract class LiveCatalogTimer : IDisposable
{
    /// <summary>
    /// Starts the timer, or starts it again when it is running.
    /// </summary>
    /// <param name="delay">The time until it runs out.</param>
    public abstract void Start(TimeSpan delay);

    /// <inheritdoc/>
    public abstract void Dispose();
}
