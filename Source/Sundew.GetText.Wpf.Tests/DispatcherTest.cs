// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DispatcherTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Threading;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using Sundew.GetText.Wpf.Tests.Infrastructure;
using TUnit.Core;
using TUnit.Core.Executors;

/// <summary>
/// A UI thread of its own, as an app with a window per thread has: its texts follow the language whenever its dispatcher runs.
/// </summary>
[NotInParallel]
[TestExecutor<STAThreadExecutor>]
public class DispatcherTest
{
    [Test]
    [Arguments("Open", "Open", "Öffnen", "Ouvrir")]
    [Arguments("'{}{Who} signed in', {sgt:Arg Who, Carol}", "Carol signed in", "Carol angemeldet", "Carol connecté")]
    public async Task Localize_When_TheDispatcherRunsOnlyAfterSwitches_Then_ItShowsTheLatestLanguageAndFollowsLaterSwitches(string extension, string en, string de, string fr)
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs(
            "WpfDispatcher",
            new DictionaryCatalogSource().Add("da", "Open", "Åbn").Add("de", "Open", "Öffnen").Add("fr", "Open", "Ouvrir")
                .Add("da", "{Who} signed in", "{Who} er logget ind").Add("de", "{Who} signed in", "{Who} angemeldet").Add("fr", "{Who} signed in", "{Who} connecté"));
        var texts = new List<string>();
        using var parsed = new ManualResetEventSlim();
        using var pump = new AutoResetEvent(false);
        using var pumped = new AutoResetEvent(false);
        var stop = false;
        var thread = new Thread(() =>
        {
            // The context Dispatcher.Run installs; a window made before it runs has it only when the thread sets it, as WPF advises.
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
            var block = WpfXaml.Parse<TextBlock>("<TextBlock Text=\"{sgt:Localize " + extension + ", Domain=WpfDispatcher}\" />");
            var dispatcher = Dispatcher.CurrentDispatcher;
            dispatcher.Invoke(static () => { }, DispatcherPriority.Background);
            texts.Add(block.Text);
            parsed.Set();
            while (true)
            {
                pump.WaitOne();
                if (Volatile.Read(ref stop))
                {
                    break;
                }

                texts.Add(block.Text);
                dispatcher.Invoke(static () => { }, DispatcherPriority.Background);
                texts.Add(block.Text);
                pumped.Set();
            }

            dispatcher.InvokeShutdown();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        parsed.Wait();

        // Two switches while the dispatcher does not run: the first posts the change, the second finds that post still waiting.
        LanguageScope.Set("da");
        LanguageScope.Set("de");
        pump.Set();
        pumped.WaitOne();

        // A switch after the post ran posts again.
        LanguageScope.Set("fr");
        pump.Set();
        pumped.WaitOne();
        Volatile.Write(ref stop, true);
        pump.Set();
        thread.Join();
        await Task.CompletedTask;

        texts.Should().Equal(en, en, de, de, fr);
    }
}
