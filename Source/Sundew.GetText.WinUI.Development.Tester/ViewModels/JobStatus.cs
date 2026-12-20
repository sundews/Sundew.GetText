// --------------------------------------------------------------------------------------------------------------------
// <copyright file="JobStatus.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.ViewModels;

/// <summary>
/// An enum whose texts the core generator registers (decision 22); the context is the type name.
/// </summary>
[LocalizedEnum]
public enum JobStatus
{
    [Localized("Waiting")]
    Waiting,

    [Localized("In progress")]
    InProgress,

    /// <summary>A member without [Localized]: its text is its name.</summary>
    Finished,
}
