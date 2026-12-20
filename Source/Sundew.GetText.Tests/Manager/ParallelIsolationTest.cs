// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ParallelIsolationTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Flows and tests that switch their own manager at the same time do not affect each other (the plan's "Parallel tests", design 8.2).
/// </summary>
public class ParallelIsolationTest
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static readonly TaskCompletionSource<bool> DanishArrived = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static readonly TaskCompletionSource<bool> FrenchArrived = new(TaskCreationOptions.RunContinuationsAsynchronously);

    [Test]
    public async Task Use_When_FourFlowsSwitchAtTheSameTime_Then_EachSeesOnlyItsOwnLanguage()
    {
        var switches = new[] { ("da", "fr"), ("fr", "de"), ("de", "en"), ("en", "da") };
        using var barrier = new Barrier(switches.Length);

        var results = await Task.WhenAll(switches.Select(x => Task.Run(() => Switch(barrier, x.Item1, x.Item2))));

        results.Should().Equal(
            "da→fr: Åbn then Ouvrir, 1 fil then 1 fichier",
            "fr→de: Ouvrir then Öffnen, 1 fichier then 1 Datei",
            "de→en: Öffnen then Open, 1 Datei then 1 file",
            "en→da: Open then Åbn, 1 file then 1 fil");
    }

    [Test]
    public async Task GlobalHook_When_ThisTestSwitchesToDanish_Then_ThePartnerTestsFrenchDoesNotReachIt()
    {
        await MeetPartner(Cultures.Danish, DanishArrived, FrenchArrived);

        LocalizationManager.Current.Culture.Should().BeSameAs(Cultures.Danish);
        L("Open").Value.Should().Be("Åbn");
    }

    [Test]
    public async Task GlobalHook_When_ThisTestSwitchesToFrench_Then_ThePartnerTestsDanishDoesNotReachIt()
    {
        await MeetPartner(Cultures.French, FrenchArrived, DanishArrived);

        LocalizationManager.Current.Culture.Should().BeSameAs(Cultures.French);
        L("Open").Value.Should().Be("Ouvrir");
    }

    private static string Switch(Barrier barrier, string first, string second)
    {
        using var scope = new LocalizationManager(Cultures.Get(first)).Use();
        var open = L("Open");
        var count = 1;
        var files = LN($"{count} file", $"{count} files", count);
        var openBefore = open.Value;
        var filesBefore = files.Value;
        Rendezvous(barrier, "created");

        LocalizationManager.Current.Culture = Cultures.Get(second);
        Rendezvous(barrier, "switched");

        LocalizationManager.Current.Culture.Name.Should().Be(second);
        return $"{first}→{second}: {openBefore} then {open.Value}, {filesBefore} then {files.Value}";
    }

    private static void Rendezvous(Barrier barrier, string step)
    {
        if (!barrier.SignalAndWait(Timeout))
        {
            throw new TimeoutException($"Not every flow reached the step '{step}' within {Timeout.TotalSeconds} s.");
        }
    }

    private static async Task MeetPartner(CultureInfo culture, TaskCompletionSource<bool> arrived, TaskCompletionSource<bool> partner)
    {
        LocalizationManager.Current.Culture = culture;
        arrived.TrySetResult(true);
        var completed = await Task.WhenAny(partner.Task, Task.Delay(Timeout));
        if (completed != partner.Task)
        {
            Skip.Test($"The partner test did not run at the same time within {Timeout.TotalSeconds} s (a filter selected one test, or the runner ran them apart).");
        }
    }
}
