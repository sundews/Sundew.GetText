// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ICodeFormats.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

/// <summary>
/// A msgid that knows the alignments and formats the code gives its arguments, for a translation whose own cannot be used.
/// </summary>
internal interface ICodeFormats
{
    /// <summary>
    /// Converts a translation to an indexed composite format with the code's alignments and formats only.
    /// </summary>
    /// <param name="translation">The translation.</param>
    /// <returns>The indexed format, or <see langword="null"/> when the translation is rejected, or writes its own where the code has no single
    /// alignment or format.</returns>
    string? GetCodeFormat(string translation);
}
