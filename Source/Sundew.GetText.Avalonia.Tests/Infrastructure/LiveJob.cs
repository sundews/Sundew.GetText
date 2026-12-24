// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveJob.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

/// <summary>
/// A job that owns a live plural of its progress.
/// </summary>
public sealed class LiveJob
{
    public LiveJob(long files)
    {
        this.Progress = LocalizationManager.Default.Plural(LiveViewModel.Domain, "{0} file", "{0} files", files);
    }

    public LocalizedPlural Progress { get; }
}
