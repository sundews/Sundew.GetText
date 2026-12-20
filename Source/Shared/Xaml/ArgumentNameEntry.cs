// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgumentNameEntry.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;

/// <summary>
/// The names the generator derived for one text in one XAML file: the name of each Localizations.ArgumentN (by N) and of Localizations.Count.
/// </summary>
internal sealed class ArgumentNameEntry
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ArgumentNameEntry"/> class.
    /// </summary>
    /// <param name="names">The name of each ArgumentN, <see langword="null"/> where none is set or derived.</param>
    /// <param name="countName">The name derived for Localizations.Count, or <see langword="null"/>.</param>
    public ArgumentNameEntry(string?[] names, string? countName)
    {
        this.Names = names;
        this.CountName = countName;
    }

    /// <summary>Gets the name of each ArgumentN, <see langword="null"/> where none is set or derived.</summary>
    public string?[] Names { get; }

    /// <summary>Gets the name derived for Localizations.Count, or <see langword="null"/>.</summary>
    public string? CountName { get; }

    /// <summary>
    /// Determines whether another entry has the same names.
    /// </summary>
    /// <param name="other">The other entry.</param>
    /// <returns><see langword="true"/> when the names are the same.</returns>
    public bool HasSameNames(ArgumentNameEntry other)
    {
        if (this.Names.Length != other.Names.Length || !string.Equals(this.CountName, other.CountName, StringComparison.Ordinal))
        {
            return false;
        }

        for (var index = 0; index < this.Names.Length; index++)
        {
            if (!string.Equals(this.Names[index], other.Names[index], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Finds the ArgumentN that has a name.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>N, or -1 when no ArgumentN has the name.</returns>
    public int IndexOf(string name)
    {
        for (var index = 0; index < this.Names.Length; index++)
        {
            if (string.Equals(this.Names[index], name, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }
}
