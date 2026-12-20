// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizeExtensionTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System.Threading.Tasks;
using System.Windows.Controls;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using Sundew.GetText.Wpf.Tests.Infrastructure;
using TUnit.Core;
using TUnit.Core.Executors;

/// <summary>
/// {sgt:Localize} on a dependency property: what it shows, and that it follows a language change.
/// </summary>
[NotInParallel]
[TestExecutor<STAThreadExecutor>]
public class LocalizeExtensionTest
{
    private const string TestDomain = "Sundew.GetText.Wpf.Tests";

    [Test]
    public async Task Localize_When_TheLanguageChanges_Then_ThePlainTextFollows()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfPlain", new DictionaryCatalogSource().Add("da", "Open", "Åbn"));
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize Open, Domain=WpfPlain}" />""");

        block.Text.Should().Be("Open");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        block.Text.Should().Be("Åbn");
    }

    [Test]
    public async Task Localize_When_AContextIsGiven_Then_TheParticularTextIsShown()
    {
        using var language = new LanguageScope("da");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfContext", new DictionaryCatalogSource().Add("da", "Open", "Åbn").AddParticular("da", "Menu", "Open", "Åbn..."));
        var panel = WpfXaml.Parse<StackPanel>("""<StackPanel><TextBlock Text="{sgt:Localize Open, Domain=WpfContext}" /><TextBlock Text="{sgt:Localize Open, Context=Menu, Domain=WpfContext}" /></StackPanel>""");
        await WpfXaml.Pump();

        Text(panel, 0).Should().Be("Åbn");
        Text(panel, 1).Should().Be("Åbn...");
    }

    [Test]
    public async Task Localize_When_TheMsgstrIsTheSameInTheNewLanguage_Then_TheNumberIsFormattedAgain()
    {
        using var language = new LanguageScope("en");
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize 'Balance: {0:N2}', Argument0={Binding Balance}, Domain=WpfReformat}" />""");
        block.DataContext = new ViewModel { Balance = 1234.5m };
        await WpfXaml.Pump();

        block.Text.Should().Be("Balance: 1,234.50");
        LanguageScope.Set("de");
        await WpfXaml.Pump();

        block.Text.Should().Be("Balance: 1.234,50");
    }

    [Test]
    public async Task Localize_When_ABoundArgumentChanges_Then_TheTextFollows()
    {
        using var language = new LanguageScope("en");
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize 'Signed in as {0}', Argument0={Binding UserName}, Domain=WpfBound}" />""");
        var model = new ViewModel { UserName = "Carol" };
        block.DataContext = model;
        await WpfXaml.Pump();

        block.Text.Should().Be("Signed in as Carol");
        model.UserName = "Dave";
        await WpfXaml.Pump();

        block.Text.Should().Be("Signed in as Dave");
    }

    [Test]
    public async Task Localize_When_AnArgumentIsAConstant_Then_ItIsFormatted()
    {
        using var language = new LanguageScope("en");
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBlock Text="{sgt:Localize 'Signed in as {0}', Argument0=Carol, Domain=WpfConstant}" />
                <TextBlock Text="{sgt:Localize 'Signed in as {0}', Carol, Domain=WpfConstant}" />
                <TextBlock Text="{sgt:Localize '{}{Who} signed in', {sgt:Arg Who, Carol}, Domain=WpfConstant}" />
            </StackPanel>
            """);
        await WpfXaml.Pump();

        Text(panel, 0).Should().Be("Signed in as Carol");
        Text(panel, 1).Should().Be("Signed in as Carol");
        Text(panel, 2).Should().Be("Carol signed in");
    }

    [Test]
    public async Task Localize_When_NamedArgumentsArePositional_Then_TheTranslationMayReorderThem()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfNamed", new DictionaryCatalogSource().Add("da", "{Done} of {Total} files", "{Total} filer, {Done} færdige"));
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize '{}{Done} of {Total} files', {Binding Done}, {Binding Sub.Total}, Domain=WpfNamed}" />""");
        block.DataContext = new ViewModel { Done = 2, Total = 7 };
        await WpfXaml.Pump();

        block.Text.Should().Be("2 of 7 files");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        block.Text.Should().Be("7 filer, 2 færdige");
    }

    [Test]
    public async Task Localize_When_ArgumentsAreNamedWithArg_Then_TheNamesComeFromArg()
    {
        using var language = new LanguageScope("en");
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBlock Text="{sgt:Localize '{}{Who} has {Count} files', {sgt:Arg Count, {Binding FileCount}}, {sgt:Arg Who, {Binding UserName}}, Domain=WpfArg}" />
                <TextBlock>
                    <TextBlock.Text>
                        <sgt:Localize Text="{}{Who} has {Count} files" Domain="WpfArg">
                            <sgt:Arg Name="Count" Value="{Binding FileCount}" />
                            <sgt:Arg Name="Who" Value="{Binding UserName}" />
                        </sgt:Localize>
                    </TextBlock.Text>
                </TextBlock>
                <TextBlock>
                    <TextBlock.Text>
                        <sgt:LocalizeExtension Text="{}{UserName} has {FileCount:N1} files" Domain="WpfArg">
                            <Binding Path="FileCount" />
                            <Binding Path="UserName" />
                        </sgt:LocalizeExtension>
                    </TextBlock.Text>
                </TextBlock>
            </StackPanel>
            """);
        panel.DataContext = new ViewModel { UserName = "Carol", FileCount = 3 };
        await WpfXaml.Pump();

        Text(panel, 0).Should().Be("Carol has 3 files");
        Text(panel, 1).Should().Be("Carol has 3 files");
        Text(panel, 2).Should().Be("Carol has 3.0 files");
    }

    [Test]
    public async Task Localize_When_AnArgumentHasNoName_Then_ItFillsTheHoleAtItsPosition()
    {
        using var language = new LanguageScope("en");
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize '{}{Who} signed in', {Binding}, Domain=WpfUnnamed}" />""");
        block.DataContext = "Carol";
        await WpfXaml.Pump();

        block.Text.Should().Be("Carol signed in");
    }

    [Test]
    public async Task Localize_When_ANameHasNoArgument_Then_TheHoleShowsRaw()
    {
        using var language = new LanguageScope("en");
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize '{}{Done} of {Total} files', {Binding Done}, {sgt:Arg Other, {Binding Total}}, Domain=WpfMissing}" />""");
        block.DataContext = new ViewModel { Done = 2, Total = 7 };
        await WpfXaml.Pump();

        block.Text.Should().Be("2 of {Total} files");
    }

    [Test]
    public async Task Localize_When_TheMsgstrHasOtherNames_Then_TheMsgidIsShown()
    {
        using var language = new LanguageScope("da");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfMismatch", new DictionaryCatalogSource().Add("da", "{Done} files", "{Gjort} filer"));
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize '{}{Done} files', {Binding Done}, Domain=WpfMismatch}" />""");
        block.DataContext = new ViewModel { Done = 2 };
        await WpfXaml.Pump();

        block.Text.Should().Be("2 files");
    }

    [Test]
    public async Task Localize_When_TheValueIsAnEnum_Then_ItsTextIsShownInItsContext()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs(TestDomain, new DictionaryCatalogSource()
            .AddParticular("da", "JobState", "In progress", "I gang")
            .AddParticular("da", "Short", "In progress", "Igang")
            .Add("da", "Status: {0}", "Status: {0}"));
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBlock Text="{sgt:Localize Value={Binding State}}" />
                <TextBlock Text="{sgt:Localize Value={Binding State}, Context=Short}" />
                <TextBlock Text="{sgt:Localize 'Status: {0}', Value={Binding State}, Domain=Sundew.GetText.Wpf.Tests}" />
            </StackPanel>
            """);
        panel.DataContext = new ViewModel { State = JobState.InProgress };
        await WpfXaml.Pump();

        Text(panel, 0).Should().Be("In progress");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        Text(panel, 0).Should().Be("I gang");
        Text(panel, 1).Should().Be("Igang");
        Text(panel, 2).Should().Be("Status: I gang");
    }

    [Test]
    public async Task Localize_When_TheValueIsAString_Then_ItIsTranslatedAsAMsgid()
    {
        using var language = new LanguageScope("da");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfValue", new DictionaryCatalogSource().Add("da", "Carol", "Karoline"));
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize Value={Binding UserName}, Domain=WpfValue}" />""");
        block.DataContext = new ViewModel { UserName = "Carol" };
        await WpfXaml.Pump();

        block.Text.Should().Be("Karoline");
    }

    [Test]
    public async Task Localize_When_ThereIsNoTextAndNoValue_Then_ItShowsNothingAndTraces()
    {
        using var language = new LanguageScope("en");
        using var trace = new TraceRecorder("has no text");

        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize}" />""");
        await WpfXaml.Pump();

        block.Text.Should().BeEmpty();
        trace.Messages.Should().ContainSingle();
    }

    [Test]
    public async Task Localize_When_TheLanguageChangesOnAnotherThread_Then_TheTextUpdatesOnTheUIThread()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfThread", new DictionaryCatalogSource().Add("da", "Open", "Åbn").Add("da", "{0} files", "{0} filer"));
        var panel = WpfXaml.Parse<StackPanel>("""<StackPanel><TextBlock Text="{sgt:Localize Open, Domain=WpfThread}" /><TextBlock Text="{sgt:Localize '{}{0} files', 3, Domain=WpfThread}" /></StackPanel>""");
        await WpfXaml.Pump();

        await Task.Run(() => LanguageScope.Set("da"));
        await WpfXaml.Pump();

        Text(panel, 0).Should().Be("Åbn");
        Text(panel, 1).Should().Be("3 filer");
    }

    private static string Text(Panel panel, int index)
    {
        return ((TextBlock)panel.Children[index]).Text;
    }
}
