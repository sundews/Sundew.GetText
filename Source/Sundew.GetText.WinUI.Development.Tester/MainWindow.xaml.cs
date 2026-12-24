// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MainWindow.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester;

using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Sundew.GetText.WinUI.Development.Tester.Pages;
using Sundew.GetText.WinUI.Development.Tester.Testing;
using Sundew.GetText.WinUI.Development.Tester.ViewModels;

public sealed partial class MainWindow : Window
{
    private bool started;

    public MainWindow()
    {
        this.InitializeComponent();
        this.Title = "Sundew.GetText WinUI tester, catalogs: " + LocalizationManager.Default.CatalogMode;
        this.WindowRoot.Loaded += this.OnLoaded;
    }

    public MainViewModel ViewModel => MainViewModel.Shared;

    internal TextsPage TextsView => this.TextsPage;

    internal ValuesPage ValuesView => this.ValuesPage;

    internal TemplatesPage TemplatesView => this.TemplatesPage;

    internal RecyclePage RecycleView => this.RecyclePage;

    internal StackPanel Dynamic => this.DynamicHost;

    internal StackPanel Leaks => this.LeakHost;

    internal void Register(CheckRunner runner)
    {
        runner.Phased("T10", "TextBlock.Text in a Window", () => this.WindowTitle.Text, "Window title", "Vinduestitel");
        runner.Phased("N9", "Window root (no DependencyObject), the order App.xaml reverses", () => this.WindowNamed.Text, Expect.Changing);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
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
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "keep-open") < 0)
        {
            Environment.Exit(failed == 0 ? 0 : 1);
        }
    }
}
