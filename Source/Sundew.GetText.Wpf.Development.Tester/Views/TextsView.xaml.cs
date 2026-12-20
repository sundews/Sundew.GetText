// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TextsView.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Development.Tester.Views;

using System.Windows.Automation;
using System.Windows.Controls;
using Sundew.GetText.Wpf.Development.Tester.Testing;

/// <summary>
/// Plain texts on the targets WPF offers (A1-A7), element syntax (E), {Binding Source=} (B) and the late catalogs (R2).
/// </summary>
public partial class TextsView : UserControl
{
    public TextsView()
    {
        this.InitializeComponent();
    }

    internal void Register(CheckRunner runner)
    {
        runner.Phased("A1", "plain text", () => this.OpenFile.Text, Expect.Constant("Open file", "Åbn fil", "Datei öffnen"));
        runner.Phased("A2a", "no context", () => this.OpenPlain.Text, Expect.Constant("Open", "Åbn", "Öffnen"));
        runner.Phased("A2b", "Context=Menu", () => this.OpenMenu.Text, Expect.Constant("Open", "Åbn (menu)", "Öffnen (Menü)"));
        runner.Phased("A2c", "Context=Door", () => this.OpenDoor.Text, Expect.Constant("Open", "Lås op", "Aufschließen"));
        runner.Phased("A3", "Run.Text", () => this.SignedInRun.Text, Expect.Constant("Signed in as", "Logget ind som", "Angemeldet als"));
        runner.Phased("A9a", "MenuItem.Header with Context=Menu", () => this.OpenMenuItem.Header, Expect.Constant("Open", "Åbn (menu)", "Öffnen (Menü)"));
        runner.Phased("A9b", "Button.Content and ToolTip", () => this.SaveButton.Content + "|" + this.SaveButton.ToolTip, Expect.Constant("Save|Save the document", "Gem|Gem dokumentet", "Speichern|Dokument speichern"));
        runner.Phased("A9c", "Button.Content with Context=Door", () => this.DoorButton.Content, Expect.Constant("Open", "Lås op", "Aufschließen"));
        runner.Phased("E3", "element syntax in Button.Content", () => this.CancelButton.Content, Expect.Constant("Cancel", "Annuller", "Abbrechen"));
        runner.Phased("A4a", "attached AutomationProperties.Name", () => AutomationProperties.GetName(this.SearchBox), Expect.Constant("Search box", "Søgefelt", "Suchfeld"));
        runner.Phased("A4b", "ToolTip", () => this.SearchBox.ToolTip, Expect.Constant("Save the document", "Gem dokumentet", "Dokument speichern"));
        runner.Phased("A5", "own control's dependency property", () => this.OwnCard.Title, Expect.Constant("Summary", "Resumé", "Zusammenfassung"));
        runner.Phased("A6", "library control's dependency property set by app XAML (app domain)", () => this.LibraryCard.Title, Expect.Constant("Notes", "Noter", "Notizen"));
        runner.Phased("A7", "DataGridTextColumn.Header", () => this.NameColumn.Header, Expect.Constant("Name", "Navn", "Bezeichnung"));
        runner.Phased("E1", "element syntax <sgt:LocalizeExtension>", () => this.ElementLong.Text, Expect.Constant("Cancel", "Annuller", "Abbrechen"));
        runner.Phased("E2", "element syntax <sgt:Localize>", () => this.ElementShort.Text, Expect.Constant("Cancel", "Annuller", "Abbrechen"));
        runner.Phased("B1", "{Binding Source={sgt:Localize}} on TextBlock.Text", () => this.SourceBlock.Text, Expect.Constant("Open", "Åbn", "Öffnen"));
        runner.Phased("B2", "{Binding Source={sgt:Localize}} on TextBox.Text (OneWay)", () => this.SourceBox.Text, Expect.Constant("Open", "Åbn (menu)", "Öffnen (Menü)"));
        runner.Phased("D6b", "Domain= in app XAML names the library", () => this.DomainOverride.Text, Expect.Constant("Summary", "Resumé (bibliotek)", "Zusammenfassung (Bibliothek)"));
        runner.Phased("D3", "library ControlTemplate in Generic.xaml ({l:Localize}): the library's text", () => this.LibraryCard.FooterText, Expect.Constant("Card footer", "Kortfod (bibliotek)", "Kartenfuß (Bibliothek)"));
        runner.Phased("S6", "style setter in App.xaml", () => this.AppHint.Text, Expect.Constant("App hint", "App-tip", "App-Hinweis"));
    }
}
