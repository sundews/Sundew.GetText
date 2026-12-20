// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ILocalized.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.ComponentModel;

/// <summary>
/// A live translation: its <see cref="Value"/> follows the culture of the <see cref="LocalizationManager"/> it was created with.
/// </summary>
/// <remarks>
/// <see cref="INotifyPropertyChanged.PropertyChanged"/> is raised for <see cref="Value"/> on every language change, on the
/// <see cref="System.Threading.SynchronizationContext"/> captured when the translation was created (or when it was first listened to).
/// As an <see cref="IObservable{T}"/> it pushes the current value when subscribed and again after every change.
/// A translation subscribes to the manager only while something listens, and only weakly, so it lives exactly as long as whoever holds it.
/// </remarks>
public interface ILocalized : INotifyPropertyChanged, IObservable<string>
{
    /// <summary>
    /// Gets the manager the translation was created with.
    /// </summary>
    LocalizationManager Manager { get; }

    /// <summary>
    /// Gets the current translation.
    /// </summary>
    string Value { get; }
}
