// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MainWindow.axaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester;

using System;
using global::Avalonia.Controls;
using global::Avalonia.Threading;
using Sundew.GetText.Avalonia.Development.Tester.Testing;
using Sundew.GetText.Avalonia.Development.Tester.ViewModels;

/// <summary>
/// The tester's window: the views with the cases and a host for the lifetime checks. The checks start when the window has opened.
/// </summary>
public partial class MainWindow : Window
{
    private bool started;

    public MainWindow()
    {
        this.DataContext = MainViewModel.Shared;
        this.InitializeComponent();
        this.Opened += this.OnOpened;
    }

    internal void Register(CheckRunner runner)
    {
        runner.Phased("A8", "Window.Title", () => this.Title, Expect.Constant("Tester window", "Testvindue", "Testfenster"));
    }

    private void OnOpened(object? sender, EventArgs e)
    {
        if (this.started)
        {
            return;
        }

        this.started = true;
        Dispatcher.UIThread.Post(this.Run, DispatcherPriority.Background);
    }

    private async void Run()
    {
        int failed;
        try
        {
            failed = await new TestSequence(this).RunAsync();
        }
        catch (Exception exception)
        {
            CheckLog.Write("FAIL X0 the test sequence threw: " + exception);
            failed = 1;
        }

        CheckLog.Write("DONE");
        if (!TestSequence.KeepOpen)
        {
            Environment.Exit(failed == 0 ? 0 : 1);
        }
    }
}
