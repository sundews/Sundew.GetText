// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Registration.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

/// <summary>
/// A catalog source registered for a domain; disposing it removes the source again.
/// </summary>
internal sealed class Registration : IDisposable
{
    private readonly object liveGate = new object();
    private LiveCatalogs? liveCatalogs;
    private bool isLiveDecided;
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

    /// <summary>
    /// Gets the language the msgids of the domain are written in, as the assembly of an embedded source says, or <see langword="null"/>.
    /// </summary>
    public string? SourceLanguage => (this.Source as EmbeddedCatalogSource)?.GetSourceLanguage();

    /// <summary>
    /// Gets how the catalogs of a source are used when nothing follows its files. A source written by an application cannot tell, so it counts as
    /// compiled.
    /// </summary>
    /// <param name="source">The source.</param>
    /// <param name="domain">The domain.</param>
    /// <returns>The mode; one that cannot be found out, such as that of a folder that cannot be read, is <see cref="CatalogMode.Compiled"/>.</returns>
    public static CatalogMode GetMode(ICatalogSource source, string domain)
    {
        try
        {
            return source switch
            {
                EmbeddedCatalogSource embedded => embedded.GetMode(domain),
                FolderCatalogSource folder => folder.GetMode(domain),
                _ => CatalogMode.Compiled,
            };
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Trace.TraceWarning($"Sundew.GetText: whether the catalogs of the domain '{domain}' from {source} are .po files was not found out: {exception}");
            return CatalogMode.Compiled;
        }
    }

    /// <summary>
    /// Gets how the catalogs are used. No catalog is loaded and no file is watched for the answer.
    /// </summary>
    /// <returns>The mode.</returns>
    public CatalogMode GetMode()
    {
        if (LiveCatalogs.IsSupported && this.Source is EmbeddedCatalogSource embedded)
        {
            var live = this.GetLiveCatalogs(embedded);
            if (live != null)
            {
                return live.Mode;
            }
        }

        return GetMode(this.Source, this.Domain);
    }

    /// <summary>
    /// Gets the names of the cultures the source has a catalog for. The .po files an embedded source follows are watched from then on.
    /// </summary>
    /// <returns>The culture names.</returns>
    public IReadOnlyCollection<string> GetCultureNames()
    {
        if (LiveCatalogs.IsSupported && this.Source is EmbeddedCatalogSource embedded)
        {
            var live = this.GetLiveCatalogs(embedded);
            if (live != null)
            {
                return live.GetCultureNames();
            }
        }

        return this.Source.GetCultureNames(this.Domain);
    }

    /// <summary>
    /// Loads the catalog of a culture: from the .po file it was built from when the assembly of an embedded source says where that lies on this
    /// machine, which is then watched, else from the source.
    /// </summary>
    /// <param name="cultureName">The culture name.</param>
    /// <param name="failures">Receives the failure, to be raised once the result is cached.</param>
    /// <returns>The catalog, or <see langword="null"/>.</returns>
    public Catalog? TryLoad(string cultureName, List<CatalogLoadFailed> failures)
    {
        // The switch is asked first and here, so that trimming can leave the live catalogs out.
        if (LiveCatalogs.IsSupported && this.Source is EmbeddedCatalogSource embedded)
        {
            var live = this.GetLiveCatalogs(embedded);
            if (live != null)
            {
                return live.TryLoad(cultureName, failures);
            }
        }

        return CatalogRegistry.TryLoad(this.Source, this.Domain, cultureName, failures);
    }

    /// <summary>
    /// Stops watching the .po files, if they are watched.
    /// </summary>
    public void StopWatching()
    {
        LiveCatalogs? live;
        lock (this.liveGate)
        {
            this.isLiveDecided = true;
            live = this.liveCatalogs;
        }

        live?.Dispose();
    }

    /// <summary>
    /// Removes the source when its assembly starts to unload, which only a collectible one does: the module initializer that registered it
    /// kept no token to dispose.
    /// </summary>
    public void RemoveWhenUnloading()
    {
        if (this.Source is EmbeddedCatalogSource embedded)
        {
            // Weakly, as the assembly keeps the action also after the token was disposed.
            var weakThis = new WeakReference<Registration>(this);
            embedded.OnUnloading(() =>
            {
                if (weakThis.TryGetTarget(out var registration))
                {
                    registration.Remove(true);
                }
            });
        }
    }

    public void Dispose()
    {
        this.Remove(false);
    }

    private void Remove(bool isUnloading)
    {
        if (Interlocked.Exchange(ref this.disposed, 1) == 0)
        {
            CatalogRegistry.Unregister(this, isUnloading);
            this.StopWatching();
        }
    }

    private LiveCatalogs? GetLiveCatalogs(EmbeddedCatalogSource embedded)
    {
        lock (this.liveGate)
        {
            if (!this.isLiveDecided)
            {
                this.isLiveDecided = true;
                this.liveCatalogs = LiveCatalogs.TryCreate(this.Domain, embedded, this.OnCatalogsChanged);
            }

            return this.liveCatalogs;
        }
    }

    private void OnCatalogsChanged(bool areTextsChanged)
    {
        if (this.IsAlive)
        {
            CatalogRegistry.Refresh(this, areTextsChanged);
        }
        else
        {
            this.Dispose();
        }
    }

    private sealed class NoRegistration : IDisposable
    {
        public void Dispose()
        {
        }
    }
}
