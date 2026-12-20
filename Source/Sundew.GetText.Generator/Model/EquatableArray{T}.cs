// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EquatableArray{T}.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Model;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;

/// <summary>
/// An immutable array compared by its elements, so pipeline models that hold one cache properly.
/// </summary>
/// <typeparam name="T">The element type.</typeparam>
internal readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>, IEnumerable<T>
    where T : IEquatable<T>
{
    private readonly ImmutableArray<T> items;

    /// <summary>
    /// Initializes a new instance of the <see cref="EquatableArray{T}"/> struct.
    /// </summary>
    /// <param name="items">The elements.</param>
    public EquatableArray(ImmutableArray<T> items)
    {
        this.items = items;
    }

    /// <summary>
    /// Gets an empty array.
    /// </summary>
    public static EquatableArray<T> Empty => new EquatableArray<T>(ImmutableArray<T>.Empty);

    /// <summary>
    /// Gets the number of elements.
    /// </summary>
    public int Count => this.items.IsDefault ? 0 : this.items.Length;

    /// <summary>
    /// Gets the element at an index.
    /// </summary>
    /// <param name="index">The index.</param>
    public T this[int index] => this.items[index];

    public static bool operator ==(EquatableArray<T> left, EquatableArray<T> right) => left.Equals(right);

    public static bool operator !=(EquatableArray<T> left, EquatableArray<T> right) => !left.Equals(right);

    /// <summary>
    /// Gets the elements as an immutable array.
    /// </summary>
    /// <returns>The elements; never a default array.</returns>
    public ImmutableArray<T> AsImmutableArray() => this.items.IsDefault ? ImmutableArray<T>.Empty : this.items;

    /// <inheritdoc/>
    public bool Equals(EquatableArray<T> other)
    {
        var left = this.AsImmutableArray();
        var right = other.AsImmutableArray();
        if (left.Length != right.Length)
        {
            return false;
        }

        var comparer = EqualityComparer<T>.Default;
        for (var i = 0; i < left.Length; i++)
        {
            if (!comparer.Equals(left[i], right[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is EquatableArray<T> other && this.Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            foreach (var item in this.AsImmutableArray())
            {
                hash = (hash * 31) + (item is null ? 0 : item.GetHashCode());
            }

            return hash;
        }
    }

    /// <inheritdoc/>
    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)this.AsImmutableArray()).GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => this.GetEnumerator();
}
