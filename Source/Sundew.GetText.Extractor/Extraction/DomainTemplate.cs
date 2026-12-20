// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DomainTemplate.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction;

using System.Collections.Generic;

/// <summary>
/// The texts of one domain and where its .pot goes.
/// </summary>
/// <param name="Domain">The domain.</param>
/// <param name="PotPath">The full path of the .pot.</param>
internal sealed record DomainTemplate(string Domain, string PotPath)
{
    /// <summary>
    /// Gets the texts.
    /// </summary>
    public List<ExtractedText> Texts { get; } = new List<ExtractedText>();
}
