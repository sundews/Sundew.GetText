// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestSequence.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.Testing;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using Sundew.GetText.Avalonia.Development.Tester.Converters;
using Sundew.GetText.Avalonia.Development.Tester.Leak;
using Sundew.GetText.Avalonia.Development.Tester.ViewModels;
using Sundew.GetText.Internal;

/// <summary>
/// The tester's checks, run on the UI thread after the window has opened.
/// </summary>
internal sealed class TestSequence
{
    private const string AppDomain = "Sundew.GetText.Avalonia.Development.Tester";
    private const string RawAssembly = "Sundew.GetText.Avalonia.Development.SampleLibraryWithoutGenerator";
    private const string RawDomain = "Sundew.GetText.Avalonia.Raw";
    private const int LeakCount = 50;
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
    private readonly MainWindow window;
    private readonly CheckRunner runner = new CheckRunner();
    private readonly MainViewModel viewModel = MainViewModel.Shared;
    private IDisposable? lateCatalogs;

    public TestSequence(MainWindow window)
    {
        this.window = window;
    }

    public static bool KeepOpen { get; } = Array.IndexOf(Environment.GetCommandLineArgs(), "keep-open") >= 0;

    /// <summary>
    /// Gets a value indicating whether M1 only reports the JIT instead of failing (for a run of the build output, not the NativeAOT exe).
    /// </summary>
    public static bool AllowJit { get; } = Array.IndexOf(Environment.GetCommandLineArgs(), "allow-jit") >= 0;

    public static int UnhandledCount { get; set; }

    public async Task<int> RunAsync()
    {
        this.runner.Info($"framework={RuntimeInformation.FrameworkDescription} dynamic code supported={RuntimeFeature.IsDynamicCodeSupported} culture={LocalizationManager.Default.Culture.Name}");
        await Settle();
        this.CheckStartup();
        this.window.Register(this.runner);
        this.window.TextsView.Register(this.runner);
        this.window.ValuesView.Register(this.runner);
        this.window.TemplatesView.Register(this.runner);
        this.window.DomainsView.Register(this.runner);
        await Settle();

        this.runner.RunPhase(0);
        var firstReading = this.ReadAllTexts();
        SetCulture(Danish);
        await Settle();
        this.runner.RunPhase(1);
        this.viewModel.ChangeValues();
        await Settle();
        this.runner.RunPhase(2);
        SetCulture(German);
        await Settle();
        this.runner.RunPhase(3);
        SetCulture(English);
        await Settle();
        this.runner.RunPhase(4);

        this.viewModel.Reset();
        await Settle();
        await this.CheckTemplatePriority();
        await this.CheckPluralForms();
        await this.CheckNullCount();
        await this.CheckLiveTexts();
        await this.CheckLateCatalogs();
        await this.CheckCrossThread();
        await this.CheckLifetime();
        await this.CheckSameAsFirstReading(firstReading);
        this.runner.Check("U0", "no unhandled exception", UnhandledCount == 0, $"{UnhandledCount} unhandled");
        this.lateCatalogs?.Dispose();
        this.runner.WriteTotal();
        return this.runner.Failed;
    }

    private static void SetCulture(CultureInfo culture)
    {
        LocalizationManager.Default.Culture = culture;
    }

    private static async Task Settle(int milliseconds = 100)
    {
        await Task.Delay(milliseconds);
        await Dispatcher.UIThread.InvokeAsync(static () => { }, DispatcherPriority.Background);
    }

