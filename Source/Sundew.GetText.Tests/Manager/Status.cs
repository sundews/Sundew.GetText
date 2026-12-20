// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Status.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

/// <summary>
/// An enum of the test domain whose texts the generator registers (decision 22): context Status, msgids Idle and In progress.
/// </summary>
[LocalizedEnum]
public enum Status
{
    /// <summary>Idle.</summary>
    Idle,

    /// <summary>In progress.</summary>
    [Localized("In progress")]
    InProgress,
}
