// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Connection.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Development.SampleLibrary;

/// <summary>
/// A connection state whose texts the generator registers (decision 22).
/// </summary>
[LocalizedEnum]
public enum Connection
{
    /// <summary>Not connected.</summary>
    [Localized("Not connected")]
    Disconnected,

    /// <summary>Connected.</summary>
    Connected,
}
