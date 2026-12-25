// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GettextResult.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Gettext;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The end of a msgmerge or msgfmt run.
/// </summary>
/// <param name="ExitCode">The tool's exit code; -1 when it timed out or could not be started.</param>
/// <param name="Failure">Why the tool could not run to its end (timeout, start failure), or <see langword="null"/>.</param>
/// <param name="Output">The bytes of the file the tool wrote (<c>out.po</c>, <c>out.mo</c>), or <see langword="null"/> when it wrote none.</param>
/// <param name="Messages">The lines the tool printed.</param>
internal sealed record GettextResult(int ExitCode, string? Failure, byte[]? Output, IReadOnlyList<GettextMessage> Messages)
{
    /// <summary>
    /// Gets the line and the text of each format in the translations that cannot be right, which msgfmt does not report.
    /// </summary>
    public IReadOnlyList<KeyValuePair<int, string>> FormatProblems { get; init; } = Array.Empty<KeyValuePair<int, string>>();

    /// <summary>
    /// Gets the statistics line of msgfmt, or <see langword="null"/>.
    /// </summary>
    public string? Statistics => this.Messages.FirstOrDefault(x => x.Kind == GettextMessageKind.Statistics)?.Text;
}
