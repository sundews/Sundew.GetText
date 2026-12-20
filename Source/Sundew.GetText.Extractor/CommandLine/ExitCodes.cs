// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExitCodes.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.CommandLine;

/// <summary>
/// The exit codes of sgx.
/// </summary>
internal static class ExitCodes
{
    /// <summary>Success; also "nothing to do".</summary>
    public const int Success = 0;

    /// <summary>Findings: extraction errors, or <c>--check</c> found a file that would change.</summary>
    public const int Findings = 1;

    /// <summary>A usage or input error: bad arguments, or a file that cannot be read or parsed.</summary>
    public const int Usage = 2;

    /// <summary>GNU gettext's tools were not found.</summary>
    public const int GettextNotFound = 3;

    /// <summary>A gettext tool failed unexpectedly.</summary>
    public const int GettextFailed = 4;
}
