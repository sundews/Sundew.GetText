// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SgxRunResult.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Infrastructure;

/// <summary>
/// The end of an in-process sgx run.
/// </summary>
/// <param name="ExitCode">The exit code.</param>
/// <param name="Output">What sgx printed to standard output.</param>
/// <param name="Error">What sgx printed to standard error.</param>
internal sealed record SgxRunResult(int ExitCode, string Output, string Error)
{
    /// <summary>
    /// Gets both outputs, for assertion messages.
    /// </summary>
    public string All => this.Output + "\n" + this.Error;
}
