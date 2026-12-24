// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveJob.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.ViewModels;

/// <summary>
/// FL: a job that owns a live plural of its progress, which a converter returns.
/// </summary>
public sealed class LiveJob
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LiveJob"/> class.
    /// </summary>
    /// <param name="files">The number of files.</param>
    public LiveJob(long files)
    {
        this.Progress = LN("{0} file", "{0} files", files);
    }

    /// <summary>
    /// Gets the progress.
    /// </summary>
    public LocalizedPlural Progress { get; }
}
