// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CheckRunner.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Testing;

using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// Runs the checks and prints <c>PASS id name: value</c> or <c>FAIL id name: expected [..] but was [..]</c>.
/// </summary>
/// <remarks>
/// A phased check is read in each of the four phases: <c>en</c>, <c>da</c>, <c>da-changed</c> (after the bound values changed) and
/// <c>en-again</c>.
/// </remarks>
public sealed class CheckRunner
{
    public static readonly string[] PhaseNames = { "en", "da", "da-changed", "en-again" };

    private readonly List<(string Id, string Name, Func<object?> Read, string[] Expected)> phased = new List<(string, string, Func<object?>, string[])>();

    public int Passed { get; private set; }

    public int Failed { get; private set; }

    public void Phased(string id, string name, Func<object?> read, string english, string danish)
    {
        this.Phased(id, name, read, english, danish, danish, english);
    }

    public void Phased(string id, string name, Func<object?> read, string english, string danish, string danishChanged, string englishAgain)
    {
        this.phased.Add((id, name, read, new[] { english, danish, danishChanged, englishAgain }));
    }

    public void Phased(string id, string name, Func<object?> read, string[] expected)
    {
        if (expected.Length != PhaseNames.Length)
        {
            throw new ArgumentException($"{id} needs {PhaseNames.Length} expected values.", nameof(expected));
        }

        this.phased.Add((id, name, read, expected));
    }

    public void RunPhase(int phase)
    {
        foreach (var (id, name, read, expected) in this.phased)
        {
            this.Check(id + "/" + PhaseNames[phase], name, Read(read), expected[phase]);
        }
    }

    public void Check(string id, string name, Func<object?> read, string expected)
    {
        this.Check(id, name, Read(read), expected);
    }

    public void Check(string id, string name, string actual, string expected)
    {
        if (string.Equals(actual, expected, StringComparison.Ordinal))
        {
            this.Passed++;
            CheckLog.Write($"PASS {id} {name}: {actual}");
        }
        else
        {
            this.Failed++;
            CheckLog.Write($"FAIL {id} {name}: expected [{expected}] but was [{actual}]");
        }
    }

    public void Check(string id, string name, bool condition, string detail)
    {
        if (condition)
        {
            this.Passed++;
            CheckLog.Write($"PASS {id} {name}: {detail}");
        }
        else
        {
            this.Failed++;
            CheckLog.Write($"FAIL {id} {name}: {detail}");
        }
    }

    public void Fail(string id, string name, string detail)
    {
        this.Check(id, name, false, detail);
    }

    public void Info(string text)
    {
        CheckLog.Write("INFO " + text);
    }

    public void WriteTotal()
    {
        CheckLog.Write($"TOTAL {this.Passed} passed, {this.Failed} failed");
    }

    private static string Read(Func<object?> read)
    {
        try
        {
            var value = read();
            return value switch
            {
                null => "<null>",
                IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString() ?? "<null>",
            };
        }
        catch (Exception exception)
        {
            return "THREW " + exception.GetType().Name + ": " + exception.Message;
        }
    }
}
