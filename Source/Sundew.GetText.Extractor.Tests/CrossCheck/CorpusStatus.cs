// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CorpusStatus.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.CrossCheck;

/// <summary>
/// A localized enum for the cross-check: the generator registers its texts, sgx reads them from syntax.
/// </summary>
[LocalizedEnum]
public enum CorpusStatus
{
    /// <summary>Not started.</summary>
    [Localized("Not started")]
    NotStarted,

    /// <summary>In progress.</summary>
    InProgress = 4,

    /// <summary>Done.</summary>
    [Localized("Done")]
    Completed,

    /// <summary>The same value as <see cref="Completed"/>.</summary>
    Finished = Completed,

    /// <summary>Cancelled.</summary>
    [Localized("Cancelled by user")]
    Cancelled = 1 << 4,
}
