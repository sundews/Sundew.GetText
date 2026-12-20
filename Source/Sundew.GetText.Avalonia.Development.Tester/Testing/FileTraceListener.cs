// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FileTraceListener.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.Testing;

using System;
using System.Diagnostics;
using System.IO;

/// <summary>
/// Writes what Sundew.GetText traces (warnings about texts it translates once, unknown XAML files and so on) to trace.txt next to the exe.
/// </summary>
public sealed class FileTraceListener : TraceListener
{
    private static readonly string TracePath = Path.Combine(AppContext.BaseDirectory, "trace.txt");
    private readonly object gate = new object();

    public FileTraceListener()
    {
        File.WriteAllText(TracePath, string.Empty);
    }

    public override void Write(string? message)
    {
        lock (this.gate)
        {
            File.AppendAllText(TracePath, message);
        }
    }

    public override void WriteLine(string? message)
    {
        this.Write(message + Environment.NewLine);
    }
}
