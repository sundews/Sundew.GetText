// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveViewModel.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

/// <summary>
/// A view model whose values are live texts, as a view model that translates in C# has them.
/// </summary>
public sealed class LiveViewModel : INotifyPropertyChanged
{
    /// <summary>The domain of the texts.</summary>
    public const string Domain = "AvLive";

    private LocalizedFormat signedIn;
    private LiveJob job;

    public LiveViewModel(string user, long files)
    {
        this.signedIn = CreateSignedIn(user);
        this.job = new LiveJob(files);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public LocalizedFormat SignedIn
    {
        get => this.signedIn;
        set => this.Set(ref this.signedIn, value);
    }

    public LiveJob Job
    {
        get => this.job;
        set => this.Set(ref this.job, value);
    }

    public List<LiveViewModel> Rows { get; } = new();

    public static LocalizedFormat CreateSignedIn(string user)
    {
        var signedIn = LocalizationManager.Default.Format(Domain, "Signed in as {0}");
        signedIn[0] = user;
        return signedIn;
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        field = value;
        this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
