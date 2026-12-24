// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MainViewModel.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.ViewModels;

using System;
using System.Collections.ObjectModel;
using Sundew.GetText.Avalonia.Development.SampleLibrary;
using Sundew.GetText.Avalonia.Development.SampleLibraryWithoutGenerator;

/// <summary>
/// The values the checks bind to. <see cref="ChangeValues"/> moves them to the da-changed phase, <see cref="Reset"/> back to the start.
/// </summary>
public sealed class MainViewModel : Observable, ILibraryModel, IRawModel
{
    private string userName = "Carol";
    private decimal balance = 1234.5m;
    private int fileCount = 3;
    private int count = 2;
    private int done = 3;
    private int total = 10;
    private JobStatus status = JobStatus.InProgress;
    private Shade shade = Shade.Dark;
    private bool isBusy = true;
    private int? nullableCount;
    private DateTime date = FirstDate;
    private LocalizedFormat signedIn;
    private LiveJob job;

    public MainViewModel()
    {
        this.signedIn = this.FirstSignedIn;
        this.job = this.FirstJob;
    }

    /// <summary>
    /// Gets the first value of <see cref="Date"/>, which F8 formats ({1:d}).
    /// </summary>
    public static DateTime FirstDate { get; } = new DateTime(2000, 1, 1);

    public static MainViewModel Shared { get; } = new MainViewModel();

    public string UserName
    {
        get => this.userName;
        set => this.Set(ref this.userName, value);
    }

    public decimal Balance
    {
        get => this.balance;
        set => this.Set(ref this.balance, value);
    }

    public int FileCount
    {
        get => this.fileCount;
        set => this.Set(ref this.fileCount, value);
    }

    public int Count
    {
        get => this.count;
        set => this.Set(ref this.count, value);
    }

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

    public JobStatus Status
    {
        get => this.status;
        set => this.Set(ref this.status, value);
    }

    public Shade Shade
    {
        get => this.shade;
        set => this.Set(ref this.shade, value);
    }

    public bool IsBusy
    {
        get => this.isBusy;
        set => this.Set(ref this.isBusy, value);
    }

    public int? NullableCount
    {
        get => this.nullableCount;
        set => this.Set(ref this.nullableCount, value);
    }

    public DateTime Date
    {
        get => this.date;
        set => this.Set(ref this.date, value);
    }

    /// <summary>
    /// Gets or sets a live text that is bound as a Value (FL): its value changes by index.
    /// </summary>
    public LocalizedFormat SignedIn
    {
        get => this.signedIn;
        set => this.Set(ref this.signedIn, value);
    }

    /// <summary>
    /// Gets or sets a job whose live progress a converter returns (FL).
    /// </summary>
    public LiveJob Job
    {
        get => this.job;
        set => this.Set(ref this.job, value);
    }

    public SubModel Sub { get; } = new SubModel();

    public ObservableCollection<Row> Rows { get; } = new ObservableCollection<Row> { new Row("Alpha"), new Row("Beta") };

    private LocalizedFormat FirstSignedIn { get; } = CreateSignedIn("Carol");

    private LiveJob FirstJob { get; } = new LiveJob(2);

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
        this.UserName = "Dave";
        this.Balance = 99.25m;
        this.FileCount = 1;
        this.Count = 5;
        this.Done = 4;
        this.Total = 12;
        this.Status = JobStatus.Done;
        this.Shade = Shade.Light;
        this.IsBusy = false;
        this.Date = FirstDate.AddDays(7);
        this.Rows.Add(new Row("Gamma"));
        this.SignedIn[0] = "Dave";
        this.Job.Progress.Count = 5;
    }

    public void Reset()
    {
        this.UserName = "Carol";
        this.Balance = 1234.5m;
        this.FileCount = 3;
        this.Count = 2;
        this.Done = 3;
        this.Total = 10;
        this.Status = JobStatus.InProgress;
        this.Shade = Shade.Dark;
        this.IsBusy = true;
        this.NullableCount = null;
        this.Date = FirstDate;
        while (this.Rows.Count > 2)
        {
            this.Rows.RemoveAt(this.Rows.Count - 1);
        }

        this.SignedIn = this.FirstSignedIn;
        this.FirstSignedIn[0] = "Carol";
        this.Job = this.FirstJob;
        this.FirstJob.Progress.Count = 2;
    }
}
