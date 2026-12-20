// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IProcessRunner.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Gettext;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// Runs a process to its end and captures its output.
/// </summary>
internal interface IProcessRunner
{
    /// <summary>
    /// Runs a process.
    /// </summary>
    /// <param name="fileName">The executable.</param>
    /// <param name="arguments">The arguments, each passed as one argument.</param>
    /// <param name="workingDirectory">The working folder.</param>
    /// <param name="environment">Variables to set, or to remove when the value is <see langword="null"/>.</param>
    /// <param name="timeout">The time after which the process is killed.</param>
    /// <returns>The result.</returns>
    Task<ProcessResult> RunAsync(string fileName, IReadOnlyList<string> arguments, string workingDirectory, IReadOnlyDictionary<string, string?> environment, TimeSpan timeout);
}
