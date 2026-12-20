// --------------------------------------------------------------------------------------------------------------------
// <copyright file="App.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Development.Tester;

using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Windows;
using Sundew.GetText.Wpf.Development.Tester.Testing;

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
        this.DispatcherUnhandledException += (_, e) =>
        {
            CheckLog.Write("UNHANDLED " + e.Exception);
            TestSequence.UnhandledCount++;
            e.Handled = true;
        };

        if (!TestSequence.KeepOpen)
        {
            watchdog = new Timer(
                _ =>
                {
                    CheckLog.Write("FAIL W0 the watchdog stopped the tester after 60 s");
                    CheckLog.Write("DONE");
                    System.Environment.Exit(2);
                },
                null,
                WatchdogMilliseconds,
                Timeout.Infinite);
        }
    }
}
