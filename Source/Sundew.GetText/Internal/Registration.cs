// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Registration.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Threading;

/// <summary>
/// A catalog source registered for a domain; disposing it removes the source again.
/// </summary>
internal sealed class Registration : IDisposable
{
    private int disposed;

    public Registration(string domain, ICatalogSource source)
    {
        this.Domain = domain;
        this.Source = source;
    }

    /// <summary>
    /// Gets the token returned for a registration that changed nothing, because an equal source was already registered.
    /// </summary>
    public static IDisposable None { get; } = new NoRegistration();

    public string Domain { get; }

    public ICatalogSource Source { get; }

    /// <summary>
    /// Gets a value indicating whether the source can still provide catalogs: an embedded source whose assembly was collected cannot.
    /// </summary>
    public bool IsAlive => this.Source is not EmbeddedCatalogSource embedded || embedded.IsAlive;

    public void Dispose()
    {
        if (Interlocked.Exchange(ref this.disposed, 1) == 0)
        {
            CatalogRegistry.Unregister(this);
        }
    }

    private sealed class NoRegistration : IDisposable
    {
        public void Dispose()
        {
        }
    }
}
