// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InputNote.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Inputs;

/// <summary>
/// A note about the inputs of a verb.
/// </summary>
/// <param name="Text">The text.</param>
/// <param name="IsVerbose">Whether only <c>--verbose</c> writes it.</param>
internal sealed record InputNote(string Text, bool IsVerbose);
