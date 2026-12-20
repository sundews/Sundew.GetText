// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SgxDiagnosticLevel.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction;

/// <summary>
/// The level of an <see cref="SgxDiagnostic"/>.
/// </summary>
internal enum SgxDiagnosticLevel
{
    /// <summary>What sgx assumed; written with <c>--verbose</c> only.</summary>
    Info,

    /// <summary>A text that may be missing or wrong in the .pot.</summary>
    Warning,

    /// <summary>A text that cannot be extracted; <c>sgx extract</c> exits with 1.</summary>
    Error,
}
