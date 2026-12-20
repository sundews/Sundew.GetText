// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoHeader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Po;

using Microsoft.CodeAnalysis.Text;

/// <summary>
/// The Plural-Forms header of one .po file. Compared by value, so an edit that leaves the header alone compares equal.
/// </summary>
/// <param name="Path">The file path.</param>
/// <param name="Span">The span of the line that holds the header.</param>
/// <param name="LineSpan">The line span of that line.</param>
/// <param name="Value">The header value, such as <c>nplurals=2; plural=(n != 1);</c>; <see langword="null"/> when there is none.</param>
/// <param name="Problem">Why there is no header, or <see langword="null"/>.</param>
internal sealed record PoHeader(string Path, TextSpan Span, LinePositionSpan LineSpan, string? Value, string? Problem);
