// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtractionResult.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Infrastructure;

using System.Collections.Generic;
using System.Linq;
using Sundew.GetText.Extractor.Extraction;

/// <summary>
/// The texts and diagnostics of an extraction.
/// </summary>
/// <param name="Texts">The texts.</param>
/// <param name="Diagnostics">The diagnostics.</param>
internal sealed record ExtractionResult(List<ExtractedText> Texts, List<SgxDiagnostic> Diagnostics)
{
    /// <summary>
    /// Gets the keys as <c>domain|context|msgid|plural</c>, with <c>~</c> for null, in extraction order.
    /// </summary>
    public IReadOnlyList<string> Keys => this.Texts.Select(Format).ToList();

    /// <summary>
    /// Gets the ids of the diagnostics.
    /// </summary>
    public IReadOnlyList<string> DiagnosticIds => this.Diagnostics.Select(x => x.Id).ToList();

    /// <summary>
    /// Formats the key of a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The key.</returns>
    public static string Format(ExtractedText text)
    {
        return (text.Domain ?? "~") + "|" + (text.Context ?? "~") + "|" + text.Id + "|" + (text.IdPlural ?? "~");
    }
}
