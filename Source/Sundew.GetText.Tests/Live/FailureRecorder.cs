// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FailureRecorder.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Live;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

/// <summary>
/// Records <see cref="LocalizationManager.CatalogLoadFailed"/> for a domain until it is disposed.
/// </summary>
internal sealed class FailureRecorder : IDisposable
{
    private readonly ConcurrentQueue<CatalogLoadFailed> failures = new();
    private readonly string domain;

    /// <summary>
    /// Initializes a new instance of the <see cref="FailureRecorder"/> class.
    /// </summary>
    /// <param name="domain">The domain.</param>
    public FailureRecorder(string domain)
    {
        this.domain = domain;
        LocalizationManager.CatalogLoadFailed += this.OnCatalogLoadFailed;
    }

    /// <summary>
    /// Gets the failures so far.
    /// </summary>
    public IReadOnlyList<CatalogLoadFailed> Failures => this.failures.ToArray();

    /// <inheritdoc/>
    public void Dispose()
    {
        LocalizationManager.CatalogLoadFailed -= this.OnCatalogLoadFailed;
    }

    private void OnCatalogLoadFailed(object? sender, CatalogLoadFailed failure)
    {
        if (failure.Domain == this.domain)
        {
            this.failures.Enqueue(failure);
        }
    }
}
