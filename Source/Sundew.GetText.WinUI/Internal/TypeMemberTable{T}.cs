// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TypeMemberTable{T}.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;

/// <summary>
/// Members keyed by (declaring type, name), filled by the generated module initializers of every assembly; free of WinRT, so the lookup
/// rules can be tested without a UI thread.
/// </summary>
/// <typeparam name="T">The member's value.</typeparam>
internal sealed class TypeMemberTable<T>
    where T : class
{
    private readonly object gate = new object();
    private readonly Dictionary<(Type Type, string Name), T> entries = new Dictionary<(Type, string), T>();
    private readonly List<string> sources = new List<string>();

    /// <summary>
    /// Gets the number of entries.
    /// </summary>
    public int Count
    {
        get
        {
            lock (this.gate)
            {
                return this.entries.Count;
            }
        }
    }

    /// <summary>
    /// Gets the assemblies that registered entries, in registration order.
    /// </summary>
    public IReadOnlyList<string> Sources
    {
        get
        {
            lock (this.gate)
            {
                return this.sources.ToArray();
            }
        }
    }

    /// <summary>
    /// Adds an entry; the first registration of a member wins.
    /// </summary>
    /// <param name="source">The registering assembly.</param>
    /// <param name="declaringType">The declaring type.</param>
    /// <param name="name">The member name.</param>
    /// <param name="value">The value.</param>
    public void Add(string source, Type declaringType, string name, T value)
    {
        lock (this.gate)
        {
            if (!this.sources.Contains(source))
            {
                this.sources.Add(source);
            }

            if (!this.entries.ContainsKey((declaringType, name)))
            {
                this.entries.Add((declaringType, name), value);
            }
        }
    }

    /// <summary>
    /// Finds a member on the declaring type or its base types; without a declaring type, on the target's type or its base types. A miss is
    /// not remembered, so a table registered later is found.
    /// </summary>
    /// <param name="declaringType">The declaring type WinUI reports, or <see langword="null"/>.</param>
    /// <param name="name">The member name.</param>
    /// <param name="targetType">The type of the target object, or <see langword="null"/>.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public T? Find(Type? declaringType, string name, Type? targetType)
    {
        lock (this.gate)
        {
            for (var type = declaringType ?? targetType; type != null; type = type.BaseType)
            {
                if (this.entries.TryGetValue((type, name), out var value))
                {
                    return value;
                }
            }
        }

        return null;
    }
}
