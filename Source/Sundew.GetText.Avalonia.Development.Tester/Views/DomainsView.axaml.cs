// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DomainsView.axaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.Views;

using global::Avalonia.Controls;
using Sundew.GetText.Avalonia.Development.Tester.Testing;

/// <summary>
/// Catalog domains of XAML (decision 25): each library's texts come from its own catalogs.
/// </summary>
public partial class DomainsView : UserControl
{
    public DomainsView()
    {
        this.InitializeComponent();
    }

    internal void Register(CheckRunner runner)
    {
        runner.Phased("D1a", "{l:Localize} in the library's UserControl", () => this.LibraryControl.TextValue, Expect.Constant("Summary", "Resumé (bibliotek)", "Zusammenfassung (Bibliothek)"));
        runner.Phased("D1b", "{l:Plural} in the library's UserControl", () => this.LibraryControl.PluralValue, new[] { "3 items", "3 elementer", "1 element", "1 Element", "1 item" });
        runner.Phased("D1c", "<l:Localize> element syntax in the library's UserControl", () => this.LibraryControl.ElementValue, Expect.Constant("Hint", "Tip (bibliotek)", "Hinweis (Bibliothek)"));
        runner.Phased("D2a", "the library's ControlTheme setter used by the app", () => this.LibraryHintThemed.Text, Expect.Constant("Hint", "Tip (bibliotek)", "Hinweis (Bibliothek)"));
        runner.Phased("D2b", "the library's style used by the app", () => this.LibraryHintStyled.Text, Expect.Constant("Hint", "Tip (bibliotek)", "Hinweis (Bibliothek)"));
        runner.Phased("D4a", "library without the generator: domain from the avares URI", () => this.RawControl.TextValue, Expect.Constant("Summary", "Resumé (uden generator)", "Zusammenfassung (ohne Generator)"));
        runner.Phased("D4b", "library without the generator: named arguments in its own order", () => this.RawControl.NamedValue, new[] { "3 of 10 files", "10 filer i alt, 3 færdige", "12 filer i alt, 4 færdige", "12 Dateien insgesamt, 4 fertig", "4 of 12 files" });
        runner.Phased("D4c", "library without the generator: a DataTemplate in its UserControl", () => this.RawControl.TemplatedValue, Expect.Constant("Summary", "Resumé (uden generator)", "Zusammenfassung (ohne Generator)"));
        runner.Phased("D5", "library without the generator: its ControlTheme template through the URI", () => this.RawCard.FooterText, Expect.Constant("Card footer", "Kortfod (uden generator)", "Kartenfuß (ohne Generator)"));
        runner.Phased("D6a", "Domain= overrides the library's generated domain", () => this.LibraryControl.OverrideValue, Expect.Constant("Summary", "Resumé", "Zusammenfassung"));
    }
}
