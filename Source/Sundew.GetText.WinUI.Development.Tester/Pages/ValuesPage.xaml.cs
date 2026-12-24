// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ValuesPage.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Pages;

using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls;
using Sundew.GetText.WinUI.Development.Tester.Testing;
using Sundew.GetText.WinUI.Development.Tester.ViewModels;

public sealed partial class ValuesPage : UserControl
{
    public ValuesPage()
    {
        this.InitializeComponent();
        this.NullTextItems.ItemsSource = new List<MainViewModel> { MainViewModel.Shared };
    }

    public MainViewModel ViewModel => MainViewModel.Shared;

    public string FilesPluralValue => this.FilesPluralText.Text;

    public string NamedPluralValue => this.NamedPluralText.Text;

    public string NamedForwardValue => this.NamedForward.Text;

    public string NullCountValues => $"[{this.PluralNull.Text}]|[{this.PluralNullNamed.Text}]|[{this.PluralNullText.Text}]";

    public string SetterNullCountValues => $"[{this.SetterNullText.Text}]|[{this.SetterOtherNullText.Text}]|[{VisualTree.TaggedTexts(this.NullTextItems, "P10", 1)}]";

    public string SourceValues => $"[{this.SourcePlural.Text}]|[{this.SourceNumbered.Text}]|[{this.SourceNamed.Text}]|[{this.SourceValue.Text}]|[{this.SourcePluralElement.Text}]|[{this.SourceNumberedElement.Text}]";

