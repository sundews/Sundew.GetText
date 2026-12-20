// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConcurrencyTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Texts created and read while the language changes end on the last language (design 5.4: every handler recomputes from the newest state).
/// </summary>
[NotInParallel("CatalogRefresh")]
public class ConcurrencyTest
{
    private const int Switches = 100;
    private const int Readers = 4;
    private const int TextsPerReader = 1_000;

    [Test]
    public async Task Culture_When_SwitchedWhileOtherThreadsCreateAndReadTexts_Then_EveryTextShowsTheLastCulture()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var cultures = new[] { Cultures.Danish, Cultures.French, Cultures.German, Cultures.Russian };
        var texts = new ConcurrentBag<LocalizedText>();
        var lastNotified = new ConcurrentDictionary<LocalizedText, string>();
        using var stop = new CancellationTokenSource();

        var readers = Enumerable.Range(0, Readers).Select(reader => Task.Run(() =>
        {
            var created = new List<LocalizedText>(TextsPerReader);
            for (var i = 0; !stop.IsCancellationRequested || i == 0; i++)
            {
                if (created.Count == TextsPerReader)
                {
                    // Bounded, so a slow switcher cannot make the readers fill the memory; keep reading meanwhile.
                    _ = created[i % TextsPerReader].Value;
                    continue;
                }

                var text = manager.Text(Texts.Domain, "Open");
                if (i % 2 == 0)
                {
                    text.PropertyChanged += (_, _) => lastNotified[text] = text.Value;
                }

                _ = text.Value;
                created.Add(text);
                texts.Add(text);
            }
        })).ToArray();

        var switcher = Task.Run(() =>
        {
            for (var i = 1; i <= Switches; i++)
            {
                manager.Culture = cultures[i % cultures.Length];
            }
        });
        await switcher;
        await stop.CancelAsync();
        await Task.WhenAll(readers);

        var last = manager.Culture;
        last.Should().BeSameAs(cultures[Switches % cultures.Length]);
        var expected = manager.GetString(Texts.Domain, "Open");
        texts.Should().OnlyContain(x => x.Value == expected);
        lastNotified.Values.Should().OnlyContain(x => x == expected);
    }
}
