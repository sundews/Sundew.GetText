// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationSignal.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using System.Windows.Threading;

/// <summary>
/// The language signal of a manager on one Dispatcher: the first child of every MultiBinding that translates, whose <see cref="LocalizationNotifier.Version"/>
/// changes on that Dispatcher's thread each time the manager's texts are invalidated, so the converter translates again. One per
/// manager and Dispatcher, because WPF may run several UI threads, and a binding must be told on its own.
/// </summary>
internal sealed class LocalizationSignal : LocalizationNotifier
{
    private static readonly ConditionalWeakTable<LocalizationManager, DispatcherSignals> Signals = new ConditionalWeakTable<LocalizationManager, DispatcherSignals>();
    private static readonly PropertyChangedEventArgs VersionChangedEventArgs = new PropertyChangedEventArgs(nameof(Version));

    private LocalizationSignal(LocalizationManager manager, Dispatcher dispatcher)
        : base(new DispatcherUiThread(dispatcher), VersionChangedEventArgs)
    {
        this.Listen(manager);
    }

    /// <summary>
    /// Gets the signal of a manager for the current thread's Dispatcher.
    /// </summary>
    /// <param name="manager">The manager.</param>
    /// <returns>The signal.</returns>
    public static LocalizationSignal Get(LocalizationManager manager)
    {
        return Signals.GetValue(manager, static x => new DispatcherSignals(x)).Get(Dispatcher.CurrentDispatcher);
    }

    /// <summary>
    /// Creates a binding to <see cref="LocalizationNotifier.Version"/>.
    /// </summary>
    /// <returns>The binding.</returns>
    public Binding CreateBinding()
    {
        return new Binding(nameof(this.Version)) { Source = this, Mode = BindingMode.OneWay };
    }

    /// <summary>
    /// The signals of one manager, by Dispatcher, with the factory created once per manager rather than on every usage.
    /// </summary>
    private sealed class DispatcherSignals
    {
        private readonly ConditionalWeakTable<Dispatcher, LocalizationSignal> signals = new ConditionalWeakTable<Dispatcher, LocalizationSignal>();
        private readonly ConditionalWeakTable<Dispatcher, LocalizationSignal>.CreateValueCallback create;

        public DispatcherSignals(LocalizationManager manager)
        {
            this.create = x => new LocalizationSignal(manager, x);
        }

        public LocalizationSignal Get(Dispatcher dispatcher)
        {
            return this.signals.GetValue(dispatcher, this.create);
        }
    }
}
