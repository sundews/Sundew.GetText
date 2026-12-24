// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OneShotCostTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Measures what a live translation used once as a string costs against a plain lookup. It subscribes only when something listens,
/// because subscribing at once cost about 750 ns per one-shot use against 21 ns for a plain lookup. Prints the numbers and asserts nothing.
/// </summary>
/// <remarks>
/// Run it explicitly: dotnet test --project Sundew.GetText.Tests/Sundew.GetText.Tests.csproj -c Release -f net10.0 -- --treenode-filter "/*/*/OneShotCostTest/*".
/// </remarks>
public class OneShotCostTest
{
    private const int Iterations = 1_000_000;
    private const int Rounds = 7;

    [Test]
    [Explicit]
    public void Measure()
    {
        var domain = "Test." + Guid.NewGuid().ToString("N");
        LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn"));
        var manager = new LocalizationManager(CultureInfo.GetCultureInfo("da-DK"));

        // Warm up both paths, including the catalog load.
        Lookup(manager, domain, 10_000);
        LiveAsString(manager, domain, 10_000);

        // The rounds alternate and the best of each is kept, so that load from other processes affects both paths alike.
        var (lookupTime, lookupBytes) = (double.MaxValue, 0d);
        var (liveTime, liveBytes) = (double.MaxValue, 0d);
        for (var round = 0; round < Rounds; round++)
        {
            var lookup = Run(() => Lookup(manager, domain, Iterations));
            var live = Run(() => LiveAsString(manager, domain, Iterations));
            (lookupTime, lookupBytes) = lookup.Nanoseconds < lookupTime ? lookup : (lookupTime, lookupBytes);
            (liveTime, liveBytes) = live.Nanoseconds < liveTime ? live : (liveTime, liveBytes);
        }

        Console.WriteLine($"GetString(domain, \"Open\"):          {lookupTime:F1} ns, {lookupBytes:F0} B per call");
        Console.WriteLine($"string s = Text(domain, \"Open\"):    {liveTime:F1} ns, {liveBytes:F0} B per call");
        Console.WriteLine($"ratio: {liveTime / lookupTime:F2} (best of {Rounds} rounds of {Iterations} calls)");
    }

    private static (double Nanoseconds, double Bytes) Run(Func<int> action)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        var stopwatch = Stopwatch.StartNew();
        action();
        stopwatch.Stop();
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        return (stopwatch.Elapsed.TotalMilliseconds * 1_000_000 / Iterations, (double)bytes / Iterations);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Lookup(LocalizationManager manager, string domain, int iterations)
    {
        var length = 0;
        for (var i = 0; i < iterations; i++)
        {
            length += manager.GetString(domain, "Open").Length;
        }

        return length;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int LiveAsString(LocalizationManager manager, string domain, int iterations)
    {
        var length = 0;
        for (var i = 0; i < iterations; i++)
        {
            string text = manager.Text(domain, "Open");
            length += text.Length;
        }

        return length;
    }
}
