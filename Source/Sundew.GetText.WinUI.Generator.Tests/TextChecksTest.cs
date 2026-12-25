// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TextChecksTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Tests;

using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.WinUI.Generator.Resolution;
using Sundew.GetText.WinUI.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The checks of a XAML text itself: its formats (SGT3014, SGT3015), a named text in a Setter (SGT3107), and the values the table keys on
/// as the run time receives them (an empty Context, the {} escape).
/// </summary>
public class TextChecksTest
{
    [Test]
    public void Run_When_ANameIsWrittenWithDifferentFormats_Then_SGT3014Warns()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Price} = {Price:N2}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Price}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3014");
        result.GeneratorDiagnostics.Single().GetMessage().Should().Contain("{Price}, {Price:N2}");
        result.GeneratorDiagnostics.Single().Location.GetLineSpan().StartLinePosition.Line.Should().Be(4);
    }

    [Test]
    public void Run_When_ANameIsWrittenTwiceWithTheSameFormat_Then_NoDiagnostic()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Price:N2} = {Price:N2}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Price}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    [Arguments("{Price:.2f} kr", ".2f")]
    [Arguments("{0:.1%} done", ".1%")]
    [Arguments("{Price:>10}", ">10")]
    [Arguments("{Price:*^12}", "*^12")]
    [Arguments("{Price:,}", ",")]
    [Arguments("{Price:05d}", "05d")]
    [Arguments("{Price:%Y-%m-%d}", "%Y-%m-%d")]
    public void Run_When_AFormatLooksLikePython_Then_SGT3015Warns(string text, string format)
    {
        var project = new WinUITestProject().AddPage("Main", $$"""<TextBlock Text="{sgt:Localize Text='{{text}}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Price}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3015");
        result.GeneratorDiagnostics.Single().GetMessage().Should().Contain(":" + format + "}");
    }

    [Test]
    [Arguments("0.0%")]
    [Arguments("#,##0.0%")]
    [Arguments("0.0s")]
    public void Run_When_ADotNetFormatResemblesPython_Then_NoDiagnostic(string format)
    {
        var project = new WinUITestProject().AddPage("Main", $$"""<TextBlock Text="{sgt:Localize Text='{Price:{{format}}}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Price}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    public void Run_When_ASetterHasANamedText_Then_SGT3107WarnsAndTheSetterGetsNoEntry()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <StackPanel>
                <StackPanel.Resources>
                    <Style x:Key="Named" TargetType="TextBlock">
                        <Setter Property="Text" Value="{sgt:Localize Text='{Done} of {Total} files'}" />
                        <Setter Property="Tag" Value="{sgt:Localize Text='{0} items'}" />
                    </Style>
                </StackPanel.Resources>
            </StackPanel>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3107");
        result.GeneratorDiagnostics.Single().GetMessage().Should().Contain("{Done}, {Total}").And.Contain("<sgt:Arg");
        result.Result.Roots.Should().BeEmpty();
    }

    [Test]
    public void Run_When_TheContextIsEmpty_Then_TheEntryHasNoContextAsAtRunTime()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Done} items', Context=''}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.Result.Roots.Single().Entries.Single().Context.Should().BeNull();
        result.ArgumentNames.Should().Contain("Register(root, null, \"{Done} items\", null, null, new string?[] { \"Done\" }, null);");
    }

    [Test]
    public void Run_When_AQuotedTextStartsWithTheBraceEscape_Then_TheEntryHasTheTextWinUIPasses()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{}{Done} items'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.Result.Roots.Single().Entries.Single().Text.Should().Be("{Done} items");
    }

    [Test]
    [Arguments("l", new string[0])]
    [Arguments("sgt", new[] { "SGT3010", "SGT3108" })]
    public void Run_When_ALibraryThemeDictionaryHasANamedText_Then_OnlyTheApplicationsExtensionGivesSGT3108(string prefix, string[] expectedIds)
    {
        var project = new WinUITestProject("""
            namespace Probe.Library.Controls;

            public partial class Card : Microsoft.UI.Xaml.Controls.Control
            {
            }
            """).AsLibrary();
        var xaml = """
            <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                xmlns:l="using:Probe.Library"
                                xmlns:sgt="using:Sundew.GetText"
                                xmlns:controls="using:Probe.Library.Controls">
                <Style TargetType="controls:Card">
                    <Setter Property="Template">
                        <Setter.Value>
                            <ControlTemplate TargetType="controls:Card">
                                <TextBlock Text="{PREFIX:Localize Text='{Done} done'}" sgt:Localizations.Argument0="{Binding Done}" />
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>
            </ResourceDictionary>
            """.Replace("PREFIX", prefix);
        project.XamlFiles.Add(new XamlFile("C:/Probe/Themes/Generic.xaml", xaml, "ms-appx:///Probe.Library/Themes/Generic.xaml"));

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().BeEquivalentTo(expectedIds);
    }
}
