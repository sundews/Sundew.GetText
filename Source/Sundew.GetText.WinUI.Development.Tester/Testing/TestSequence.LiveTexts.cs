// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestSequence.LiveTexts.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Testing;

using System.Threading.Tasks;
using Sundew.GetText.WinUI.Development.Tester.Converters;
using Sundew.GetText.WinUI.Development.Tester.ViewModels;

/// <content>
/// Checks of followed live texts (FL5-FL11): replacing the bound live texts follows the new ones only, and a change on a worker thread is
/// followed too.
/// </content>
internal sealed partial class TestSequence
{
    private static string LiveTexts(string signedIn, string files, string status)
    {
        // The order of ValuesPage.ReadLiveTexts: the Value, the Converter, 'Status: {0}', and the Setter elements (the Value, the Converter).
        return $"{signedIn}|{files}|{status}|{signedIn}|{files}";
    }

    private async Task CheckLiveTexts()
    {
        // The converter's calls show whether an element with a Converter translated again, which a text alone cannot show. WinUI has no
        // per-element signal, so a Value element shows only its text.
        var values = this.window.ValuesView;
        SetCulture(English);
        await Delay(200);
        var firstSignedIn = this.viewModel.SignedIn;
        var firstJob = this.viewModel.ActiveJob;
        var signedIn = MainViewModel.CreateSignedIn("erin");
        var job = new LiveJob(7);
        this.viewModel.SignedIn = signedIn;
        this.viewModel.ActiveJob = job;
        await Delay(200);
        this.runner.Check("FL5", "replacing the bound object shows its live texts", values.ReadLiveTexts, LiveTexts("Signed in as erin", "7 files", "Status: Signed in as erin"));

        var calls = JobProgressConverter.Calls;
        firstSignedIn[0] = "mallory";
        firstJob.Progress.Count = 9;
        await Delay(200);
        var text = values.ReadLiveTexts();
        var expected = LiveTexts("Signed in as erin", "7 files", "Status: Signed in as erin");
        var conversions = JobProgressConverter.Calls - calls;
        this.runner.Check("FL6", "the replaced live texts change: the elements keep their texts and no converter runs", text == expected && conversions == 0, $"{text}; {conversions} conversions");

        calls = JobProgressConverter.Calls;
        signedIn[0] = "frank";
        job.Progress.Count = 1;
        await Delay(200);
        text = values.ReadLiveTexts();
        expected = LiveTexts("Signed in as frank", "1 file", "Status: Signed in as frank");
        conversions = JobProgressConverter.Calls - calls;
        this.runner.Check("FL7", "the new live texts change: the elements follow them", text == expected && conversions > 0, $"{text}; {conversions} conversions");

        SetCulture(Danish);
        await Delay(400);
        this.runner.Check("FL8", "a language change after the replacement", values.ReadLiveTexts, LiveTexts("Logget ind som frank", "1 fil", "Tilstand: Logget ind som frank"));
        await Task.Run(() =>
        {
            signedIn[0] = "grace";
            job.Progress.Count = 3;
        }).ConfigureAwait(true);
        await Delay(400);
        this.runner.Check("FL9", "the live texts change on a worker thread", values.ReadLiveTexts, LiveTexts("Logget ind som grace", "3 filer", "Tilstand: Logget ind som grace"));

        // The first live texts, changed while they were not shown, are followed again when they are bound again.
        SetCulture(English);
        this.viewModel.SignedIn = firstSignedIn;
        this.viewModel.ActiveJob = firstJob;
        firstSignedIn[0] = "bob";
        firstJob.Progress.Count = 5;
        await Delay(300);
        this.runner.Check("FL10", "the first live texts are bound again and followed", values.ReadLiveTexts, LiveTexts("Signed in as bob", "5 files", "Status: Signed in as bob"));
    }

    private async Task CheckSharedLiveTextAfterCollection()
    {
        // FL11: the shared live texts outlived the removed controls that followed them, and still reach the elements that are shown.
        this.viewModel.SignedIn[0] = "heidi";
        this.viewModel.ActiveJob.Progress.Count = 4;
        await Delay(200);
        this.runner.Check("FL11", "after a full GC: a live text that removed controls followed still updates the shown elements", this.window.ValuesView.ReadLiveTexts, LiveTexts("Signed in as heidi", "4 files", "Status: Signed in as heidi"));
        this.viewModel.SignedIn[0] = "bob";
        this.viewModel.ActiveJob.Progress.Count = 5;
        await Delay(200);
    }
}
