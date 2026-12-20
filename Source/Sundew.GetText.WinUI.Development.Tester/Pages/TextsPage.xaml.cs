// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TextsPage.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Pages;

using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Sundew.GetText.WinUI.Development.Tester.Testing;
using Sundew.GetText.WinUI.Development.Tester.ViewModels;

public sealed partial class TextsPage : UserControl
{
    public TextsPage()
    {
        this.InitializeComponent();
    }

    public MainViewModel ViewModel => MainViewModel.Shared;

    public string OpenFileValue => this.OpenFileText.Text;

    public void Register(CheckRunner runner)
    {
        runner.Phased("T1", "TextBlock.Text", () => this.OpenFileText.Text, "Open file", "Åbn fil");
        runner.Phased("T2", "Button.Content", () => this.SaveButton.Content, "Save", "Gem");
        runner.Phased("T3a", "MenuFlyoutItem.Text, Context=Menu", () => this.MenuOpenItem.Text, "Open", "Åbn (menu)");
        runner.Phased("T3b", "Button.Content, Context=Door", () => this.DoorButton.Content, "Open", "Lås op");
        runner.Phased("T4", "TextBox.Header", () => this.SearchTextBox.Header, "Search", "Søg");
        runner.Phased("T5", "TextBox.PlaceholderText", () => this.SearchTextBox.PlaceholderText, "Type to search", "Skriv for at søge");
        runner.Phased("T6", "<sgt:LocalizeExtension Text=Cancel/> as Button content", () => this.CancelButton.Content, "Cancel", "Annuller");
        runner.Phased("T7", "ToolTipService.ToolTip (attached)", () => ToolTipService.GetToolTip(this.TipButton), "Save the document", "Gem dokumentet");
        runner.Phased("T8", "AutomationProperties.Name (attached)", () => AutomationProperties.GetName(this.AutomationTextBox), "Search box", "Søgefelt");
        runner.Phased("T9a", "app control DP Card.Title", () => this.SummaryCard.Title, "Summary", "Resumé");
        runner.Phased("T9b", "library control DP LibraryLabel.Label", () => this.LibraryLabel.Label, "Summary", "Resumé");
        runner.Phased("T9c", "library control CLR property LibraryLabel.Caption", () => this.LibraryLabel.Caption, "Notes", "Noter");
        runner.Phased("R1", "Run.Text (decision 19)", () => this.SignedInRun.Text, "Signed in as", "Logget ind som");
        runner.Phased("R2", "Run.Text with Argument0", () => this.SignedInArgumentRun.Text, "Signed in as alice", "Logget ind som alice", "Logget ind som bob", "Signed in as bob");
        runner.Phased("M2", "app XAML {sgt:Localize} uses the app domain", () => this.AppOpenText.Text, "Open", "Åbn");
        runner.Phased("M3", "Domain= overrides the domain", () => this.DomainOpenText.Text, "Open", "Åbn (bibliotek)");
        runner.Phased("B1", "{Binding Source={sgt:Localize}} with an empty Path", () => this.BindingSourceText.Text, "Open file", "Åbn fil");
        runner.Phased("B2", "{Binding Source={sgt:Localize}, Path=Value}", () => this.BindingPathText.Text, "Save", "Gem");
    }
}
