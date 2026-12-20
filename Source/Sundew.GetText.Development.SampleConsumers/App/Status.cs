// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Status.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace App;

using Sundew.GetText;

[LocalizedEnum]
public enum Status
{
    Idle,
    [Localized("In progress")]
    InProgress,
}
