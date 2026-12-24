// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogLoadFailed.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;

/// <summary>
/// The data of <see cref="LocalizationManager.CatalogLoadFailed"/>, raised when a catalog source throws while it loads the catalog of a domain for a
/// culture. The texts of that catalog are not translated, and the lookups and live translations that use it carry on with the msgid; only when
/// a .po file that is followed is saved with an error do they keep the texts they had. It is also raised when a source throws while it is asked for
/// the cultures it has.
/// </summary>
/// <param name="Domain">The catalog domain.</param>
/// <param name="CultureName">The culture name the source was asked for, such as fr-CA or fr (one of the names of the fallback chain), or empty when it was asked for the cultures it has.</param>
/// <param name="Source">The source that failed.</param>
/// <param name="Exception">The exception it threw, such as a <see cref="Loaders.CatalogLoadingException"/> for a corrupt file or an unknown charset.</param>
public sealed record CatalogLoadFailed(string Domain, string CultureName, ICatalogSource Source, Exception Exception);
