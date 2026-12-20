// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SgxDiagnostic.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction;

using System.Globalization;

/// <summary>
/// A problem found while extracting, written in the MSBuild canonical form so Visual Studio and CI annotate it.
/// </summary>
/// <param name="Id">The id, such as <c>SGX0001</c>.</param>
/// <param name="Level">The level.</param>
/// <param name="Path">The file.</param>
/// <param name="Line">The 1-based line.</param>
/// <param name="Column">The 1-based column.</param>
/// <param name="Message">The message.</param>
internal sealed record SgxDiagnostic(string Id, SgxDiagnosticLevel Level, string Path, int Line, int Column, string Message)
{
    /// <summary>
    /// Gets the level as MSBuild writes it.
    /// </summary>
    public string LevelText => this.Level switch
    {
        SgxDiagnosticLevel.Error => "error",
        SgxDiagnosticLevel.Warning => "warning",
        _ => "info",
    };

    /// <inheritdoc/>
    public override string ToString()
    {
        return string.Format(CultureInfo.InvariantCulture, "{0}({1},{2}): {3} {4}: {5}", this.Path, this.Line, this.Column, this.LevelText, this.Id, this.Message);
    }
}
