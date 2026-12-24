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
/// Flows and tests that switch their own manager at the same time do not affect each other.
/// </summary>
public class ParallelIsolationTest
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static readonly Partner Danish = new();
    private static readonly Partner French = new();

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
        await CheckBesidePartner(Cultures.Danish, Danish, French, () =>
        {
            LocalizationManager.Current.Culture.Should().BeSameAs(Cultures.Danish);
            L("Open").Text.Should().Be("Åbn");
        });
    }

    [Test]
    public async Task GlobalHook_When_ThisTestSwitchesToFrench_Then_ThePartnerTestsDanishDoesNotReachIt()
    {
        await CheckBesidePartner(Cultures.French, French, Danish, () =>
        {
            LocalizationManager.Current.Culture.Should().BeSameAs(Cultures.French);
            L("Open").Text.Should().Be("Ouvrir");
        });
    }

    private static string Switch(Barrier barrier, string first, string second)
    {
        using var scope = new LocalizationManager(Cultures.Get(first)).Use();
        var open = L("Open");
        var count = 1;
        var files = LN($"{count} file", $"{count} files", count);
        var openBefore = open.Text;
        var filesBefore = files.Text;
        Rendezvous(barrier, "created");

        LocalizationManager.Current.Culture = Cultures.Get(second);
        Rendezvous(barrier, "switched");

        LocalizationManager.Current.Culture.Name.Should().Be(second);
        return $"{first}→{second}: {openBefore} then {open.Text}, {filesBefore} then {files.Text}";
    }

    private static void Rendezvous(Barrier barrier, string step)
    {
        if (!barrier.SignalAndWait(Timeout))
        {
            throw new TimeoutException($"Not every flow reached the step '{step}' within {Timeout.TotalSeconds} s.");
        }
    }

    private static async Task CheckBesidePartner(CultureInfo culture, Partner self, Partner partner, Action check)
    {
        // Two rendezvous: the partner has switched its culture before this test checks, and it stays in its test (its scope open) until this
        // test has checked. With only the first one, a partner that came and went (the runner ran the tests apart) still counted as arrived,
        // and the later test passed without anything switching beside it.
        LocalizationManager.Current.Culture = culture;
        await Meet(self.Arrived, partner.Arrived, "did not run at the same time", "a filter selected one test, or the runner ran them apart");
        check();
        await Meet(self.Checked, partner.Checked, "did not finish its checks", "it failed, or the runner ran the tests apart");
    }

    private static async Task Meet(TaskCompletionSource<bool> self, TaskCompletionSource<bool> partner, string what, string why)
    {
        self.TrySetResult(true);
        var completed = await Task.WhenAny(partner.Task, Task.Delay(Timeout));
        if (completed != partner.Task)
        {
            Skip.Test($"The partner test {what} within {Timeout.TotalSeconds} s ({why}).");
        }
    }

    private sealed class Partner
    {
        public TaskCompletionSource<bool> Arrived { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource<bool> Checked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
