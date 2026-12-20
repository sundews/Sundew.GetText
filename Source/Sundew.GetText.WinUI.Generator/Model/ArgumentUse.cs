// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgumentUse.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Model;

/// <summary>
/// An attached <c>Owner.Value</c>, <c>Owner.ArgumentN</c> or <c>Owner.Count</c> on an element, with the name derived from its binding path or
/// the reason no name can be derived.
/// </summary>
/// <param name="Member">The attached member, such as Argument0.</param>
/// <param name="Index">N of ArgumentN; <see cref="ValueIndex"/> for Value and <see cref="CountIndex"/> for Count.</param>
/// <param name="Owner">The owner type, as written.</param>
/// <param name="RawValue">The attribute value.</param>
/// <param name="DerivedName">The derived name, or <see langword="null"/>.</param>
/// <param name="DeriveError">Why no name can be derived, or <see langword="null"/>.</param>
/// <param name="Line">The 1-based line.</param>
/// <param name="Column">The 1-based column.</param>
internal sealed record ArgumentUse(string Member, int Index, XamlTypeName Owner, string RawValue, string? DerivedName, string? DeriveError, int Line, int Column)
{
    /// <summary>The index of Value.</summary>
    public const int ValueIndex = -1;

    /// <summary>The index of Count.</summary>
    public const int CountIndex = -2;
}
