// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CheckLog.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.Testing;

using System;
using System.IO;
using System.Text;

/// <summary>
/// Writes the tester's lines to stdout (seen when it is redirected; the app is a WinExe) and to results.txt next to the exe, both in UTF-8.
/// </summary>
public static class CheckLog
{
    private static readonly string ResultsPath = Path.Combine(AppContext.BaseDirectory, "results.txt");
    private static readonly object Gate = new object();

    // UTF-8 whatever the console's code page; a WinExe has no console whose encoding could be set.
    private static readonly StreamWriter Output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true };

    public static void Reset()
    {
        lock (Gate)
        {
            File.WriteAllText(ResultsPath, string.Empty);
        }
    }

    public static void Write(string line)
    {
        lock (Gate)
        {
            Output.WriteLine(line);
            File.AppendAllText(ResultsPath, line + Environment.NewLine);
        }
    }
}
