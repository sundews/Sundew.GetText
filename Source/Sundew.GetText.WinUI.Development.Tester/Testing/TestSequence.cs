// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestSequence.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Testing;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Sundew.GetText.WinUI.Development.Tester.Controls;
using Sundew.GetText.WinUI.Development.Tester.Leak;
using Sundew.GetText.WinUI.Development.Tester.ViewModels;
using Sundew.GetText.Xaml;

/// <summary>
/// The tester's checks, run on the UI thread after the window is loaded.
/// </summary>
internal sealed partial class TestSequence
{
    private const string AppDomain = "Sundew.GetText.WinUI.Development.Tester";
    private const string LibraryDomain = "Sundew.GetText.WinUI.Development.SampleLibrary";
    private const int LeakCount = 20;
    private const string Namespaces = " xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:sgt=\"using:Sundew.GetText\" xmlns:controls=\"using:Sundew.GetText.WinUI.Development.Tester.Controls\"";
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
    private readonly MainWindow window;
    private readonly CheckRunner runner = new CheckRunner();
    private readonly MainViewModel viewModel = MainViewModel.Shared;
    private ToggleSwitch? namedFallback;
    private ToggleSwitch? numberedFallback;

    public TestSequence(MainWindow window)
    {
        this.window = window;
    }

    public async Task<int> RunAsync()
    {
        CheckLog.Reset();
        this.runner.Info($"framework={RuntimeInformation.FrameworkDescription} dynamic code supported={RuntimeFeature.IsDynamicCodeSupported} culture={LocalizationManager.Default.Culture.Name}");
        await Delay(1000);
        this.CheckStartup();
        this.LoadXamlReaderElements();
        this.window.Register(this.runner);
        this.window.TextsView.Register(this.runner);
        this.window.ValuesView.Register(this.runner);
        this.window.TemplatesView.Register(this.runner);
        await Delay(500);

        this.runner.RunPhase(0);
        SetCulture(Danish);
        await Delay(500);
        this.runner.RunPhase(1);
        this.viewModel.ChangeValues();
        await Delay(700);
        this.runner.RunPhase(2);
        SetCulture(English);
        await Delay(500);
        this.runner.RunPhase(3);

        await this.CheckLiveTexts();
        await this.CheckFallbackArgumentChanges();
        await this.CheckStyleChanges();
        await this.CheckPluralForms();
        await this.CheckNullCount();
        await this.CheckRecycling();
        await this.CheckSecondLanguage();
        await this.CheckCrossThread();
        await this.CheckLanguageMenu();
        await this.CheckLifetime();
        this.ReportIdentifyCost();
        this.runner.WriteTotal();
        return this.runner.Failed;
    }

    private static void SetCulture(CultureInfo culture)
    {
        LocalizationManager.Default.Culture = culture;
    }

