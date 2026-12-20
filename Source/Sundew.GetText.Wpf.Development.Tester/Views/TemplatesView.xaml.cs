// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TemplatesView.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Development.Tester.Views;

using System.Linq;
using System.Windows.Controls;
using Sundew.GetText.Wpf.Development.Tester.Testing;

/// <summary>
/// Shared values: style setters (S), a DataTrigger, ControlTemplates (T2-T4, N6) and a DataTemplate (T1).
/// </summary>
public partial class TemplatesView : UserControl
{
    public TemplatesView()
    {
        this.InitializeComponent();
    }

    internal string RowTexts => string.Join("|", VisualTree.Descendants<TextBlock>(this.Rows).Select(x => x.Text));

    internal void Register(CheckRunner runner)
    {
        runner.Phased("S1a", "style setter, first element", () => this.SaveFirst.ToolTip, Expect.Constant("Save", "Gem", "Speichern"));
        runner.Phased("S1b", "style setter, second element", () => this.SaveSecond.ToolTip, Expect.Constant("Save", "Gem", "Speichern"));
        runner.Phased("S2", "DataTrigger setter over a style setter (IsBusy true, then false)", () => this.Trigger.Text, new[] { "Busy", "Optaget", "Klar", "Bereit", "Ready" });
        runner.Phased("S4a", "named setter, first element", () => this.NamedSetterFirst.Text, Expect.Changing);
        runner.Phased("S4b", "named setter, second element", () => this.NamedSetterSecond.Text, Expect.Changing);
        runner.Phased("S5", "plural setter with Count=Total", () => this.PluralSetter.Text, new[] { "3 of 10 files", "10 filer, 3 er færdige", "12 filer, 4 er færdige", "4 von 12 Dateien", "4 of 12 files" });
        runner.Phased("T2a", "ControlTemplate text, first instance", () => TemplatePart(this.TemplatedFirst, "PART_Text"), Expect.Constant("Template text", "Skabelontekst", "Vorlagentext"));
        runner.Phased("T2b", "ControlTemplate text, second instance", () => TemplatePart(this.TemplatedSecond, "PART_Text"), Expect.Constant("Template text", "Skabelontekst", "Vorlagentext"));
        runner.Phased("T3", "ControlTemplate named text with bindings", () => TemplatePart(this.TemplatedFirst, "PART_Named"), Expect.Changing);
        runner.Phased("N6a", "TemplateBinding argument named by its property (Tag)", () => TemplatePart(this.TemplatedFirst, "PART_Tag"), Expect.Constant("Blue tag", "Mærke Blue", "Etikett Blue"));
        runner.Phased("N6b", "TemplateBinding argument, second instance", () => TemplatePart(this.TemplatedSecond, "PART_Tag"), Expect.Constant("Red tag", "Mærke Red", "Etikett Red"));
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

    private static string? TemplatePart(Control control, string name)
    {
        return (control.Template?.FindName(name, control) as TextBlock)?.Text;
    }
}
