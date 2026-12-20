// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AvaloniaUi.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

using System;
using System.Threading;
using System.Threading.Tasks;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Threading;

/// <summary>
/// Runs test bodies on the UI thread of one headless Avalonia session for the whole test assembly, and shows controls in a window.
/// </summary>
public static class AvaloniaUi
{
    private static readonly Lazy<HeadlessUnitTestSession> Session = new(() => HeadlessUnitTestSession.StartNew(typeof(TestApp)));

    /// <summary>
    /// Runs a test body on the UI thread.
    /// </summary>
    /// <param name="body">The body.</param>
    /// <returns>A task.</returns>
    public static Task Run(Func<Task> body)
    {
        return Session.Value.Dispatch(
            async () =>
            {
                await body();
                return true;
            },
            CancellationToken.None);
    }

    /// <summary>
    /// Runs a synchronous test body on the UI thread.
    /// </summary>
    /// <param name="body">The test body.</param>
    /// <returns>A task.</returns>
    public static Task Run(Action body)
    {
        return Session.Value.Dispatch(body, CancellationToken.None);
    }

    /// <summary>
    /// Shows a control in a window and lets it lay out, so templates are applied and bindings run.
    /// </summary>
    /// <typeparam name="T">The control type.</typeparam>
    /// <param name="control">The control to show.</param>
    /// <returns>The shown control.</returns>
    public static T Show<T>(T control)
        where T : Control
    {
        var window = new Window { Content = control, Width = 600, Height = 800 };
        window.Show();
        Pump();
        return control;
    }

    /// <summary>
    /// Closes the window that shows a control.
    /// </summary>
    /// <param name="control">The control.</param>
    public static void Close(Control control)
    {
        (TopLevel.GetTopLevel(control) as Window)?.Close();
        Pump();
    }

    /// <summary>
    /// Runs the queued work of the UI thread: posted updates, bindings and layout.
    /// </summary>
    public static void Pump()
    {
        Dispatcher.UIThread.RunJobs();
    }
}
