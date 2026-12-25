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
/// A live translation: its <see cref="Text"/> follows the culture of the <see cref="LocalizationManager"/> it was created with.
/// </summary>
/// <remarks>
/// <see cref="INotifyPropertyChanged.PropertyChanged"/> is raised for <see cref="Text"/> on every language change, on the
/// <see cref="System.Threading.SynchronizationContext"/> captured when the translation was created (or when it was first listened to).
/// It is also raised for <see cref="Text"/> when an input of the translation changes, such as a value, a count or an enum member, on the
/// thread that changed it; the event for the input itself comes first. {sgt:Localize} follows a live text it shows by this event: it
/// translates again only for <see cref="Text"/> (or an empty name), never for the name of an input.
/// A live translation that is an argument of another one, at any depth, is such an input: the other one compares its text on every read and
/// raises when it changes, on the thread that changed it, but only once for a language change. That is so for any implementation of this
/// interface that raises <see cref="INotifyPropertyChanged.PropertyChanged"/> for <see cref="Text"/>. An argument does not keep the
/// translation alive that it is used in. A translation that has itself as an argument, directly or through others, shows its msgid there.
/// As an <see cref="IObservable{T}"/> it pushes the current <see cref="Text"/> when subscribed and again after every change.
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
    string Text { get; }
}
