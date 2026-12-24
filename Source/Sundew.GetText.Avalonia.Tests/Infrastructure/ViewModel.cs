// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ViewModel.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

/// <summary>
/// A view model with the values the tests bind.
/// </summary>
public sealed class ViewModel : INotifyPropertyChanged
{
    private int done;
    private int total;
    private int fileCount;
    private decimal balance;
    private string? userName;
    private JobState state;
    private object? amount;

    public event PropertyChangedEventHandler? PropertyChanged;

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

    public decimal Balance
    {
        get => this.balance;
        set => this.Set(ref this.balance, value);
    }

    public string? UserName
    {
        get => this.userName;
        set => this.Set(ref this.userName, value);
    }

    public JobState State
    {
        get => this.state;
        set => this.Set(ref this.state, value);
    }

    public object? Amount
    {
        get => this.amount;
        set => this.Set(ref this.amount, value);
    }

    public ViewModel Sub => this;

    public bool IsDone => true;

    public Task<string> Title => Task.FromResult("Dune");

    public Task<ViewModel> Later => Task.FromResult(this);

    public Task<List<string[]>> Pages => Task.FromResult(new List<string[]>());

    public IObservable<int> Progress { get; } = new SingleValue(3);

    public List<string> Names { get; } = new();

    public List<Row> Rows { get; } = new() { new Row("Alpha"), new Row("Beta", 2) };

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        field = value;
        this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private sealed class SingleValue(int value) : IObservable<int>, IDisposable
    {
        public IDisposable Subscribe(IObserver<int> observer)
        {
            observer.OnNext(value);
            return this;
        }

        public void Dispose()
        {
        }
    }
}
