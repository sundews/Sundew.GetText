// --------------------------------------------------------------------------------------------------------------------
// <copyright file="App.axaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester;

using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using global::Avalonia;
using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Markup.Xaml;
using global::Avalonia.Threading;
using Sundew.GetText.Avalonia.Development.Tester.Testing;

public partial class App : Application
{
    private const int WatchdogMilliseconds = 60000;
    private static Timer? watchdog;

    public App()
    {
        CheckLog.Reset();
        Trace.Listeners.Add(new FileTraceListener());

        // The checks start in English, whatever the machine's language.
        LocalizationManager.Default.Culture = CultureInfo.GetCultureInfo("en-US");
        if (!TestSequence.KeepOpen)
        {
            watchdog = new Timer(
                _ =>
                {
                    CheckLog.Write("FAIL W0 the watchdog stopped the tester after 60 s");
                    CheckLog.Write("DONE");
                    Environment.Exit(2);
                },
                null,
                WatchdogMilliseconds,
                Timeout.Infinite);
        }
    }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            CheckLog.Write("UNHANDLED " + e.Exception);
            TestSequence.UnhandledCount++;
            e.Handled = true;
        };

        if (this.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
