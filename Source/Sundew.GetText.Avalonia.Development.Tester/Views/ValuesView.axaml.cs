// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ValuesView.axaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

﻿namespace Sundew.GetText.Avalonia.Development.Tester.Views;

using System;
using System.Globalization;
using global::Avalonia.Controls;
using Sundew.GetText.Avalonia.Development.Tester.Testing;
using Sundew.GetText.Avalonia.Development.Tester.ViewModels;
using Sundew.GetText.Internal;

/// <summary>
/// Bound values: plurals (P), enums (V), format arguments (F), named arguments (N), converters (Q) and followed live texts (FL). The values change from the da phase to the
/// da-changed phase (Carol to Dave, 1234.5 to 99.25, 3 to 1 file, 3 of 10 to 4 of 12, InProgress to Done, Dark to Light, a week later).
/// </summary>
public partial class ValuesView : UserControl
{
    public ValuesView()
    {
        this.InitializeComponent();
    }

    internal void Register(CheckRunner runner)
    {
        runner.Phased("P1", "plural with a bound count, which changes from 3 to 1 after the switch", () => this.Plural.Text, new[] { "3 files", "3 filer", "1 fil", "1 Datei", "1 file" });
        runner.Phased("P5", "named plural counted by Count=Total", () => this.PluralByName.Text, new[] { "3 of 10 files", "10 filer, 3 er færdige", "12 filer, 4 er færdige", "4 von 12 Dateien", "4 of 12 files" });
        runner.Phased("P6", "named plural counted by its only argument {Binding Count}", () => this.PluralOnlyArgument.Text, new[] { "2 files", "2 filer", "5 filer", "5 Dateien", "5 files" });
        runner.Phased("P8", "plural with a constant count (Count=2)", () => this.PluralConstant.Text, Expect.Constant("2 files", "2 filer", "2 Dateien"));
        runner.Phased("P10", "plural with a context (Context=Disk)", () => this.PluralContext.Text, new[] { "3 files", "3 diskfiler", "1 diskfil", "1 Plattendatei", "1 file" });
        runner.Phased("V1", "enum Value", () => this.Enum.Text, new[] { "In progress", "I gang", "Færdig", "Fertig", "Done" });
        runner.Phased("V2", "enum Value with Context=Short (context honoured)", () => this.EnumShort.Text, new[] { "In progress", "Igang", "Klar", "Erledigt", "Done" });
        runner.Phased("V3", "enum Value as {0}", () => this.EnumFormat.Text, new[] { "Status: In progress", "Status: I gang", "Status: Færdig", "Zustand: Fertig", "Status: Done" });
        runner.Phased("V4", "enum without [LocalizedEnum] shows its member name", () => this.EnumPlain.Text, new[] { "Dark", "Dark", "Light", "Light", "Light" });
        runner.Phased("V5", "enum Value in a style setter", () => this.EnumSetter.Text, new[] { "In progress", "I gang", "Færdig", "Fertig", "Done" });
        runner.Phased("F1", "Argument0 bound", () => this.SignedIn.Text, new[] { "Signed in as Carol", "Logget ind som Carol", "Logget ind som Dave", "Angemeldet als Dave", "Signed in as Dave" });
        runner.Phased("F2a", "N2 number formatted in the language", () => this.Balance.Text, new[] { "Balance: 1,234.50", "Saldo: 1.234,50", "Saldo: 99,25", "Kontostand: 99,25", "Balance: 99.25" });
        runner.Phased("F2b", "N2 number reformatted while the msgstr stays the same (untranslated)", () => this.Untranslated.Text, new[] { "Total: 1,234.50", "Total: 1.234,50", "Total: 99,25", "Total: 99,25", "Total: 99.25" });
        runner.Phased("F7", "a text that starts with a hole ('{}{0} is signed in')", () => this.ArgumentFirst.Text, new[] { "Carol is signed in", "Carol er logget ind", "Dave er logget ind", "Dave ist angemeldet", "Dave is signed in" });
        runner.Phased("F3", "constant Argument0=Carol", () => this.Constant.Text, Expect.Constant("Signed in as Carol", "Logget ind som Carol", "Angemeldet als Carol"));
        runner.Phased("F4", "two positional arguments", () => this.TwoArguments.Text, new[] { "Carol has 1,234.50", "Carol har 1.234,50", "Dave har 99,25", "Dave hat 99,25", "Dave has 99.25" });
        runner.Phased("F6", "escape '\\{0}' with ArgumentN", () => this.BackslashEscape.Text, new[] { "Carol has 1,234.50", "Carol har 1.234,50", "Dave har 99,25", "Dave hat 99,25", "Dave has 99.25" });
        var dates = DateTexts();
        runner.Phased("F8a", "a number and a date ({1:d}) by ArgumentN", () => this.DateArgument.Text, dates);
        runner.Phased("F8b", "a number and a date ({1:d}) in element syntax", () => this.DateElement.Text, dates);
        runner.Phased("N1a", "named positional, names from binding paths", () => this.Named.Text, Expect.Changing);
        runner.Phased("N1b", "named positional in reversed order", () => this.NamedReversed.Text, Expect.Changing);
        runner.Phased("N1c", "named from the last path segment (Sub.Total = 20)", () => this.NamedNested.Text, new[] { "3 of 20 files", "20 filer, 3 er færdige", "20 filer, 4 er færdige", "4 von 20 Dateien", "4 of 20 files" });
        runner.Phased("N3", "sgt:Arg inline", () => this.ArgInline.Text, new[] { "Carol signed in", "Carol loggede ind", "Dave loggede ind", "Dave hat sich angemeldet", "Dave signed in" });
        runner.Phased("N4", "sgt:Arg element", () => this.ArgElement.Text, new[] { "Carol signed in", "Carol loggede ind", "Dave loggede ind", "Dave hat sich angemeldet", "Dave signed in" });
        runner.Phased("N5", "element syntax arguments (<Binding> content)", () => this.ElementArguments.Text, new[] { "Carol has 1,234.50", "Carol har 1.234,50", "Dave har 99,25", "Dave hat 99,25", "Dave has 99.25" });
        runner.Phased("N7", "a msgstr with other names shows the source text", () => this.Mismatch.Text, new[] { "3 files", "3 files", "4 files", "4 files", "4 files" });
        runner.Phased("Q1", "Converter maps the Value to a text to translate, again after a language change", () => this.QStatus.Text, new[] { "Working…", "Arbejder…", "Afsluttet", "Abgeschlossen", "Finished" });
        runner.Phased("Q2", "Converter with ConverterParameter=Short", () => this.QShort.Text, new[] { "Busy", "Optaget", "Afsluttet", "Abgeschlossen", "Finished" });
        runner.Phased("Q3", "'Status: {0}' with a converted Value", () => this.QFormat.Text, new[] { "Status: Working…", "Status: Arbejder…", "Status: Afsluttet", "Zustand: Abgeschlossen", "Status: Finished" });
        runner.Phased("Q4", "the converter runs again with the new culture while the number stays", () => this.QCulture.Text, new[] { "Total: 1,234.50", "Total: 1.234,50", "Total: 99,25", "Total: 99,25", "Total: 99.25" });
        runner.Phased("Q5", "Converter in a style setter", () => this.QSetter.Text, new[] { "Working…", "Arbejder…", "Afsluttet", "Abgeschlossen", "Finished" });
        runner.Phased("Q6", "Converter on the Source of a binding with a constant Value", () => this.QSource.Text, Expect.Constant("Finished", "Afsluttet", "Abgeschlossen"));
        runner.Phased("N8", "a nested positional {sgt:Localize} is live", () => this.NestedLocalize.Text, new[] { "Open: Carol", "Åbn: Carol", "Åbn: Dave", "Öffnen: Dave", "Open: Dave" });
        runner.Phased("FL1", "a live LocalizedFormat as the Value is shown as its text and follows a change by index", () => this.LiveValue.Text, new[] { "Signed in as Carol", "Logget ind som Carol", "Logget ind som Dave", "Angemeldet als Dave", "Signed in as Dave" });
        runner.Phased("FL2", "a live LocalizedPlural the Converter returns follows its Count", () => this.LiveConverter.Text, new[] { "2 files", "2 filer", "5 filer", "5 Dateien", "5 files" });
        runner.Phased("FL3", "a live text as {0} of 'Status: {0}'", () => this.LiveFormat.Text, new[] { "Status: Signed in as Carol", "Status: Logget ind som Carol", "Status: Logget ind som Dave", "Zustand: Angemeldet als Dave", "Status: Signed in as Dave" });
        runner.Phased("FL4", "live texts in two style setters of one element (Text: the Value, ToolTip.Tip: the Converter)", () => LiveTexts(this.LiveSetter), new[] { "Signed in as Carol|2 files", "Logget ind som Carol|2 filer", "Logget ind som Dave|5 filer", "Angemeldet als Dave|5 Dateien", "Signed in as Dave|5 files" });
    }

