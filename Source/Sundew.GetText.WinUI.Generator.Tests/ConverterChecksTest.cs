// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConverterChecksTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Tests;

using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.WinUI.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The Converter and ConverterParameter of {sgt:Localize} on WinUI: SGT3019 on a plural, SGT3020 without a Value to convert or a text that
/// does not show it, SGT3021 for a parameter without a converter and SGT3009 for a binding.
/// </summary>
public class ConverterChecksTest
{
    [Test]
    [Arguments("""<TextBlock Text="{sgt:Localize Converter={StaticResource StatusToText}}" sgt:Localizations.Value="{x:Bind ViewModel.Status, Mode=OneWay}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize Converter={StaticResource StatusToText}, ConverterParameter=Short}" sgt:Localizations.Value="{x:Bind ViewModel.Status}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize Text='Status: {0}', Converter={StaticResource StatusToText}}" sgt:Localizations.Value="{x:Bind ViewModel.Status}" />""")]
    [Arguments("""<TextBlock sgt:Localizations.Value="{x:Bind ViewModel.Status}"><TextBlock.Text><sgt:Localize><sgt:Localize.Converter><StaticResource ResourceKey="StatusToText" /></sgt:Localize.Converter></sgt:Localize></TextBlock.Text></TextBlock>""")]
    [Arguments("""<StackPanel><StackPanel.Resources><Style x:Key="Converted" TargetType="TextBlock"><Setter Property="Text" Value="{sgt:Localize Converter={StaticResource StatusToText}}" /></Style></StackPanel.Resources></StackPanel>""")]
    [Arguments("""<TextBlock Text="{sgt:Localize Converter={StaticResource StatusToText}}"><sgt:Localizations.Value><x:String>Ready</x:String></sgt:Localizations.Value></TextBlock>""")]
    [Arguments("""<TextBlock Text="{sgt:Localize Text='Status: {0}', Converter={StaticResource StatusToText}}" sgt:Localizations.Value="{x:Bind ViewModel.Status}" sgt:Localizations.Argument1="{x:Bind ViewModel.Other}" />""")]
    public void Run_When_TheConverterHasAValue_Then_NothingIsReported(string body)
    {
        var result = WinUIGeneratorHarness.Run(new WinUITestProject().AddPage("Main", body));

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    public void Run_When_APluralHasAConverterAndAParameter_Then_SGT3019IsReportedForEach()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Plural Text='One file', PluralText='Many files', Converter={StaticResource Count}, ConverterParameter=x}" sgt:Localizations.Count="{x:Bind ViewModel.Count}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal(new[] { "SGT3019", "SGT3019" }, WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics[0].GetMessage().Should().Be("{Plural} takes no Converter: a plural is counted by a number, so convert the count in its binding instead (the x:Bind of sgt:Localizations.Count)");
        result.GeneratorDiagnostics[1].GetMessage().Should().StartWith("{Plural} takes no ConverterParameter:");
    }

    [Test]
    public void Run_When_TheElementSetsNoValue_Then_SGT3020SaysTheConverterIsNeverCalled()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text=Open, Converter={StaticResource StatusToText}}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal(new[] { "SGT3020" }, WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        var diagnostic = result.GeneratorDiagnostics.Single();
        diagnostic.Severity.Should().Be(Microsoft.CodeAnalysis.DiagnosticSeverity.Warning);
        diagnostic.GetMessage().Should().Be("{Localize} has a Converter, but <TextBlock> sets no sgt:Localizations.Value, so the converter is never called; set sgt:Localizations.Value on the element");
    }

    [Test]
    [Arguments("""<TextBlock Text="{sgt:Localize Text=Hello, Converter={StaticResource StatusToText}}" sgt:Localizations.Value="{x:Bind ViewModel.Status}" />""", "{Localize} has a Converter, but its text 'Hello' has no {0} that shows sgt:Localizations.Value, so the converter is never called; add {0} to the text, or remove the text to show the Value alone")]
    [Arguments("""<TextBlock Text="{sgt:Localize Text='Status: {0}', Converter={StaticResource StatusToText}}" sgt:Localizations.Value="{x:Bind ViewModel.Status}" sgt:Localizations.Argument0="{x:Bind ViewModel.Other}" />""", "{Localize} has a Converter, but sgt:Localizations.Argument0 of <TextBlock> fills {0} instead of the Value, so the converter is never called; remove Argument0, or the Value and the Converter")]
    [Arguments("""<StackPanel><StackPanel.Resources><Style x:Key="Converted" TargetType="TextBlock"><Setter Property="Text" Value="{sgt:Localize Text=Hello, Converter={StaticResource StatusToText}}" /></Style></StackPanel.Resources></StackPanel>""", "{Localize} has a Converter, but its text 'Hello' has no {0} that shows sgt:Localizations.Value, so the converter is never called; add {0} to the text, or remove the text to show the Value alone")]
    public void Run_When_TheValueIsNeverShown_Then_SGT3020SaysWhy(string body, string message)
    {
        var result = WinUIGeneratorHarness.Run(new WinUITestProject().AddPage("Main", body));

        result.Ids.Should().Equal(new[] { "SGT3020" }, WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage().Should().Be(message);
    }

    [Test]
    public void Run_When_ATranslationSourceHasAConverter_Then_SGT3020SaysItGetsNoValue()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{Binding Source={sgt:Localize Text=Open, Converter={StaticResource StatusToText}}}" sgt:Localizations.Value="{x:Bind ViewModel.Status}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal(new[] { "SGT3020" }, WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage().Should().Contain("as the Source of a binding it gets no Value of its element").And.Contain("set the property to {Localize ...} itself");
    }

    [Test]
    public void Run_When_AParameterHasNoConverter_Then_SGT3021IsReported()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text=Open, ConverterParameter=Short}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal(new[] { "SGT3021" }, WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage().Should().Be("{Localize} has a ConverterParameter but no Converter, so the parameter is ignored");
    }

    [Test]
    public void Run_When_TheConverterIsABinding_Then_SGT3009IsReported()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Converter={Binding StatusConverter}}" sgt:Localizations.Value="{x:Bind ViewModel.Status}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal(new[] { "SGT3009" }, WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
    }
}
