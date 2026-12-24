// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtensionOwner.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction.Xaml;

using System;
using System.Collections.Generic;

/// <summary>
/// The project a library's <c>{l:Localize}</c> or <c>{l:Plural}</c> comes from, as <see cref="ExtensionOwners"/> decides it.
/// </summary>
/// <param name="Kind">The kind.</param>
/// <param name="Domain">The domain of a <see cref="ExtensionOwnerKind.Library"/>; otherwise <see langword="null"/>.</param>
/// <param name="Candidates">The names of the projects of an <see cref="ExtensionOwnerKind.Ambiguous"/>; otherwise empty.</param>
internal sealed record ExtensionOwner(ExtensionOwnerKind Kind, string? Domain, IReadOnlyList<string> Candidates)
{
    /// <summary>
    /// Gets the owner that is the project of the XAML file.
    /// </summary>
    public static ExtensionOwner Own { get; } = new ExtensionOwner(ExtensionOwnerKind.Own, null, Array.Empty<string>());

    /// <summary>
    /// Gets the owner that is no input project.
    /// </summary>
    public static ExtensionOwner Unknown { get; } = new ExtensionOwner(ExtensionOwnerKind.Unknown, null, Array.Empty<string>());

    /// <summary>
    /// Creates the owner that is another input project.
    /// </summary>
    /// <param name="domain">Its domain.</param>
    /// <returns>The owner.</returns>
    public static ExtensionOwner Library(string domain)
    {
        return new ExtensionOwner(ExtensionOwnerKind.Library, domain, Array.Empty<string>());
    }

    /// <summary>
    /// Creates the owner that is one of several input projects.
    /// </summary>
    /// <param name="candidates">The names of the projects.</param>
    /// <returns>The owner.</returns>
    public static ExtensionOwner Ambiguous(IReadOnlyList<string> candidates)
    {
        return new ExtensionOwner(ExtensionOwnerKind.Ambiguous, null, candidates);
    }
}
