// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MainViewModel.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.ViewModels;

/// <summary>
/// The values the tester's XAML binds; <see cref="ChangeValues"/> moves them to the values of the phase after the language switch.
/// </summary>
[WinRT.GeneratedBindableCustomProperty]
public sealed partial class MainViewModel : Observable
{
    private int done = 3;
    private int total = 10;
    private int fileCount = 2;
    private string userName = "alice";
    private string itemName = "Apple";
    private decimal price = 1234.5m;
    private JobStatus status = JobStatus.InProgress;
    private Shade shade = Shade.Dark;
    private int? nullableCount;
    private LocalizedFormat signedIn = CreateSignedIn("alice");
    private LiveJob activeJob = new LiveJob(2);

    public static MainViewModel Shared { get; } = new MainViewModel();

    public int Done
    {
        get => this.done;
        set => this.Set(ref this.done, value);
    }

    public int Total
    {
        get => this.total;
        set => this.Set(ref this.total, value);
    }

    public int FileCount
    {
        get => this.fileCount;
        set => this.Set(ref this.fileCount, value);
    }

    public string UserName
    {
        get => this.userName;
        set => this.Set(ref this.userName, value);
    }

    public string ItemName
    {
        get => this.itemName;
        set => this.Set(ref this.itemName, value);
    }

    public decimal Price
    {
        get => this.price;
        set => this.Set(ref this.price, value);
    }

    public JobStatus Status
    {
        get => this.status;
        set => this.Set(ref this.status, value);
    }

    public JobStatus FinishedStatus => JobStatus.Finished;

    public int? NullableCount
    {
        get => this.nullableCount;
        set => this.Set(ref this.nullableCount, value);
    }

    public Shade Shade
    {
        get => this.shade;
        set => this.Set(ref this.shade, value);
    }

    /// <summary>
    /// Gets a live text that is bound as a Value (W1, W3): its count changes with the values.
    /// </summary>
    public LocalizedPlural Progress { get; } = LN("{0} file", "{0} files", 2);

    /// <summary>
    /// Gets a job whose live progress a converter returns (W2).
    /// </summary>
    public LiveJob Job { get; } = new LiveJob();

    /// <summary>
    /// Gets or sets a live text that is bound as a Value (FL): its value changes by index, and the checks replace it.
    /// </summary>
    public LocalizedFormat SignedIn
    {
        get => this.signedIn;
        set => this.Set(ref this.signedIn, value);
    }

    /// <summary>
    /// Gets or sets a job whose live progress a converter returns (FL); the checks replace it.
    /// </summary>
    public LiveJob ActiveJob
    {
        get => this.activeJob;
        set => this.Set(ref this.activeJob, value);
    }

    /// <summary>
    /// Creates a live 'Signed in as {0}' for a user.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <returns>The live text.</returns>
    public static LocalizedFormat CreateSignedIn(string user)
    {
        var signedIn = LocalizationManager.Current.Format(Domain, "Signed in as {0}");
        signedIn[0] = user;
        return signedIn;
    }

    public void ChangeValues()
    {
        this.Done = 4;
        this.Total = 12;
        this.FileCount = 5;
        this.UserName = "bob";
        this.ItemName = "Pear";
        this.Price = 99.5m;
        this.Status = JobStatus.Waiting;
        this.Shade = Shade.Light;
        this.Progress.Count = 5;
        this.Job.Progress.Count = 5;
        this.SignedIn[0] = "bob";
        this.ActiveJob.Progress.Count = 5;
    }
}