    private static void CollectFully()
    {
        for (var index = 0; index < 3; index++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        GC.Collect();
    }

    private static string ReadSafely(Func<string?> read)
    {
        try
        {
            return read() ?? "<null>";
        }
        catch (Exception exception)
        {
            return "THREW " + exception.GetType().Name + ": " + exception.Message;
        }
    }

    private static string? TextOf(TextBlock block)
    {
        return block.Inlines is { Count: > 0 } inlines ? inlines.Text : block.Text;
    }

    private static string LiveTexts(string signedIn, string files, string status)
    {
        // The order of ValuesView.ReadLiveTexts: the Value, the Converter, 'Status: {0}', and the setter element's Text and ToolTip.
        return $"{signedIn}|{files}|{status}|{signedIn}|{files}";
    }

    private static string PluralEnglish(int count) => count == 1 ? "1 file" : $"{count} files";

    private static string PluralDanish(int count) => count == 1 ? "1 fil" : $"{count} filer";

    private static string PluralGerman(int count) => count == 1 ? "1 Datei" : $"{count} Dateien";

    private void CheckStartup()
    {
        // PublishAot sets IsDynamicCodeSupported to false for the JIT build too (runtimeconfig.json), so M1b also checks that no managed
        // core library is next to the exe: the NativeAOT publish has none, the self-contained JIT build has one.
        this.runner.Check("M1a", "no dynamic code (RuntimeFeature.IsDynamicCodeSupported)", !RuntimeFeature.IsDynamicCodeSupported, $"IsDynamicCodeSupported={RuntimeFeature.IsDynamicCodeSupported}");
        var coreLibrary = Path.Combine(AppContext.BaseDirectory, "System.Private.CoreLib.dll");
        var isNative = !File.Exists(coreLibrary);
        if (AllowJit && !isNative)
        {
            this.runner.Info("M1b skipped: allow-jit was passed and this run uses the JIT (" + coreLibrary + " exists)");
        }
        else
        {
            this.runner.Check("M1b", "it runs the NativeAOT executable (no managed System.Private.CoreLib.dll next to it)", isNative, isNative ? "native" : coreLibrary + " exists");
        }

        this.runner.Check("X2", "the generated initializer set the application domain", () => XamlDomain.ApplicationDomain, AppDomain);
        this.runner.Check("A9", "the window shows where the texts come from", () => this.window.Mode.Text, "Catalogs: " + LocalizationManager.Default.CatalogMode);
        this.runner.Check("D0", "the library without the Avalonia generator registered its catalogs under its own domain", () => LocalizationManager.TryGetDomain(RawAssembly, out var domain) ? domain : "<none>", RawDomain);
    }

    private async Task CheckTemplatePriority()
    {
        // T5: the template's texts are overridden only while the trigger applies; without it they are live again.
        var card = this.window.TemplatesView.TemplatedHot;
        card.Classes.Remove("hot");
        card.Classes.Remove("warm");
        await Settle();
        this.runner.Check("T5a", "without the trigger classes the template texts show again", () => card.PartText("PART_Text") + "|" + card.PartText("PART_Theme"), "Template text|Template text");
        SetCulture(Danish);
        await Settle();
        this.runner.Check("T5b", "and follow a language switch", () => card.PartText("PART_Text") + "|" + card.PartText("PART_Theme"), "Skabelontekst|Skabelontekst");
        card.Classes.Add("hot");
        card.Classes.Add("warm");
        await Settle();
        this.runner.Check("T5c", "the trigger classes override them again", () => card.PartText("PART_Text") + "|" + card.PartText("PART_Theme"), "OVERRIDE|WARM");
        SetCulture(English);
        await Settle();
        card.Classes.Remove("hot");
        await Settle();
        this.runner.Check("T5d", "back in en without one class", () => card.PartText("PART_Text") + "|" + card.PartText("PART_Theme"), "Template text|WARM");
        card.Classes.Add("hot");
        await Settle();
    }

    private async Task CheckPluralForms()
    {
        var values = this.window.ValuesView;
        foreach (var (culture, name, expected) in new (CultureInfo, string, Func<int, string>)[] { (English, "en", PluralEnglish), (Danish, "da", PluralDanish), (German, "de", PluralGerman) })
        {
            SetCulture(culture);
            foreach (var count in new[] { 0, 1, 2, 5 })
            {
                this.viewModel.FileCount = count;
                await Settle(30);
                this.runner.Check($"P2/{name}/{count}", "plural form for a bound count", () => values.Plural.Text, expected(count));
            }

            foreach (var total in new[] { 1, 10 })
            {
                this.viewModel.Total = total;
                await Settle(30);
                var text = name switch
                {
                    "en" => total == 1 ? "3 of 1 file" : $"3 of {total} files",
                    "da" => total == 1 ? "1 fil, 3 er færdig" : $"{total} filer, 3 er færdige",
                    _ => total == 1 ? "3 von 1 Datei" : $"3 von {total} Dateien",
                };
                this.runner.Check($"P3/{name}/{total}", "named plural form chosen by Count=Total", () => values.PluralByName.Text, text);
            }
        }

        SetCulture(English);
        this.viewModel.Reset();
        await Settle();
    }

    private async Task CheckNullCount()
    {
        // A null count shows nothing, as a binding to null does, or the plural's NullText, which follows the language.
        var values = this.window.ValuesView;
        string Read() => $"[{ReadSafely(() => values.PluralNull.Text)}]|[{ReadSafely(() => values.PluralNullNamed.Text)}]|[{ReadSafely(() => values.PluralNullText.Text)}]";
        SetCulture(English);
        this.viewModel.NullableCount = null;
        await Settle(30);
        this.runner.Check("P9a", "a null count shows nothing (numbered, named) or the NullText", Read, "[]|[]|[No count yet]");
        SetCulture(Danish);
        await Settle();
        this.runner.Check("P9b", "da while the count is null: the NullText follows the language", Read, "[]|[]|[Intet antal endnu]");
        SetCulture(German);
        await Settle();
        this.runner.Check("P9c", "de while the count is null", Read, "[]|[]|[Noch keine Anzahl]");
        SetCulture(English);
        await Settle();
        this.runner.Check("P9d", "en again while the count is null", Read, "[]|[]|[No count yet]");
        this.viewModel.NullableCount = 4;
        await Settle(30);
        this.runner.Check("P9e", "the count after null", Read, "[4 files]|[4 files]|[4 files]");
        this.viewModel.NullableCount = 1;
        await Settle(30);
        this.runner.Check("P9f", "the singular after null", Read, "[1 file]|[1 file]|[1 file]");
        this.viewModel.NullableCount = null;
        await Settle(30);
        this.runner.Check("P9g", "null again: nothing, or the NullText", Read, "[]|[]|[No count yet]");
    }

    private async Task CheckLiveTexts()
    {
        // FL5-FL10: replacing the bound live texts follows the new ones only; the signals (LiveTextSignal.Version) and the converter's calls
        // show whether an element translated again, which a text alone cannot show.
        var values = this.window.ValuesView;
        SetCulture(English);
        await Settle();
        var oldSignedIn = this.viewModel.SignedIn;
        var oldJob = this.viewModel.Job;
        var signedIn = MainViewModel.CreateSignedIn("Erin");
        var job = new LiveJob(7);
        this.viewModel.SignedIn = signedIn;
        this.viewModel.Job = job;
        await Settle(30);
        this.runner.Check("FL5", "replacing the bound object shows its live texts", values.ReadLiveTexts, LiveTexts("Signed in as Erin", "7 files", "Status: Signed in as Erin"));

        var signals = values.ReadLiveSignals();
        var calls = JobProgressConverter.Calls;
        oldSignedIn[0] = "Mallory";
        oldJob.Progress.Count = 9;
        await Settle(30);
        var text = values.ReadLiveTexts();
        var expected = LiveTexts("Signed in as Erin", "7 files", "Status: Signed in as Erin");
        var signalChanges = values.ReadLiveSignals() - signals;
        var conversions = JobProgressConverter.Calls - calls;
        this.runner.Check("FL6", "the replaced live texts change: no element translates again", text == expected && signalChanges == 0 && conversions == 0, $"{text}; {signalChanges} signals, {conversions} conversions");

        signals = values.ReadLiveSignals();
        calls = JobProgressConverter.Calls;
        signedIn[0] = "Frank";
        job.Progress.Count = 1;
        await Settle(30);
        text = values.ReadLiveTexts();
        expected = LiveTexts("Signed in as Frank", "1 file", "Status: Signed in as Frank");
        signalChanges = values.ReadLiveSignals() - signals;
        conversions = JobProgressConverter.Calls - calls;
        this.runner.Check("FL7", "the new live texts change: the elements follow them", text == expected && signalChanges > 0 && conversions > 0, $"{text}; {signalChanges} signals, {conversions} conversions");

        SetCulture(Danish);
        await Settle();
        this.runner.Check("FL8", "a language change after the replacement", values.ReadLiveTexts, LiveTexts("Logget ind som Frank", "1 fil", "Status: Logget ind som Frank"));
        await Task.Run(() =>
        {
            signedIn[0] = "Grace";
            job.Progress.Count = 3;
        }).ConfigureAwait(true);
        await Settle(300);
        this.runner.Check("FL9", "the live texts change on a worker thread", values.ReadLiveTexts, LiveTexts("Logget ind som Grace", "3 filer", "Status: Logget ind som Grace"));

        // The first live texts, changed while they were not shown, are followed again when they are bound again.
        SetCulture(English);
        this.viewModel.Reset();
        await Settle();
        this.runner.Check("FL10", "the first live texts are bound again and followed", values.ReadLiveTexts, LiveTexts("Signed in as Carol", "2 files", "Status: Signed in as Carol"));
    }

    private async Task CheckLateCatalogs()
    {
        var texts = this.window.TextsView;
        SetCulture(Danish);
        await Settle();
        this.runner.Check("R2a", "before the late catalogs: the msgid", () => texts.LateText.Text + "|" + texts.LateNamed.Text, "Late text|Carol is late");
        this.lateCatalogs = LocalizationManager.RegisterCatalogs(LateCatalogSource.Domain, new LateCatalogSource());
        await Settle(300);
        this.runner.Check("R2b", "a late RegisterCatalogs refreshes a visible plain text", () => texts.LateText.Text, "Sen tekst");
        this.runner.Check("R2c", "a late RegisterCatalogs refreshes a visible named text", () => texts.LateNamed.Text, "Carol er sent på den");
        SetCulture(English);
        await Settle();
        this.runner.Check("R2d", "back to en", () => texts.LateText.Text, "Late text");
    }

    private async Task CheckCrossThread()
    {
        var texts = this.window.TextsView;
        var values = this.window.ValuesView;
        var domains = this.window.DomainsView;
        var templates = this.window.TemplatesView;
        await Task.Run(() => SetCulture(Danish)).ConfigureAwait(true);
        await Settle(500);
        this.runner.Check("R1a", "a language switch on a worker thread updates a plain text", () => texts.OpenFile.Text, "Åbn fil");
        this.runner.Check("R1b", "a language switch on a worker thread updates a named text (MultiBinding)", () => values.Named.Text, Expect.Danish(3, 10));
        this.runner.Check("R1c", "a language switch on a worker thread updates a library text", () => domains.LibraryControl.TextValue, "Resumé (bibliotek)");
        this.runner.Check("R1d", "a language switch on a worker thread updates DataTemplate rows", () => templates.RowTexts, "Unavngivet|Række Alpha|Unavngivet|Række Beta");
        this.runner.Check("R1e", "a language switch on a worker thread updates a template text and a {Binding Source=} text", () => templates.TemplatedFirst.PartText("PART_Text") + "|" + texts.SourceBlock.Text, "Skabelontekst|Åbn");
        await Task.Run(() => SetCulture(English)).ConfigureAwait(true);
        await Settle(500);
        this.runner.Check("R1f", "and back on a worker thread", () => texts.OpenFile.Text + "|" + values.Named.Text, "Open file|" + Expect.English(3, 10));
    }

    private async Task CheckLifetime()
    {
        CollectFully();
        await Settle();
        var (controls, baselines, lives) = this.AddLeakControls();
        await Settle(300);
        var following = this.CountFollowingLeakElements();
        this.runner.Check("G0a", "the leak controls render", () => this.FirstLeakText(), "Open file");
        this.runner.Check("G0b", $"{LeakControl.LiveObjectCount} live objects per leak control", lives.Count == LeakCount * LeakControl.LiveObjectCount, $"{lives.Count} live objects for {LeakCount} controls");
        this.runner.Check("G0c", "two elements per leak control follow a live text of the shared view model", following == LeakCount * 2, $"{following} elements follow");
        this.window.LeakHost.Children.Clear();
        for (var round = 0; round < 6; round++)
        {
            await Settle(150);
            CollectFully();
        }

        this.runner.Check("G1a", "removed controls are collected", controls.Count(x => x.IsAlive) == 0, $"{controls.Count(x => x.IsAlive)} of {controls.Count} alive");
        this.runner.Check("G1b", "their live objects (live texts, MultiBinding converters and follower sets) are collected", lives.Count(x => x.IsAlive) == 0, $"{lives.Count(x => x.IsAlive)} of {lives.Count} alive");
        this.runner.Check("G2", "baseline: removed controls with plain bindings are collected", baselines.Count(x => x.IsAlive) == 0, $"{baselines.Count(x => x.IsAlive)} of {baselines.Count} alive");

        // G3: after the collection, a language change reaches every shown text (also those kept alive by their XAML root or target) and
        // touches no collected one.
        var unhandled = UnhandledCount;
        SetCulture(Danish);
        await Settle(300);
        this.runner.Check("G3a", "after a full GC: plain text updates", () => this.window.TextsView.OpenFile.Text, "Åbn fil");
        this.runner.Check("G3b", "after a full GC: named text updates", () => this.window.ValuesView.Named.Text, Expect.Danish(3, 10));
        this.runner.Check("G3c", "after a full GC: setter and template texts update", () => this.window.TemplatesView.NamedSetterSecond.Text + "|" + this.window.TemplatesView.RowTexts, Expect.Danish(3, 10) + "|Unavngivet|Række Alpha|Unavngivet|Række Beta");
        this.runner.Check("G3d", "after a full GC: {Binding Source=} (kept alive by its XAML root) and a ControlTemplate text (kept alive by its target)", () => this.window.TextsView.SourceBlock.Text + "|" + this.window.TemplatesView.TemplatedSecond.PartText("PART_Text"), "Åbn|Skabelontekst");
        SetCulture(English);
        await Settle(300);
        this.runner.Check("G3e", "after a full GC: no exception on the switches", UnhandledCount == unhandled, $"{UnhandledCount - unhandled} unhandled");

        // FL11: the shared live texts outlived the removed controls that followed them, and still reach the elements that are shown.
        this.viewModel.SignedIn[0] = "Heidi";
        this.viewModel.Job.Progress.Count = 4;
        await Settle(30);
        this.runner.Check("FL11", "after a full GC: a live text that removed controls followed still updates the shown elements", this.window.ValuesView.ReadLiveTexts, LiveTexts("Signed in as Heidi", "4 files", "Status: Signed in as Heidi"));
        this.viewModel.Reset();
        await Settle(30);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private (List<WeakReference> Controls, List<WeakReference> Baselines, List<WeakReference> Lives) AddLeakControls()
    {
        var controls = new List<WeakReference>();
        var baselines = new List<WeakReference>();
        var lives = new List<WeakReference>();
        AvaloniaLocalization.LiveObjectCreated = live => lives.Add(new WeakReference(live));
        try
        {
            for (var index = 0; index < LeakCount; index++)
            {
                var control = new LeakControl();
                this.window.LeakHost.Children.Add(control);
                controls.Add(new WeakReference(control));
                var baseline = new LeakBaseline();
                this.window.LeakHost.Children.Add(baseline);
                baselines.Add(new WeakReference(baseline));
            }

            // The templates are applied in a layout pass, which creates the template texts.
            this.window.LeakHost.UpdateLayout();
        }
        finally
        {
            AvaloniaLocalization.LiveObjectCreated = null;
        }

        return (controls, baselines, lives);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private int CountFollowingLeakElements()
    {
        return this.window.LeakHost.Children.OfType<LeakControl>().Sum(x => x.CountFollowingElements());
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private string? FirstLeakText()
    {
        return this.window.LeakHost.Children.OfType<LeakControl>().FirstOrDefault()?.PlainText;
    }

    private async Task CheckSameAsFirstReading(IReadOnlyList<string> firstReading)
    {
        this.viewModel.Reset();
        SetCulture(English);
        await Settle(300);
        var reading = this.ReadAllTexts();
        var differences = firstReading.Zip(reading, (first, now) => (first, now)).Where(x => x.first != x.now).Select(x => $"[{x.first}] -> [{x.now}]").ToList();
        this.runner.Check(
            "L1",
            "after the last switch back to en, every visible text equals its first en reading",
            reading.Count == firstReading.Count && differences.Count == 0,
            $"{reading.Count} texts (first reading {firstReading.Count}), {differences.Count} differ{(differences.Count == 0 ? string.Empty : ": " + string.Join("; ", differences.Take(5)))}");
    }

    private List<string> ReadAllTexts()
    {
        return this.window.Root.GetVisualDescendants()
            .OfType<TextBlock>()
            .Where(x => !x.GetVisualAncestors().Contains(this.window.LeakHost))
            .Select(x => TextOf(x) ?? "<null>")
            .ToList();
    }
}
