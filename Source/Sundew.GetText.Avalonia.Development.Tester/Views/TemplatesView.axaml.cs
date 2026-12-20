// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TemplatesView.axaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.Views;

using System.Linq;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using Sundew.GetText.Avalonia.Development.Tester.Testing;

/// <summary>
/// Shared values: style setters (S), a class style over another, ControlTemplates in a ControlTheme (T2-T5, N6) and a DataTemplate (T1).
/// </summary>
public partial class TemplatesView : UserControl
{
    public TemplatesView()
    {
        this.InitializeComponent();
    }

    internal string RowTexts => string.Join("|", this.Rows.GetVisualDescendants().OfType<TextBlock>().Select(x => x.Text));

    internal void Register(CheckRunner runner)
    {
        runner.Phased("S1a", "style setter, first element", () => ToolTip.GetTip(this.SaveFirst), Expect.Constant("Save", "Gem", "Speichern"));
        runner.Phased("S1b", "style setter, second element", () => ToolTip.GetTip(this.SaveSecond), Expect.Constant("Save", "Gem", "Speichern"));
        runner.Phased("S2", "class style over a style (IsBusy true, then false)", () => this.Trigger.Text, new[] { "Busy", "Optaget", "Klar", "Bereit", "Ready" });
        runner.Phased("S4a", "named setter, first element", () => this.NamedSetterFirst.Text, Expect.Changing);
        runner.Phased("S4b", "named setter, second element", () => this.NamedSetterSecond.Text, Expect.Changing);
        runner.Phased("S5", "plural setter with Count=Total", () => this.PluralSetter.Text, new[] { "3 of 10 files", "10 filer, 3 er færdige", "12 filer, 4 er færdige", "4 von 12 Dateien", "4 of 12 files" });
        runner.Phased("T2a", "ControlTemplate text, first instance", () => this.TemplatedFirst.PartText("PART_Text"), Expect.Constant("Template text", "Skabelontekst", "Vorlagentext"));
        runner.Phased("T2b", "ControlTemplate text, second instance", () => this.TemplatedSecond.PartText("PART_Text"), Expect.Constant("Template text", "Skabelontekst", "Vorlagentext"));
        runner.Phased("T3", "ControlTemplate named text with bindings", () => this.TemplatedFirst.PartText("PART_Named"), Expect.Changing);
        runner.Phased("T4a", "a style trigger overrides the template text (Template priority, decision 17)", () => this.TemplatedHot.PartText("PART_Text"), Expect.Constant("OVERRIDE", "OVERRIDE", "OVERRIDE"));
        runner.Phased("T4b", "a ControlTheme style trigger overrides the template text", () => this.TemplatedHot.PartText("PART_Theme"), Expect.Constant("WARM", "WARM", "WARM"));
        runner.Phased("T4c", "a template text without a trigger beside the overridden ones", () => this.TemplatedHot.PartText("PART_Named"), Expect.Changing);
        runner.Phased("N6a", "TemplateBinding argument named by its property (Tag)", () => this.TemplatedFirst.PartText("PART_Tag"), Expect.Constant("Blue tag", "Mærke Blue", "Etikett Blue"));
        runner.Phased("N6b", "TemplateBinding argument, second instance", () => this.TemplatedSecond.PartText("PART_Tag"), Expect.Constant("Red tag", "Mærke Red", "Etikett Red"));
        runner.Phased(
            "T1",
            "DataTemplate rows (a row is added after the switch)",
            () => this.RowTexts,
            new[]
            {
                "Unnamed|Alpha row|Unnamed|Beta row",
                "Unavngivet|Række Alpha|Unavngivet|Række Beta",
                "Unavngivet|Række Alpha|Unavngivet|Række Beta|Unavngivet|Række Gamma",
                "Unbenannt|Zeile Alpha|Unbenannt|Zeile Beta|Unbenannt|Zeile Gamma",
                "Unnamed|Alpha row|Unnamed|Beta row|Unnamed|Gamma row",
            });
    }
}
