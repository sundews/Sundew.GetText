// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MainWindow.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Development.Tester;

using System;
using System.Windows;
using Sundew.GetText.Wpf.Development.Tester.Testing;
using Sundew.GetText.Wpf.Development.Tester.ViewModels;

/// <summary>
/// The tester's window: the views with the cases, a host for XamlReader elements and a host for the lifetime checks. The checks start
/// when the window has rendered.
/// </summary>
public partial class MainWindow : Window
{
    private bool started;

    public MainWindow()
    {
        this.DataContext = MainViewModel.Shared;
        this.InitializeComponent();
        this.ContentRendered += this.OnContentRendered;
    }

    internal void Register(CheckRunner runner)
    {
        runner.Phased("A8", "Window.Title", () => this.Title, Expect.Constant("Tester window", "Testvindue", "Testfenster"));
    }

    private async void OnContentRendered(object? sender, EventArgs e)
    {
        if (this.started)
        {
            return;
        }

        this.started = true;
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
