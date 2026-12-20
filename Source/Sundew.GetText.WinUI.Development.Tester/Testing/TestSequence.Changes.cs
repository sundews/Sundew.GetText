// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestSequence.Changes.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Testing;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;

/// <content>
/// Checks of changes after loading: an element's style changes (Setter redirects, decision 20) and the arguments of a XamlReader Binding
/// fallback change.
/// </content>
internal sealed partial class TestSequence
{
    private const string ReloadedStyle = "<Style" + Namespaces + " TargetType=\"TextBlock\"><Setter Property=\"Text\" Value=\"{sgt:Localize Text=Save}\" /></Style>";

    private static int CountTargets(DependencyObject element)
    {
        return (element.GetValue(Localizations.TargetsProperty) as List<object>)?.Count ?? 0;
    }

    private static bool HasLocalValue(DependencyObject element, DependencyProperty property)
    {
        return !ReferenceEquals(element.ReadLocalValue(property), DependencyProperty.UnsetValue);
    }

    private async Task CheckFallbackArgumentChanges()
    {
        SetCulture(English);
        if (this.namedFallback is not null)
        {
            foreach (var item in Localizations.GetArguments(this.namedFallback))
            {
                if (item is Arg { Name: "Done" } done)
                {
                    done.Value = 4;
                }
            }
        }

        this.numberedFallback?.SetValue(Localizations.Argument0Property, 5);
        await Delay(200);
        this.runner.Check("X5c", "XamlReader: the Binding fallback follows an element form value", () => this.namedFallback?.OnContent, Expect.English(4, 10));
        this.runner.Check("X6c", "XamlReader: the Binding fallback follows Argument0", () => this.numberedFallback?.OnContent, "5 of 10 files");
        SetCulture(Danish);
        await Delay(300);
        this.runner.Check("X5d", "XamlReader: and a language switch", () => this.namedFallback?.OnContent, Expect.Danish(4, 10));
        SetCulture(English);
        await Delay(300);
    }

    private async Task CheckStyleChanges()
    {
        var page = this.window.TemplatesView;
        var text = page.StyleChange;
        SetCulture(English);
        await Delay(200);
        this.runner.Check("S6a", "style change: the first localized style", () => text.Text, "Open file");
        text.Style = page.GetStyle("SaveTextStyle");
        await Delay(200);
        this.runner.Check("S6b", "style change: another localized style replaces the text", () => text.Text, "Save");
        this.runner.Check("S6c", "style change: one target, the new style's", CountTargets(text) == 1, $"{CountTargets(text)} targets");
        await this.Switch(Danish);
        this.runner.Check("S6d", "style change: the new style's text follows a switch", () => text.Text, "Gem");

        text.Style = page.GetStyle("PlainTextStyle");
        await Delay(200);
        this.runner.Check("S7a", "style change: a plain style shows its value", () => text.Text, "Plain");
        this.runner.Check("S7b", "style change: the written value is cleared", !HasLocalValue(text, TextBlock.TextProperty) && CountTargets(text) == 0, $"local value {HasLocalValue(text, TextBlock.TextProperty)}, {CountTargets(text)} targets");
        await this.Switch(English);
        this.runner.Check("S7c", "style change: the plain value stays after a switch", () => text.Text, "Plain");

        text.Style = page.GetStyle("OpenTextStyle");
        await Delay(200);
        this.runner.Check("S8a", "style change: back to a localized style", () => text.Text, "Open file");
        await this.Switch(Danish);
        this.runner.Check("S8b", "style change: and it follows a switch", () => text.Text, "Åbn fil");

        // An equal style loaded again (a dictionary loaded per page) redirects to the same slot.
        var first = XamlReader.Load(ReloadedStyle) as Style;
        var second = XamlReader.Load(ReloadedStyle) as Style;
        text.Style = first;
        await Delay(200);
        this.runner.Check("S8c", "an equal style loaded again: the first", () => text.Text, "Gem");
        text.Style = second;
        await Delay(200);
        await this.Switch(English);
        this.runner.Check("S8d", "an equal style loaded again: the second follows a switch", () => text.Text, "Save");

        text.Style = null;
        await Delay(200);
        this.runner.Check("S8e", "style removed: the written value is cleared", () => text.Text, string.Empty);
        await this.Switch(Danish);
        this.runner.Check("S8f", "style removed: nothing is written after a switch", () => text.Text, string.Empty);

        await this.Switch(English);
        var themed = page.Themed;
        this.runner.Check("S9a", "ThemeResource style (Light)", () => themed.Text, "Open file");
        page.ThemeRoot.RequestedTheme = ElementTheme.Dark;
        await Delay(300);
        this.runner.Check("S9b", "ThemeResource style: the Dark style applies", () => Math.Round(themed.Opacity, 2).ToString(CultureInfo.InvariantCulture), "0.8");
        await this.Switch(Danish);
        this.runner.Check("S9c", "ThemeResource style after a theme change follows a switch", () => themed.Text, "Åbn fil");
        page.ThemeRoot.RequestedTheme = ElementTheme.Light;
        await this.Switch(English);
        this.runner.Check("S9d", "ThemeResource style back to Light follows a switch", () => themed.Text, "Open file");
    }

    private async Task Switch(CultureInfo culture)
    {
        SetCulture(culture);
        await Delay(300);
    }
}
