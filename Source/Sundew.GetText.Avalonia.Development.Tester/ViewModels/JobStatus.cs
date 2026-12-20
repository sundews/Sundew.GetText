// --------------------------------------------------------------------------------------------------------------------
// <copyright file="JobStatus.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.ViewModels;

/// <summary>
/// An enum with enum texts (V1-V3): its context is its type name, JobStatus.
/// </summary>
[LocalizedEnum]
public enum JobStatus
{
    /// <summary>Idle.</summary>
    Idle,

    /// <summary>In progress.</summary>
    [Localized("In progress")]
    InProgress,

    /// <summary>Done.</summary>
    Done,
}
