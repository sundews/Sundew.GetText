// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationSignal.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Data;
using Avalonia.Data.Core;
using Avalonia.Markup.Xaml.MarkupExtensions.CompiledBindings;

/// <summary>
/// The language signal of a manager: the first child of every MultiBinding that translates, whose <see cref="LocalizationNotifier.Version"/>
/// changes on the UI thread each time the manager's texts are invalidated, so the converter translates again. Bound by a compiled binding
/// with a hand-built path, which needs no reflection under NativeAOT.
/// </summary>
internal sealed class LocalizationSignal : LocalizationNotifier
{
    private static readonly ConditionalWeakTable<LocalizationManager, LocalizationSignal> Signals = new ConditionalWeakTable<LocalizationManager, LocalizationSignal>();
    private static readonly PropertyChangedEventArgs VersionChangedEventArgs = new PropertyChangedEventArgs(nameof(Version));
    private static readonly IPropertyInfo VersionInfo = new ClrPropertyInfo(nameof(Version), static x => ((LocalizationSignal)x).Version, null, typeof(int));

    // A compiled binding path is immutable, so every MultiBinding shares one.
    private static readonly CompiledBindingPath VersionPath = new CompiledBindingPathBuilder().Property(VersionInfo, PropertyInfoAccessorFactory.CreateInpcPropertyAccessor).Build();

    private LocalizationSignal(LocalizationManager manager)
        : base(AvaloniaUiThread.Instance, VersionChangedEventArgs)
    {
        this.Listen(manager);
    }

    /// <summary>
    /// Gets the signal of a manager.
    /// </summary>
    /// <param name="manager">The manager.</param>
    /// <returns>The signal.</returns>
    public static LocalizationSignal Get(LocalizationManager manager)
    {
        return Signals.GetValue(manager, static x => new LocalizationSignal(x));
    }

    /// <summary>
    /// Creates a binding to <see cref="LocalizationNotifier.Version"/>.
    /// </summary>
    /// <returns>The binding.</returns>
    public CompiledBinding CreateBinding()
    {
        return new CompiledBinding(VersionPath) { Source = this, Mode = BindingMode.OneWay };
    }
}
