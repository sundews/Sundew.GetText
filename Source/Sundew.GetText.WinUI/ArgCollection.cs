// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgCollection.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Sundew.GetText.Internal;
using Windows.Foundation.Collections;

/// <summary>
/// The element form arguments of an element (<see cref="Localizations.ArgumentsProperty"/>): it knows its element and hands it to each
/// <see cref="Arg"/> added, so a change of an argument refreshes the element's translations.
/// </summary>
public sealed partial class ArgCollection : DependencyObjectCollection
{
    private readonly List<Arg> owned = new List<Arg>();
    private WeakReference<DependencyObject>? owner;

    /// <summary>
    /// Initializes a new instance of the <see cref="ArgCollection"/> class.
    /// </summary>
    public ArgCollection()
    {
        this.VectorChanged += this.OnVectorChanged;
    }

    /// <summary>
    /// Sets the element the arguments belong to, held weakly, or <see langword="null"/> when the collection is replaced; an argument
    /// learns its element when it is added and forgets it when it is removed.
    /// </summary>
    /// <param name="element">The element, or <see langword="null"/>.</param>
    internal void SetOwner(DependencyObject? element)
    {
        this.owner = element is null ? null : new WeakReference<DependencyObject>(element);
        this.SyncOwners(element);
    }

    private void OnVectorChanged(IObservableVector<DependencyObject> sender, IVectorChangedEventArgs e)
    {
        DependencyObject? element = null;
        if (this.owner?.TryGetTarget(out element) != true || element is null)
        {
            return;
        }

        this.SyncOwners(element);
        LocalizationTargets.Refresh(element);
    }

    private void SyncOwners(DependencyObject? element)
    {
        // A removed or replaced argument (ItemRemoved, ItemChanged, Reset) no longer refreshes the element; every current one does.
        foreach (var arg in this.owned)
        {
            arg.Owner = null;
        }

        this.owned.Clear();
        if (element is null)
        {
            return;
        }

        foreach (var item in this)
        {
            if (item is Arg arg)
            {
                arg.Owner = element;
                this.owned.Add(arg);
            }
        }
    }
}
