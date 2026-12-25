// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveArgumentChange.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

/// <summary>
/// Tells the live translations that follow a live text that it changed. The exceptions of their listeners are collected, so that every one
/// of them is told, and then rethrown to the code that made the change.
/// </summary>
internal sealed class LiveArgumentChange
{
    public LiveArgumentChange(bool isForeign, bool areArgumentsReplaced)
    {
        this.IsForeign = isForeign;
        this.AreArgumentsReplaced = areArgumentsReplaced;
    }

    /// <summary>
    /// Gets a value indicating whether the live text is a class of the application, so that a language change may be the reason.
    /// </summary>
    public bool IsForeign { get; }

    /// <summary>
    /// Gets a value indicating whether a live text among the arguments of the live text was set or replaced.
    /// </summary>
    public bool AreArgumentsReplaced { get; }

    /// <summary>
    /// Gets the exceptions the listeners threw.
    /// </summary>
    public ErrorCollector Errors { get; } = new ErrorCollector();

    /// <summary>
    /// Gets or sets the number of live translations told. They are told one after the other.
    /// </summary>
    public int Deliveries { get; set; }
}
