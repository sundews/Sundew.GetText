// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProcessResult.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Gettext;

/// <summary>
/// The end of a process run.
/// </summary>
/// <param name="ExitCode">The exit code; -1 when the process timed out.</param>
/// <param name="Output">The standard output.</param>
/// <param name="Error">The standard error.</param>
/// <param name="TimedOut">Whether the process was killed after the timeout.</param>
internal sealed record ProcessResult(int ExitCode, string Output, string Error, bool TimedOut);