    /// <summary>
    /// Gets the texts of the FL elements: the Value, the Converter, the format and the setter element's text and tooltip.
    /// </summary>
    /// <returns>The texts.</returns>
    internal string ReadLiveTexts()
    {
        return $"{this.LiveValue.Text}|{this.LiveConverter.Text}|{this.LiveFormat.Text}|{LiveTexts(this.LiveSetter)}";
    }

    /// <summary>
    /// Gets the sum of the live text signals of the FL elements, which grows each time a followed live text makes one translate again.
    /// </summary>
    /// <returns>The sum.</returns>
    internal int ReadLiveSignals()
    {
        var sum = 0;
        foreach (var element in new TextBlock[] { this.LiveValue, this.LiveConverter, this.LiveFormat, this.LiveSetter })
        {
            sum += element.GetValue(LiveTextSignal.VersionProperty);
        }

        return sum;
    }

    private static string LiveTexts(TextBlock block)
    {
        return block.Text + "|" + ToolTip.GetTip(block);
    }

    private static string[] DateTexts()
    {
        var first = MainViewModel.FirstDate;
        var second = first.AddDays(7);
        string Text(string pattern, string culture, decimal balance, DateTime date) => string.Format(CultureInfo.GetCultureInfo(culture), pattern, balance, date);
        return new[]
        {
            Text("Balance: {0:N2} on {1:d}", "en-US", 1234.5m, first),
            Text("Saldo: {0:N2} den {1:d}", "da-DK", 1234.5m, first),
            Text("Saldo: {0:N2} den {1:d}", "da-DK", 99.25m, second),
            Text("Kontostand: {0:N2} am {1:d}", "de-DE", 99.25m, second),
            Text("Balance: {0:N2} on {1:d}", "en-US", 99.25m, second),
        };
    }
}
