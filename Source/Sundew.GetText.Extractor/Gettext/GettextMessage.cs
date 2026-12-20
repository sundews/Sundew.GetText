// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GettextMessage.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Gettext;

/// <summary>
/// A line a gettext tool printed, with the temporary file names replaced by the real ones.
/// </summary>
/// <param name="Kind">The kind.</param>
/// <param name="Text">The text, in the MSBuild form <c>path(line): error msgfmt: text</c> when the tool named a line.</param>
internal sealed record GettextMessage(GettextMessageKind Kind, string Text);
