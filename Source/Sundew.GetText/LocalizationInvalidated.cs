// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationInvalidated.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.Collections.Generic;
using System.Globalization;
using Sundew.GetText.Internal;

/// <summary>
/// Raised by <see cref="LocalizationManager.LocalizationInvalidated"/> when the texts of a <see cref="LocalizationManager"/> may have changed.
/// </summary>
/// <param name="Manager">The manager.</param>
/// <param name="Culture">The manager's culture: the new one when it changed.</param>
/// <param name="Reason">Why the texts may have changed.</param>
/// <param name="Domains">The domains whose catalogs changed; empty when the culture changed, which affects every domain.</param>
public sealed record LocalizationInvalidated(LocalizationManager Manager, CultureInfo Culture, LocalizationInvalidationReason Reason, IReadOnlyList<string> Domains)
{
    internal LocalizationInvalidated(LocalizationManager manager, CultureInfo culture, LocalizationInvalidationReason reason, IReadOnlyList<string> domains, ErrorCollector errors)
        : this(manager, culture, reason, domains)
    {
        this.Errors = errors;
    }

    /// <summary>
    /// Gets the collector of the exceptions that listeners throw while the change is delivered.
    /// </summary>
    internal ErrorCollector? Errors { get; }

    /// <summary>
    /// Determines whether the specified event has the same manager, culture, reason and domains.
    /// </summary>
    /// <param name="other">The other event.</param>
    /// <returns><see langword="true"/> if both have the same manager (by reference), culture, reason and domains (in order, ordinal); otherwise, <see langword="false"/>.</returns>
    public bool Equals(LocalizationInvalidated? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return ReferenceEquals(this.Manager, other.Manager)
            && EqualityComparer<CultureInfo>.Default.Equals(this.Culture, other.Culture)
            && this.Reason == other.Reason
            && SequenceEqual(this.Domains, other.Domains);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = (this.Manager?.GetHashCode() ?? 0) * 397;
        hash = (hash ^ (this.Culture?.GetHashCode() ?? 0)) * 397;
        hash = (hash ^ (int)this.Reason) * 397;
        if (this.Domains != null)
        {
            foreach (var domain in this.Domains)
            {
                hash = (hash ^ (domain is null ? 0 : StringComparer.Ordinal.GetHashCode(domain))) * 397;
            }
        }

        return hash;
    }

    private static bool SequenceEqual(IReadOnlyList<string>? left, IReadOnlyList<string>? right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (left is null || right is null || left.Count != right.Count)
        {
            return false;
        }

        for (var i = 0; i < left.Count; i++)
        {
            if (!string.Equals(left[i], right[i], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }
}
