// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ILiveValueOwner.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using Sundew.Base.Notifications;

/// <summary>
/// A live translation that owns a <see cref="LiveValue"/>: it subscribes to language changes in its own name and computes its text.
/// </summary>
internal interface ILiveValueOwner : INotificationOwner
{
    /// <summary>
    /// Gets the value.
    /// </summary>
    LiveValue LiveValue { get; }

    /// <summary>
    /// Gets the msgid, which is shown where the text cannot be computed because it is an argument of itself.
    /// </summary>
    string Id { get; }

    /// <summary>
    /// Gets the arguments the text is formatted with. Called, and read, under the lock of the <see cref="LiveValue"/>.
    /// </summary>
    ReadOnlySpan<object?> FormatArguments { get; }

    /// <summary>
    /// Computes the text for the specified language. Called under the lock of the <see cref="LiveValue"/>.
    /// </summary>
    /// <param name="state">The language.</param>
    /// <param name="shownArguments">The arguments with each live text replaced by its text, or <see langword="null"/> to use <see cref="FormatArguments"/>, none of which is a live text.</param>
    /// <returns>The text.</returns>
    string Compute(LanguageState state, object?[]? shownArguments);
}