    public void Register(CheckRunner runner)
    {
        runner.Phased("E1", "[LocalizedEnum] member with [Localized], value change follows (E5)", () => this.StatusText.Text, "In progress", "I gang", "Venter", "Waiting");
        runner.Phased("E2", "[LocalizedEnum] member without [Localized] gives its name", () => this.FinishedText.Text, "Finished", "Finished");
        runner.Phased("E3", "enum without [LocalizedEnum] gives the member name", () => this.ShadeText.Text, "Dark", "Dark", "Light", "Light");
        runner.Phased("E4", "enum with Context=Short", () => this.ShortStatusText.Text, "In progress", "I gang (kort)", "Waiting", "Waiting");
        runner.Phased("F1", "'Signed in as {0}' with Argument0", () => this.SignedInText.Text, "Signed in as alice", "Logget ind som alice", "Logget ind som bob", "Signed in as bob");
        runner.Phased("F2", "'{0} costs {1:N2}' in the manager's culture", () => this.CostsText.Text, "Apple costs 1,234.50", "Apple koster 1.234,50", "Pear koster 99,50", "Pear costs 99.50");
        runner.Phased("F3", "'Total: {0:N2}' untranslated reformats on a culture change", () => this.TotalText.Text, "Total: 1,234.50", "Total: 1.234,50", "Total: 99,50", "Total: 99.50");
        runner.Phased("F4", "'Status: {0}' with an enum Value", () => this.StatusFormatText.Text, "Status: In progress", "Tilstand: I gang", "Tilstand: Venter", "Status: Waiting");
        runner.Phased("N1", "names from x:Bind paths (Done, Total)", () => this.NamedForward.Text, "3 of 10 files", "10 filer, 3 er færdige", "12 filer, 4 er færdige", "4 of 12 files");
        runner.Phased("N2", "da msgstr reorders the names", () => this.NamedReordered.Text, "2 files for alice", "alice har 2 filer", "bob har 5 filer", "5 files for bob");
        runner.Phased("N3", "same text, other order, same file (x:Name)", () => this.NamedReversed.Text, "3 of 10 files", "10 filer, 3 er færdige", "12 filer, 4 er færdige", "4 of 12 files");
        runner.Phased("N14", "Context='' is no context: the names are found", () => this.EmptyContextText.Text, Expect.Changing);
        runner.Phased("N15", "Text='{}{Done} of {Total} files' (the {} escape in a quoted value)", () => this.BraceEscapedText.Text, Expect.Changing);
        runner.Phased("N10", "element form <sgt:Arg Placeholder Value>", () => this.ElementFormText.Text, "3 of 10 files", "10 filer, 3 er færdige", "12 filer, 4 er færdige", "4 of 12 files");
        runner.Phased("L1", "plural with attached Count", () => this.FilesPluralText.Text, "2 files", "2 filer", "5 filer", "5 files");
        runner.Phased("L2", "named plural, Count=Total", () => this.NamedPluralText.Text, "3 of 10 files", "3 af 10 filer", "4 af 12 filer", "4 of 12 files");
        runner.Phased("H1", "numbered text without arguments: the hole shows empty (SGX0018)", () => this.HolesWithoutArguments.Text, "Signed in as ", "Logget ind som ", "Logget ind som ", "Signed in as ");
        runner.Phased("H2", "numbered text in a Setter, styled element without arguments: the hole shows empty", () => this.HolesInSetter.Text, "Signed in as ", "Logget ind som ", "Logget ind som ", "Signed in as ");
        runner.Phased("H3", "numbered text in a Setter takes the styled element's Argument0", () => this.HolesInSetterWithArgument.Text, "Signed in as Carol", "Logget ind som Carol", "Logget ind som Carol", "Signed in as Carol");
        runner.Check("Q0", "the Converter set by {StaticResource} reaches the extension (not the enum text In progress)", () => this.QStatus.Text, "Working…");
        runner.Phased("Q1", "Converter maps the Value to a text to translate, again after a language change", () => this.QStatus.Text, "Working…", "Arbejder…", "Venter", "Waiting");
        runner.Phased("Q2", "Converter with ConverterParameter=Short", () => this.QShort.Text, "Busy", "Optaget", "Venter", "Waiting");
        runner.Phased("Q3", "'Status: {0}' with a converted Value", () => this.QFormat.Text, "Status: Working…", "Tilstand: Arbejder…", "Tilstand: Venter", "Status: Waiting");
        runner.Phased("Q4", "the converter runs again with the new language while the number stays", () => this.QCulture.Text, "Total: 1,234.50", "Total: 1.234,50", "Total: 99,50", "Total: 99.50");
        runner.Phased("Q5", "Converter in a Style Setter, the styled element's Value", () => this.QSetter.Text, "Working…", "Arbejder…", "Venter", "Waiting");
        runner.Phased("Q7", "one Value, the text without and the tooltip with a Converter", () => this.QToolTip.Text + "|" + ToolTipService.GetToolTip(this.QToolTip), "In progress|Working…", "I gang|Arbejder…", "Venter|Venter", "Waiting|Waiting");
        runner.Phased("W1", "a live text as the Value is shown as its text and followed", () => this.WValue.Text, "2 files", "2 filer", "5 filer", "5 files");
        runner.Phased("W2", "a live text the Converter returns is shown as its text and followed", () => this.WConverter.Text, "1 file", "1 fil", "5 filer", "5 files");
        runner.Phased("W3", "a live text as the Value of a styled element is followed", () => this.WSetter.Text, "2 files", "2 filer", "5 filer", "5 files");
        runner.Phased("FL1", "a live LocalizedFormat as the Value is shown as its text and follows a change by index", () => this.LiveValue.Text, "Signed in as alice", "Logget ind som alice", "Logget ind som bob", "Signed in as bob");
        runner.Phased("FL2", "a live LocalizedPlural the Converter returns follows its Count", () => this.LiveConverter.Text, "2 files", "2 filer", "5 filer", "5 files");
        runner.Phased("FL3", "a live text as {0} of 'Status: {0}'", () => this.LiveFormat.Text, "Status: Signed in as alice", "Tilstand: Logget ind som alice", "Tilstand: Logget ind som bob", "Status: Signed in as bob");
        runner.Phased("FL4", "live texts in Style Setters (the Value, the Converter)", () => this.LiveSetter.Text + "|" + this.LiveSetterConverter.Text, "Signed in as alice|2 files", "Logget ind som alice|2 filer", "Logget ind som bob|5 filer", "Signed in as bob|5 files");
    }

    /// <summary>
    /// Gets the texts of the FL elements: the Value, the Converter, the format, and the Setter elements.
    /// </summary>
    /// <returns>The texts.</returns>
    public string ReadLiveTexts()
    {
        return $"{this.LiveValue.Text}|{this.LiveConverter.Text}|{this.LiveFormat.Text}|{this.LiveSetter.Text}|{this.LiveSetterConverter.Text}";
    }
}
