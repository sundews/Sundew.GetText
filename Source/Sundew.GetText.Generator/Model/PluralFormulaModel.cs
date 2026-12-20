// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralFormulaModel.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Model;

using System;
using Sundew.GetText.Generator.Emit;
using Sundew.GetText.Generator.Po;
using Sundew.GetText.Plural.Formulas;

/// <summary>
/// The formula of one .po file, parsed and translated to C#, or the diagnostic that explains why not.
/// </summary>
/// <param name="Canonical">The canonical formula text, or <see langword="null"/> when there is no usable formula.</param>
/// <param name="Expression">The C# expression of type <see langword="ulong"/> over <c>n</c>; <see langword="null"/> when the formula is built in or unusable.</param>
/// <param name="Diagnostic">The diagnostic, or <see langword="null"/>.</param>
internal sealed record PluralFormulaModel(string? Canonical, string? Expression, DiagnosticInfo? Diagnostic)
{
    /// <summary>
    /// Creates the model from a .po header.
    /// </summary>
    /// <param name="header">The header.</param>
    /// <returns>The model.</returns>
    public static PluralFormulaModel Create(PoHeader header)
    {
        if (header.Value is null)
        {
            return Problem(DiagnosticInfo.Create(Generator.Diagnostics.NoPluralForms, header.Path, header.Span, header.LineSpan, header.Path, header.Problem ?? string.Empty));
        }

        PluralFormsHeader.TryRead(header.Value, out var numPlurals, out var formula);
        if (numPlurals <= 0)
        {
            return Problem(DiagnosticInfo.Create(Generator.Diagnostics.InvalidNPlurals, header.Path, header.Span, header.LineSpan, header.Path));
        }

        if (formula is null)
        {
            return Problem(DiagnosticInfo.Create(Generator.Diagnostics.InvalidPluralFormula, header.Path, header.Span, header.LineSpan, header.Path, string.Empty, "the header has no plural="));
        }

        PluralNode node;
        try
        {
            node = PluralFormulaParser.Parse(formula);
        }
        catch (FormatException exception)
        {
            return Problem(DiagnosticInfo.Create(Generator.Diagnostics.InvalidPluralFormula, header.Path, header.Span, header.LineSpan, header.Path, formula, exception.Message));
        }

        var canonical = PluralFormulaText.Canonical(node);
        return KnownPluralFormulas.Contains(canonical)
            ? new PluralFormulaModel(canonical, null, null)
            : new PluralFormulaModel(canonical, PluralFormulaCSharpEmitter.Emit(node), null);
    }

    private static PluralFormulaModel Problem(DiagnosticInfo diagnostic) => new PluralFormulaModel(null, null, diagnostic);
}
