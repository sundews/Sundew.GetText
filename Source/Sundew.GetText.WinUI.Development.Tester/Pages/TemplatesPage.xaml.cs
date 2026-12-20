// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TemplatesPage.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Pages;

using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Sundew.GetText.WinUI.Development.Tester.Testing;
using Sundew.GetText.WinUI.Development.Tester.ViewModels;
using WinRT;

public sealed partial class TemplatesPage : UserControl
{
    public TemplatesPage()
    {
        this.InitializeComponent();
        this.PairItems.ItemsSource = new List<Pair> { new Pair(21, 210), new Pair(22, 220) };
        this.ClassDictionaryHost.Content = new Pair(41, 410);
    }

    public MainViewModel ViewModel => MainViewModel.Shared;

    public string LibraryOpenValue => this.LibraryControl.OpenTextValue;

    public string PairItemsTexts => VisualTree.TaggedTexts(this.PairItems, "D1", 2);

    public TextBlock StyleChange => this.StyleChangeText;

    public TextBlock Themed => this.ThemedText;

    public StackPanel ThemeRoot => this.ThemeHost;

    public Style GetStyle(string key)
    {
        // Under NativeAOT CsWinRT can return a resource as an RCW of a base class (DependencyObject); the cast queries its native interface.
        return this.Resources.TryGetValue(key, out var value) && value is not null
            ? value as Style ?? value.As<Style>()
            : throw new InvalidOperationException($"The resource {key} is missing");
    }

    public void Register(CheckRunner runner)
    {
        runner.Phased("D1", "DataTemplate in an ItemsControl", () => VisualTree.TaggedTexts(this.PairItems, "D1", 2), "Unnamed|Unnamed", "Unavngivet|Unavngivet");
        runner.Phased("D3", "ControlTemplate in page resources", () => VisualTree.TaggedTexts(this.TemplateTextHost, "D3", 1), "Template text", "Skabelontekst");
        runner.Phased("D4a", "library Generic.xaml ControlTemplate, {l:Localize}", () => this.LibraryCard.TitleBlock?.Text, "Card title", "Korttitel");
        runner.Phased("D4b", "library Generic.xaml named text, identified by its keys", () => this.LibraryCard.NamedBlock?.Text, Expect.LibraryChanging);
        runner.Phased("D5", "ControlTemplate in App.xaml", () => VisualTree.TaggedTexts(this.AppTemplateHost, "D5", 1), "From App", "Fra App");
        runner.Phased("S1", "explicit style Setter (ToolTipService.ToolTip)", () => ToolTipService.GetToolTip(this.ExplicitStyleButton), "Save the document", "Gem dokumentet");
        runner.Phased("S2", "implicit style Setter (CheckBox.Content)", () => this.RememberCheckBox.Content, "Remember me", "Husk mig");
        runner.Phased("S3a", "two redirects in one style: Content", () => this.HelpButton.Content, "Help", "Hjælp");
        runner.Phased("S3b", "two redirects in one style: AutomationProperties.Name", () => AutomationProperties.GetName(this.HelpButton), "Open the help", "Åbn hjælpen");
        runner.Phased("S4", "a local value wins over the style", () => ToolTipService.GetToolTip(this.LocalTipButton), "Local", "Local");
        runner.Phased("S5", "Setter in a ResourceDictionary file", () => ToolTipService.GetToolTip(this.DictionaryTipButton), "Dictionary tip", "Ordbogstip");
        runner.Phased("S10", "named text in a Setter: raw holes, never the names of another usage in the Setter's file", () => this.SetterNamedText.Text, Expect.Raw);
        runner.Phased("S11", "named text in a Setter: the element form on the styled element names the arguments", () => this.SetterElementFormText.Text, Expect.Fixed(3, 10));
        runner.Phased("N4", "same text in another app file, other order", () => this.AppTwin.Value, Expect.Changing);
        runner.Phased("N4b", "the library's Views/Twin.xaml, same relative path", () => VisualTree.TaggedTexts(this.LibraryTwin, "LibraryTwin", 1), Expect.LibraryChanging);
        runner.Phased("N5", "library UserControl, other order", () => VisualTree.TaggedTexts(this.LibraryControl, "N5", 1), Expect.LibraryChanging);
        runner.Phased("N6", "DataTemplate, other order (RootObject)", () => VisualTree.TaggedTexts(this.PairItems, "N6", 2), Expect.Join(Expect.Fixed(21, 210), Expect.Fixed(22, 220)));
        runner.Phased("N7", "ControlTemplate in a ResourceDictionary merged by Source", () => VisualTree.TaggedTexts(this.SourceDictionaryHost, "N7", 1), Expect.Fixed(31, 310));
        runner.Phased("N8", "DataTemplate in an x:Class ResourceDictionary", () => VisualTree.TaggedTexts(this.ClassDictionaryHost, "N8", 1), Expect.Fixed(41, 410));
        runner.Phased("N11a", "library without the generator: raw holes, never swapped values", () => this.RawControl.RawValue, Expect.Raw);
        runner.Phased("N11b", "library without the generator: the element form names the arguments", () => this.RawControl.ElementFormValue, Expect.Changing);
        runner.Phased("N13", "App.xaml template, other order than the window", () => VisualTree.TaggedTexts(this.AppTemplateHost, "N13", 1), Expect.Fixed(51, 510));
        runner.Phased("M1", "library {l:Localize} uses the library domain", () => this.LibraryControl.OpenTextValue, "Open", "Åbn (bibliotek)");
    }
}
