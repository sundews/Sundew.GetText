// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestSequence.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Development.Tester.Testing;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;
using Sundew.GetText.Internal;
using Sundew.GetText.Wpf.Development.Tester.Converters;
using Sundew.GetText.Wpf.Development.Tester.Leak;
using Sundew.GetText.Wpf.Development.Tester.ViewModels;

/// <summary>
/// The tester's checks, run on the UI thread after the window has rendered.
/// </summary>
internal sealed class TestSequence
{
    private const string AppDomain = "Sundew.GetText.Wpf.Development.Tester";
    private const string RawAssembly = "Sundew.GetText.Wpf.Development.SampleLibraryWithoutGenerator";
    private const string RawDomain = "Sundew.GetText.Wpf.Raw";
    private const int LeakCount = 50;
    private const string Namespaces = " xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:sgt=\"https://github.com/sundews/Sundew.GetText\"";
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

    public static int UnhandledCount { get; set; }

    public async Task<int> RunAsync()
    {
        this.runner.Info($"framework={RuntimeInformation.FrameworkDescription} dynamic code supported={RuntimeFeature.IsDynamicCodeSupported} (WPF runs with the JIT) culture={LocalizationManager.Default.Culture.Name}");
        await Settle();
        this.CheckStartup();
        this.LoadXamlReaderElements();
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
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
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

    private static bool IsInside(DependencyObject element, DependencyObject ancestor)
    {
        for (var current = element; current != null; current = System.Windows.Media.VisualTreeHelper.GetParent(current))
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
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
        this.runner.Check("X2", "the generated initializer set the application domain", () => XamlDomain.ApplicationDomain, AppDomain);
        this.runner.Check("A9", "the window shows where the texts come from", () => this.window.Mode.Text, "Catalogs: " + LocalizationManager.Default.CatalogMode);
        this.runner.Check("D0", "the library without the WPF generator registered its catalogs under its own domain", () => LocalizationManager.TryGetDomain(RawAssembly, out var domain) ? domain : "<none>", RawDomain);
        var libraryUri = this.window.DomainsView.LibraryControl.XamlUri?.OriginalString ?? "<null>";
        var rawUri = this.window.DomainsView.RawControl.XamlUri?.OriginalString ?? "<null>";
        this.runner.Check("D7a", "the library's pack URI carries its version (cut at the first ';')", libraryUri.IndexOf(";v2.3.0.0;", StringComparison.OrdinalIgnoreCase) >= 0, libraryUri);
        this.runner.Check("D7b", "the URI of the library without the generator carries its version", rawUri.IndexOf(";v1.4.0.0;", StringComparison.OrdinalIgnoreCase) >= 0, rawUri);
    }

    private void LoadXamlReaderElements()
    {
        var host = this.window.DynamicHost;
        var plain = this.Load<TextBlock>("X1a", "<TextBlock" + Namespaces + " Text=\"{sgt:Localize 'Open file'}\" />");
        var named = this.Load<TextBlock>("X1b", "<TextBlock" + Namespaces + " Text=\"{sgt:Localize '{}{Done} of {Total} files', {Binding Done}, {Binding Total}}\" />");
        var library = this.Load<TextBlock>("X1c", "<TextBlock" + Namespaces + " Text=\"{sgt:Localize Summary, Domain=Sundew.GetText.Wpf.Development.SampleLibrary}\" />");
        foreach (var element in new UIElement?[] { plain, named, library })
        {
            if (element is not null)
            {
                host.Children.Add(element);
            }
        }

        this.runner.Phased("X1a", "XamlReader.Parse: the application domain", () => plain?.Text, Expect.Constant("Open file", "Åbn fil", "Datei öffnen"));
        this.runner.Phased("X1b", "XamlReader.Parse: named arguments from binding paths", () => named?.Text, Expect.Changing);
        this.runner.Phased("X1c", "XamlReader.Parse: Domain=", () => library?.Text, Expect.Constant("Summary", "Resumé (bibliotek)", "Zusammenfassung (Bibliothek)"));
    }

    private T? Load<T>(string id, string xaml)
        where T : class
    {
        try
        {
            return (T)XamlReader.Parse(xaml);
        }
        catch (Exception exception)
        {
            this.runner.Check(id + "/load", "XamlReader.Parse", false, exception.GetType().Name + ": " + exception.Message);
            return null;
        }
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
        await Task.Run(() => SetCulture(Danish)).ConfigureAwait(true);
        await Settle(500);
        this.runner.Check("R1a", "a language switch on a worker thread updates a plain text", () => texts.OpenFile.Text, "Åbn fil");
        this.runner.Check("R1b", "a language switch on a worker thread updates a named text (MultiBinding)", () => values.Named.Text, Expect.Danish(3, 10));
        this.runner.Check("R1c", "a language switch on a worker thread updates a library text", () => domains.LibraryControl.TextValue, "Resumé (bibliotek)");
        this.runner.Check("R1d", "a language switch on a worker thread updates DataTemplate rows", () => this.window.TemplatesView.RowTexts, "Unavngivet|Række Alpha|Unavngivet|Række Beta");
        await Task.Run(() => SetCulture(English)).ConfigureAwait(true);
        await Settle(500);
        this.runner.Check("R1e", "and back on a worker thread", () => texts.OpenFile.Text + "|" + values.Named.Text, "Open file|" + Expect.English(3, 10));
    }

    private async Task CheckLifetime()
    {
        CollectFully();
        await Settle();
        var (controls, baselines, lives) = this.AddLeakControls();
        await Settle(300);
        var following = this.CountFollowingLeakElements();
        this.runner.Check("G0a", "the leak controls render", () => this.FirstLeakText(), "Open file");
        this.runner.Check("G0b", $"{LeakControl.LiveObjectCount} live texts per leak control", lives.Count == LeakCount * LeakControl.LiveObjectCount, $"{lives.Count} live objects for {LeakCount} controls");
        this.runner.Check("G0c", "two elements per leak control follow a live text of the shared view model", following == LeakCount * 2, $"{following} elements follow");
        this.window.LeakHost.Children.Clear();
        for (var round = 0; round < 6; round++)
        {
            await Settle(150);
            CollectFully();
        }

        this.runner.Check("G1a", "removed controls are collected", controls.Count(x => x.IsAlive) == 0, $"{controls.Count(x => x.IsAlive)} of {controls.Count} alive");
        this.runner.Check("G1b", "their live texts (Binding sources and MultiBinding converters) are collected", lives.Count(x => x.IsAlive) == 0, $"{lives.Count(x => x.IsAlive)} of {lives.Count} alive");
        this.runner.Check("G2", "baseline: removed controls with plain bindings are collected", baselines.Count(x => x.IsAlive) == 0, $"{baselines.Count(x => x.IsAlive)} of {baselines.Count} alive");

        // G3: after the collection, a language change reaches every shown text and touches no collected one.
        var unhandled = UnhandledCount;
        SetCulture(Danish);
        await Settle(300);
        this.runner.Check("G3a", "after a full GC: plain text updates", () => this.window.TextsView.OpenFile.Text, "Åbn fil");
        this.runner.Check("G3b", "after a full GC: named text updates", () => this.window.ValuesView.Named.Text, Expect.Danish(3, 10));
        this.runner.Check("G3c", "after a full GC: setter and template texts update", () => this.window.TemplatesView.NamedSetterSecond.Text + "|" + this.window.TemplatesView.RowTexts, Expect.Danish(3, 10) + "|Unavngivet|Række Alpha|Unavngivet|Række Beta");
        SetCulture(English);
        await Settle(300);
        this.runner.Check("G3d", "after a full GC: no exception on the switches", UnhandledCount == unhandled, $"{UnhandledCount - unhandled} unhandled");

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
        for (var index = 0; index < LeakCount; index++)
        {
            var control = new LeakControl();
            this.window.LeakHost.Children.Add(control);
            controls.Add(new WeakReference(control));
            var baseline = new LeakBaseline();
            this.window.LeakHost.Children.Add(baseline);
            baselines.Add(new WeakReference(baseline));
        }

        this.window.LeakHost.UpdateLayout();
        foreach (var control in this.window.LeakHost.Children.OfType<LeakControl>())
        {
            lives.AddRange(control.GetLiveObjects().Select(x => new WeakReference(x)));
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
        return VisualTree.Descendants<TextBlock>(this.window.Root).Where(x => !IsInside(x, this.window.LeakHost)).Select(x => x.Text).ToList();
    }
}