    private static Task Delay(int milliseconds)
    {
        return Task.Delay(milliseconds);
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

    private void CheckStartup()
    {
        this.runner.Check("A1a", "NativeAOT: dynamic code is not supported", !RuntimeFeature.IsDynamicCodeSupported, $"IsDynamicCodeSupported={RuntimeFeature.IsDynamicCodeSupported}");
        var sources = string.Join(", ", LocalizableProperties.Sources);
        this.runner.Check("A1b", "the app and the library registered property tables", LocalizableProperties.Sources.Contains(AppDomain) && LocalizableProperties.Sources.Contains(LibraryDomain), $"sources=[{sources}], {LocalizableProperties.Count} properties");
        this.runner.Check("A1c", "the name tables are registered", ArgumentNames.Count > 0, $"{ArgumentNames.Count} entries");
        this.runner.Check("A2", "ProvideValueTargetProperty arrived typed (FromAbi kept)", LocalizableProperties.TypedTargetPropertyCount > 0, $"{LocalizableProperties.TypedTargetPropertyCount} typed target properties");
    }

    private void LoadXamlReaderElements()
    {
        var host = this.window.Dynamic;
        var openFile = this.Load<TextBlock>("X1", "<TextBlock" + Namespaces + " Text=\"{sgt:Localize Text='Open file'}\" />");
        var toggle = this.Load<ToggleSwitch>("X2", "<ToggleSwitch" + Namespaces + " OnContent=\"{sgt:Localize Text=Save}\" />");
        var caption = this.Load<CaptionControl>("X3", "<controls:CaptionControl" + Namespaces + " Caption=\"{sgt:Localize Text=Summary}\" />");
        var description = this.Load<TextBox>("X4", "<TextBox" + Namespaces + " Description=\"{sgt:Localize Text=Search}\" />");
        var raw = this.Load<TextBlock>("N12a", "<TextBlock" + Namespaces + " Text=\"{sgt:Localize Text='\\{Done} of {Total} files'}\" sgt:Localizations.Argument0=\"3\" sgt:Localizations.Argument1=\"10\" />");
        const string ElementFormArguments = "<sgt:Localizations.Arguments><sgt:Arg Placeholder=\"Total\" Value=\"10\" /><sgt:Arg Placeholder=\"Done\" Value=\"3\" /></sgt:Localizations.Arguments></TextBlock>";
        var elementForm = this.Load<TextBlock>("N12b", "<TextBlock" + Namespaces + " Text=\"{sgt:Localize Text='\\{Done} of {Total} files'}\">" + ElementFormArguments);

        // X5 and X6: the Binding fallback reads the element's arguments, which the parser sets after the extension, and follows them.
        this.namedFallback = this.Load<ToggleSwitch>("X5", "<ToggleSwitch" + Namespaces + " OnContent=\"{sgt:Localize Text='\\{Done} of {Total} files'}\">" + ElementFormArguments.Replace("TextBlock", "ToggleSwitch"));
        this.numberedFallback = this.Load<ToggleSwitch>("X6", "<ToggleSwitch" + Namespaces + " OnContent=\"{sgt:Localize Text='\\{0} of {1} files'}\" sgt:Localizations.Argument0=\"3\" sgt:Localizations.Argument1=\"10\" />");
        foreach (var element in new UIElement?[] { openFile, toggle, caption, description, raw, elementForm, this.namedFallback, this.numberedFallback })
        {
            if (element is not null)
            {
                host.Children.Add(element);
            }
        }

        this.runner.Phased("X1", "XamlReader: a property in the table", () => openFile?.Text, "Open file", "Åbn fil");
        this.runner.Phased("X2", "XamlReader: a framework DP not in the table (Binding fallback)", () => toggle?.OnContent, "Save", "Gem");
        this.runner.Phased("X3", "XamlReader: a CLR property through IXamlMetadataProvider", () => caption?.Caption, "Summary", "Resumé");
        this.runner.Phased("X4", "XamlReader: opted in with [assembly: LocalizableProperty]", () => description?.Description, "Search", "Søg");
        this.runner.Phased("N12a", "XamlReader with names: raw holes", () => raw?.Text, Expect.Raw);
        this.runner.Phased("N12b", "XamlReader with the element form", () => elementForm?.Text, Expect.Fixed(3, 10));
        this.runner.Phased("X5", "XamlReader: Binding fallback with the element form", () => this.namedFallback?.OnContent, Expect.Fixed(3, 10));
        this.runner.Phased("X6", "XamlReader: Binding fallback with Argument0 and Argument1 set after the extension", () => this.numberedFallback?.OnContent, "3 of 10 files", "3 of 10 files");

        // GetBindingExpression, not ReadLocalValue: under NativeAOT CsWinRT hands the local value back as a bare IInspectable.
        this.runner.Check("X2b", "the fallback is a binding", () => toggle?.GetBindingExpression(ToggleSwitch.OnContentProperty) is null ? "no binding" : "BindingExpression", "BindingExpression");
        this.runner.Check("X4b", "the opted-in property is set, not bound", () => description?.ReadLocalValue(TextBox.DescriptionProperty) is string ? "string" : description?.ReadLocalValue(TextBox.DescriptionProperty)?.GetType().Name, "string");
    }

    private T? Load<T>(string id, string xaml)
        where T : class
    {
        object loaded;
        try
        {
            loaded = XamlReader.Load(xaml);
        }
        catch (Exception exception)
        {
            this.runner.Fail(id, "XamlReader.Load threw", exception.GetType().Name + ": " + exception.Message);
            return null;
        }

        if (loaded is T element)
        {
            return element;
        }

        this.runner.Fail(id, "XamlReader.Load returned another type", $"expected {typeof(T).Name} but was {loaded?.GetType().FullName ?? "null"}");
        return null;
    }

    private async Task CheckPluralForms()
    {
        var values = this.window.ValuesView;
        var steps = new (CultureInfo Culture, int Count, string Expected)[]
        {
            (English, 1, "One file"), (English, 2, "2 files"), (English, 5, "5 files"),
            (Danish, 5, "5 filer"), (Danish, 1, "Én fil"), (Danish, 2, "2 filer"),
        };
        foreach (var (culture, count, expected) in steps)
        {
            SetCulture(culture);
            this.viewModel.FileCount = count;
            await Delay(150);
            this.runner.Check($"L1s/{culture.TwoLetterISOLanguageName}/{count}", "plural form follows the bound Count", () => values.FilesPluralValue, expected);
        }

        SetCulture(English);
        this.viewModel.Done = 1;
        this.viewModel.Total = 1;
        await Delay(150);
        this.runner.Check("L2s/en/1", "named plural singular form", () => values.NamedPluralValue, "1 of 1 file");
        SetCulture(Danish);
        await Delay(150);
        this.runner.Check("L2s/da/1", "named plural singular form", () => values.NamedPluralValue, "1 af 1 fil");
        SetCulture(English);
        this.viewModel.Done = 4;
        this.viewModel.Total = 12;
        this.viewModel.FileCount = 5;
        await Delay(150);
        this.runner.Check("L2s/en/12", "named plural back to the plural form", () => values.NamedPluralValue, "4 of 12 files");
    }

    private async Task CheckNullCount()
    {
        // A null count shows nothing, as a binding to null does, or the plural's NullText, which follows the language.
        var values = this.window.ValuesView;
        SetCulture(English);
        this.viewModel.NullableCount = null;
        await Delay(150);
        this.runner.Check("P9a", "a null count shows nothing (numbered, named) or the NullText", () => values.NullCountValues, "[]|[]|[No count yet]");
        this.runner.Check("P10a", "NullText in two Setters with their own slots (SlotKey) and in a DataTemplate", () => values.SetterNullCountValues, "[No count yet]|[Nothing counted yet]|[No count yet]");
        this.runner.Check("P11a", "{Binding Source={sgt:Plural}} gets no count: its NullText; the arguments and the Value do not reach a Source either, nor a <Binding> object element's Source", () => values.SourceValues, "[No count yet]|[Signed in as ]|[{Done} of {Total} files]|[]|[No count yet]|[Signed in as ]");
        SetCulture(Danish);
        await Delay(300);
        this.runner.Check("P9b", "da while the count is null: the NullText follows the language", () => values.NullCountValues, "[]|[]|[Intet antal endnu]");
        this.runner.Check("P10b", "da: each Setter's own NullText and the DataTemplate's follow the language", () => values.SetterNullCountValues, "[Intet antal endnu]|[Intet talt endnu]|[Intet antal endnu]");
        this.runner.Check("P11b", "da: a Source follows the language, still without count, arguments and Value", () => values.SourceValues, "[Intet antal endnu]|[Logget ind som ]|[{Total} filer, {Done} er færdige]|[]|[Intet antal endnu]|[Logget ind som ]");
        SetCulture(German);
        await Delay(300);
        this.runner.Check("P9c", "de while the count is null", () => values.NullCountValues, "[]|[]|[Noch keine Anzahl]");
        this.runner.Check("P10c", "de: Setters and DataTemplate while the count is null", () => values.SetterNullCountValues, "[Noch keine Anzahl]|[Noch nichts gezählt]|[Noch keine Anzahl]");
        this.runner.Check("P11c", "de: a Source without count, arguments and Value", () => values.SourceValues, "[Noch keine Anzahl]|[Signed in as ]|[{Done} von {Total} Dateien]|[]|[Noch keine Anzahl]|[Signed in as ]");
        SetCulture(English);
        await Delay(300);
        this.runner.Check("P9d", "en again while the count is null", () => values.NullCountValues, "[]|[]|[No count yet]");
        this.runner.Check("P10d", "en again: Setters and DataTemplate", () => values.SetterNullCountValues, "[No count yet]|[Nothing counted yet]|[No count yet]");
        this.runner.Check("P11d", "en again: a Source without count, arguments and Value", () => values.SourceValues, "[No count yet]|[Signed in as ]|[{Done} of {Total} files]|[]|[No count yet]|[Signed in as ]");
        this.viewModel.NullableCount = 4;
        await Delay(150);
        this.runner.Check("P9e", "the count after null", () => values.NullCountValues, "[4 files]|[4 files]|[4 files]");
        this.runner.Check("P10e", "the count after null: Setters and DataTemplate", () => values.SetterNullCountValues, "[4 files]|[4 files]|[4 files]");
        this.runner.Check("P11e", "the element's count 4 does not reach a Source: still its NullText", () => values.SourceValues, "[No count yet]|[Signed in as ]|[{Done} of {Total} files]|[]|[No count yet]|[Signed in as ]");
        this.viewModel.NullableCount = 1;
        await Delay(150);
        this.runner.Check("P9f", "the singular after null", () => values.NullCountValues, "[1 file]|[1 file]|[1 file]");
        this.runner.Check("P10f", "the singular after null: Setters and DataTemplate", () => values.SetterNullCountValues, "[1 file]|[1 file]|[1 file]");
        this.runner.Check("P11f", "the element's count 1 does not reach a Source: still its NullText", () => values.SourceValues, "[No count yet]|[Signed in as ]|[{Done} of {Total} files]|[]|[No count yet]|[Signed in as ]");
        this.viewModel.NullableCount = null;
        await Delay(150);
        this.runner.Check("P9g", "null again: nothing, or the NullText", () => values.NullCountValues, "[]|[]|[No count yet]");
        this.runner.Check("P10g", "null again: each Setter's own NullText and the DataTemplate's", () => values.SetterNullCountValues, "[No count yet]|[Nothing counted yet]|[No count yet]");
    }

    private async Task CheckRecycling()
    {
        var page = this.window.RecycleView;
        var list = page.ListView;
        var positions = new[] { 0, 150, 600, 1999, 1000, 37, 1500, 800, 3, 1234 };
        for (var step = 0; step < positions.Length; step++)
        {
            if (step == 5)
            {
                SetCulture(Danish);
            }

            if (step == 7)
            {
                page.ReplaceItems();
                await Delay(300);
            }

            list.ScrollIntoView(page.Items[positions[step]]);
            await Delay(300);
            var language = LocalizationManager.Default.Culture.TwoLetterISOLanguageName;
            var rows = 0;
            var waiting = 0;
            var texts = 0;
            var isTargetShown = false;
            var wrong = new List<string>();
            foreach (var container in VisualTree.Children(list.ItemsPanelRoot))
            {
                // Which item a row shows is asked from the list, not from the text's DataContext: WinUI runs the {x:Bind} of a recycled row
                // at once, but sets the row's Content and DataContext later: usually within milliseconds, but only after seconds
                // when the frames are slow. Until then the DataContext is null or the row's previous item, although the right
                // text is on the screen.
                var index = list.IndexFromContainer(container);
                if (index >= 0)
                {
                    rows++;
                    isTargetShown |= index == positions[step];
                }
                else
                {
                    waiting++;
                }

                foreach (var text in VisualTree.Tagged(container, "D2"))
                {
                    // A row that waits to be used again has no item; it keeps its last values and still follows the language.
                    var pair = index >= 0 ? page.Items[index] : new Pair((int)Localizations.GetArgument1(text)!, (int)Localizations.GetArgument0(text)!);
                    var expected = language == "da" ? Expect.Danish(pair.Done, pair.Total) : Expect.English(pair.Done, pair.Total);
                    texts++;
                    if (text.Text != expected)
                    {
                        wrong.Add($"[{text.Text}] at {index}, expected [{expected}]");
                    }
                }
            }

            this.runner.Check(
                $"D2/{step}",
                $"ListView recycling at {positions[step]} ({language}{(step >= 7 ? ", ItemsSource replaced" : string.Empty)})",
                rows >= 3 && isTargetShown && texts == rows + waiting && wrong.Count == 0,
                $"{rows} rows{(isTargetShown ? string.Empty : " without the one scrolled to")}, {waiting} waiting to be used again, {texts} texts, {wrong.Count} wrong{(wrong.Count == 0 ? string.Empty : ": " + string.Join(", ", wrong.Take(3)))}");
        }

        SetCulture(English);
        await Delay(200);
    }

    private async Task CheckSecondLanguage()
    {
        var texts = this.window.TextsView;
        var values = this.window.ValuesView;
        var templates = this.window.TemplatesView;
        SetCulture(German);
        await Delay(400);
        this.runner.Check("K1", "de: TextBlock.Text", () => texts.OpenFileValue, "Datei öffnen");
        this.runner.Check("K2", "de: named text", () => values.NamedForwardValue, Expect.German(4, 12));
        this.runner.Check("K3", "de: plural", () => values.FilesPluralValue, "5 Dateien");
        this.runner.Check("K4", "de: library domain", () => templates.LibraryOpenValue, "Öffnen (Bibliothek)");
        this.runner.Check("K5", "de: a text without a German translation shows the msgid", () => values.NamedPluralValue, "4 of 12 files");
        SetCulture(English);
        await Delay(300);
        this.runner.Check("K6", "back to en", () => texts.OpenFileValue, "Open file");
    }

    private async Task CheckCrossThread()
    {
        var texts = this.window.TextsView;
        var values = this.window.ValuesView;
        await Task.Run(() => SetCulture(Danish)).ConfigureAwait(true);
        await Delay(500);
        this.runner.Check("C1a", "a language switch on a worker thread updates the UI", () => texts.OpenFileValue, "Åbn fil");
        this.runner.Check("C1b", "a language switch on a worker thread updates named texts", () => values.NamedForwardValue, Expect.Danish(4, 12));
        SetCulture(English);
        await Delay(300);
    }

    private async Task CheckLifetime()
    {
        CollectFully();
        await Delay(200);
        var (controls, baselines, targets, arguments) = this.AddLeakControls();
        await Delay(500);
        this.runner.Check("G0", "the leak controls render", () => this.FirstLeakText(), Expect.English(4, 12));
        this.runner.Check("G0b", "seven targets per leak control: attached, element form, Setter redirect, converted Value, a followed live text as the Value and from a Converter, XamlReader Binding fallback", targets.Count == LeakCount * 7, $"{targets.Count} targets");
        this.runner.Check("G0c", "two element form arguments per leak control", arguments.Count == LeakCount * 2, $"{arguments.Count} arguments");
        this.window.Leaks.Children.Clear();
        for (var round = 0; round < 8; round++)
        {
            await Delay(250);
            CollectFully();
        }

        this.runner.Check("G1a", "removed controls with targets are collected", controls.Count(x => x.IsAlive) == 0, $"{controls.Count(x => x.IsAlive)} of {controls.Count} alive");
        this.runner.Check("G1b", "their targets are collected", targets.Count(x => x.IsAlive) == 0, $"{targets.Count(x => x.IsAlive)} of {targets.Count} alive");
        this.runner.Check("G1c", "their element form arguments are collected", arguments.Count(x => x.IsAlive) == 0, $"{arguments.Count(x => x.IsAlive)} of {arguments.Count} alive");
        this.runner.Check("G2", "baseline: removed plain x:Bind controls are collected", baselines.Count(x => x.IsAlive) == 0, $"{baselines.Count(x => x.IsAlive)} of {baselines.Count} alive");

        // G3: elements still shown keep updating after a full collection (the weak reference to the element survives while it lives).
        CollectFully();
        await Delay(200);
        SetCulture(Danish);
        await Delay(400);
        this.runner.Check("G3a", "after a full GC: TextBlock.Text updates", () => this.window.TextsView.OpenFileValue, "Åbn fil");
        this.runner.Check("G3b", "after a full GC: named text updates", () => this.window.ValuesView.NamedForwardValue, Expect.Danish(4, 12));
        this.runner.Check("G3c", "after a full GC: DataTemplate updates", () => this.window.TemplatesView.PairItemsTexts, "Unavngivet|Unavngivet");
        SetCulture(English);
        await Delay(300);
        this.runner.Check("G3d", "after a full GC: back to en", () => this.window.TextsView.OpenFileValue, "Open file");
        await this.CheckSharedLiveTextAfterCollection();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private (List<WeakReference> Controls, List<WeakReference> Baselines, List<WeakReference> Targets, List<WeakReference> Arguments) AddLeakControls()
    {
        var controls = new List<WeakReference>();
        var baselines = new List<WeakReference>();
        var targets = new List<WeakReference>();
        var arguments = new List<WeakReference>();
        for (var index = 0; index < LeakCount; index++)
        {
            var control = new LeakControl();
            this.window.Leaks.Children.Add(control);
            controls.Add(new WeakReference(control));
            var fallback = XamlReader.Load("<ToggleSwitch" + Namespaces + " OnContent=\"{sgt:Localize Text='\\{0} of {1} files'}\" sgt:Localizations.Argument0=\"3\" sgt:Localizations.Argument1=\"10\" />") as ToggleSwitch;
            if (fallback is not null)
            {
                this.window.Leaks.Children.Add(fallback);
                controls.Add(new WeakReference(fallback));
            }

            foreach (var element in new DependencyObject?[] { control.Text, control.ElementForm, control.Styled, control.Converted, control.LiveValue, control.LiveConverted, fallback })
            {
                if (element?.GetValue(Localizations.TargetsProperty) is List<object> held)
                {
                    targets.AddRange(held.Select(x => new WeakReference(x)));
                }
            }

            foreach (var argument in Localizations.GetArguments(control.ElementForm))
            {
                arguments.Add(new WeakReference(argument));
            }

            var baseline = new LeakBaseline();
            this.window.Leaks.Children.Add(baseline);
            baselines.Add(new WeakReference(baseline));
        }

        return (controls, baselines, targets, arguments);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private string FirstLeakText()
    {
        return this.window.Leaks.Children.OfType<LeakControl>().FirstOrDefault()?.Text.Text ?? "<none>";
    }

    private void ReportIdentifyCost()
    {
        var samples = ArgumentNames.GetIdentifyMicroseconds().OrderBy(x => x).ToArray();
        if (samples.Length == 0)
        {
            this.runner.Fail("P1", "Identify ran", "no samples");
            return;
        }

        var median = samples[samples.Length / 2];
        var p95 = samples[Math.Min(samples.Length - 1, (int)(samples.Length * 0.95))];
        this.runner.Check("P1", "Identify cost (information only)", true, $"n={samples.Length} median={median:F1} us p95={p95:F1} us max={samples[^1]:F1} us");
    }
}
