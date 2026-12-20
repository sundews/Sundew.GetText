// --------------------------------------------------------------------------------------------------------------------
// <copyright file="App.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester;

using System.Diagnostics;
using System.Globalization;
using Microsoft.UI.Xaml;
using Sundew.GetText.WinUI.Development.Tester.Testing;

public partial class App : Application
{
    private MainWindow? window;

    public App()
    {
        Trace.Listeners.Add(new FileTraceListener());

        // A2 and P1 read the typed target property count and the Identify timings, which are kept only while measuring.
        Sundew.GetText.Xaml.ArgumentNames.IsMeasuring = true;

        // The checks start in English, whatever the machine's language.
        LocalizationManager.Default.Culture = CultureInfo.GetCultureInfo("en-US");
        this.InitializeComponent();
        this.UnhandledException += (_, e) =>
        {
            CheckLog.Write("UNHANDLED " + e.Exception);
            e.Handled = true;
        };
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        this.window = new MainWindow();
        this.window.Activate();
    }
}
