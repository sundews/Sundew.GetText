// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PropertyEntry.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Model;

using System;

/// <summary>
/// An entry of the property table (decision 18): a dependency property getter, or a CLR setter for a property that is not one (decision 19).
/// </summary>
/// <param name="KeyType">The fully qualified type the run time reports as the declaring type.</param>
/// <param name="PropertyName">The property name.</param>
/// <param name="Code">The getter expression of the dependency property, or the setter lambda.</param>
/// <param name="Origin">Where the entry comes from, for the comment in the generated code.</param>
/// <param name="IsSetter">Whether <see cref="Code"/> is a CLR setter.</param>
internal sealed record PropertyEntry(string KeyType, string PropertyName, string Code, string Origin, bool IsSetter) : IComparable<PropertyEntry>
{
    /// <inheritdoc/>
    public int CompareTo(PropertyEntry? other)
    {
        if (other is null)
        {
            return 1;
        }

        var result = string.CompareOrdinal(this.KeyType, other.KeyType);
        return result != 0 ? result : string.CompareOrdinal(this.PropertyName, other.PropertyName);
    }
}
