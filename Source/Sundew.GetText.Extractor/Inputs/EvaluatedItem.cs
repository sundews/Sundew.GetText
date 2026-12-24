// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EvaluatedItem.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Inputs;

using System.Collections.Generic;

/// <summary>
/// An item as MSBuild evaluated it: its identity and its metadata, the well-known ones included.
/// </summary>
/// <param name="Identity">The identity: the include, with wildcards and properties expanded.</param>
/// <param name="Metadata">The metadata by name, such as <c>FullPath</c>, <c>DefiningProjectFullPath</c> and <c>As</c>.</param>
internal sealed record EvaluatedItem(string Identity, IReadOnlyDictionary<string, string> Metadata)
{
    /// <summary>
    /// Gets a metadata value.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The value, or <see langword="null"/> when it is missing or empty.</returns>
    public string? GetMetadata(string name)
    {
        return this.Metadata.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;
    }
}
