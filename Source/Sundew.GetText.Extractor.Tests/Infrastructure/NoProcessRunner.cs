// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NoProcessRunner.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Sundew.GetText.Extractor.Gettext;

/// <summary>
/// A process runner for runs that must not start a process.
/// </summary>
internal sealed class NoProcessRunner : IProcessRunner
{
    /// <summary>
    /// Gets the instance.
    /// </summary>
    public static NoProcessRunner Instance { get; } = new NoProcessRunner();

    /// <inheritdoc/>
    public Task<ProcessResult> RunAsync(string fileName, IReadOnlyList<string> arguments, string workingDirectory, IReadOnlyDictionary<string, string?> environment, TimeSpan timeout)
    {
        throw new InvalidOperationException("No process may be started: " + fileName);
    }
}
