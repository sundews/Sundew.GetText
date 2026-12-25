// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AliasMethod.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Analysis;

using System.Collections.Immutable;

/// <summary>
/// A method of the user's own that wraps the shorthand and is declared as an alias, with what the analyzer needs to check its calls.
/// </summary>
internal sealed class AliasMethod
{
    private readonly ImmutableArray<string?> roles;

    /// <summary>
    /// Initializes a new instance of the <see cref="AliasMethod"/> class.
    /// </summary>
    /// <param name="roles">The roles of the parameters by position, <see langword="null"/> for a parameter without one.</param>
    /// <param name="formatsPlural">Whether its plural is formatted as that of the shorthand.</param>
    public AliasMethod(ImmutableArray<string?> roles, bool formatsPlural)
    {
        this.roles = roles;
        this.FormatsPlural = formatsPlural;
    }

    /// <summary>
    /// Gets a value indicating whether its plural is formatted as that of the shorthand: with the holes of the plural, or with the count alone.
    /// </summary>
    public bool FormatsPlural { get; }

    /// <summary>
    /// Gets the role of a parameter.
    /// </summary>
    /// <param name="ordinal">The position of the parameter.</param>
    /// <returns>The name of the shorthand's parameter it is passed as, or <see langword="null"/> when it is none of them.</returns>
    public string? GetRole(int ordinal)
    {
        return ordinal < this.roles.Length ? this.roles[ordinal] : null;
    }
}
