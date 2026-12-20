// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LanguageChanged.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System.Collections.Generic;
using System.Globalization;
using Sundew.GetText.Internal;

/// <summary>
/// Raised by <see cref="LocalizationManager.LanguageChanged"/> when the culture of a <see cref="LocalizationManager"/> changes.
/// </summary>
/// <remarks>
/// Raised only for culture changes. Catalogs registered late raise <see cref="LocalizationManager.LocalizationInvalidated"/> instead,
/// which is also raised, first, for every culture change; refresh texts from that event.
/// </remarks>
/// <param name="Manager">The manager whose culture changed.</param>
/// <param name="Culture">The new culture.</param>
public sealed record LanguageChanged(LocalizationManager Manager, CultureInfo Culture)
{
    internal LanguageChanged(LocalizationManager manager, CultureInfo culture, ErrorCollector errors)
        : this(manager, culture)
    {
        this.Errors = errors;
    }

    /// <summary>
    /// Gets the collector of the exceptions that listeners throw while the change is delivered.
    /// </summary>
    internal ErrorCollector? Errors { get; }

    /// <summary>
    /// Determines whether the specified event has the same manager and culture.
    /// </summary>
    /// <param name="other">The other event.</param>
    /// <returns><see langword="true"/> if both have the same manager and culture; otherwise, <see langword="false"/>.</returns>
    public bool Equals(LanguageChanged? other)
    {
        return other is not null && ReferenceEquals(this.Manager, other.Manager) && EqualityComparer<CultureInfo>.Default.Equals(this.Culture, other.Culture);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return (this.Manager.GetHashCode() * 397) ^ (this.Culture?.GetHashCode() ?? 0);
    }
}
