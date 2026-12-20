// --------------------------------------------------------------------------------------------------------------------
// <copyright file="JobState.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

/// <summary>
/// An enum whose texts the core generator registers in the domain Sundew.GetText.Avalonia.Tests: context JobState, msgids Idle and In progress.
/// </summary>
[LocalizedEnum]
public enum JobState
{
    /// <summary>Idle.</summary>
    Idle,

    /// <summary>In progress.</summary>
    [Localized("In progress")]
    InProgress,
}
