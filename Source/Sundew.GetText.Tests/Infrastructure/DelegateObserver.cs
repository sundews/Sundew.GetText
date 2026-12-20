// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DelegateObserver.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Infrastructure;

using System;

/// <summary>
/// An observer of live translations that calls a delegate for each value.
/// </summary>
public sealed class DelegateObserver : IObserver<string>
{
    private readonly Action<string> onNext;

    /// <summary>
    /// Initializes a new instance of the <see cref="DelegateObserver"/> class.
    /// </summary>
    /// <param name="onNext">Called for each value.</param>
    public DelegateObserver(Action<string> onNext)
    {
        this.onNext = onNext;
    }

    /// <inheritdoc/>
    public void OnCompleted()
    {
    }

    /// <inheritdoc/>
    public void OnError(Exception error)
    {
    }

    /// <inheritdoc/>
    public void OnNext(string value)
    {
        this.onNext(value);
    }
}
