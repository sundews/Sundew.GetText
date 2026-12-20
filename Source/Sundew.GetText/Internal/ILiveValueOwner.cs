// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ILiveValueOwner.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using Sundew.Base.Notifications;

/// <summary>
/// A live translation that owns a <see cref="LiveValue"/>: it subscribes to language changes in its own name and computes its text.
/// </summary>
internal interface ILiveValueOwner : INotificationOwner
{
    /// <summary>
    /// Computes the text for the specified language. Called under the lock of the <see cref="LiveValue"/>.
    /// </summary>
    /// <param name="state">The language.</param>
    /// <returns>The text.</returns>
    string Compute(LanguageState state);
}
