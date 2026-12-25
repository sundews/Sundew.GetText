// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizeExtensionTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System.Globalization;
using System.Linq;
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
    public async Task Localize_When_TheXamlIsLoadedInsideAScope_Then_ItFollowsTheManagerOfTheScope()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfScope", new DictionaryCatalogSource().Add("da", "Open", "Åbn").Add("de", "Open", "Öffnen"));
        var danish = new LocalizationManager(CultureInfo.GetCultureInfo("da"));
        TextBlock scoped;
        using (danish.Use())
        {
            scoped = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize Open, Domain=WpfScope}" />""");
        }

        var outside = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize Open, Domain=WpfScope}" />""");
        await WpfXaml.Pump();

        scoped.Text.Should().Be("Åbn");
        outside.Text.Should().Be("Open");
        danish.Culture = CultureInfo.GetCultureInfo("de");
        await WpfXaml.Pump();
        scoped.Text.Should().Be("Öffnen");
        outside.Text.Should().Be("Open");
        LanguageScope.Set("da");
        await WpfXaml.Pump();
        scoped.Text.Should().Be("Öffnen");
        outside.Text.Should().Be("Åbn");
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
    public async Task LocalizeAndPlural_When_TheTranslationWritesAFormat_Then_ItWins()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfFormats", new DictionaryCatalogSource()
            .Add("da", "Saldo {Balance}", "Balance {Balance:N0}")
            .Add("da", "Saldo {0:N2}", "Balance {0,10}")
            .Add("da", "{FileCount} file", "{FileCount} fil", "{FileCount:N2} filer")
            .Add("da", "{0:N1} file", "{0:N0} fil", "{0:Q} filer"));
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
              <TextBlock Text="{sgt:Localize 'Saldo {Balance:N2}', {Binding Balance}, Domain=WpfFormats}" />
              <TextBlock Text="{sgt:Localize 'Saldo {0:N2}', {Binding Balance}, Domain=WpfFormats}" />
              <TextBlock Text="{sgt:Plural '{}{FileCount:N1} file', '{}{FileCount:N1} files', Count={Binding FileCount}, Domain=WpfFormats}" />
              <TextBlock Text="{sgt:Plural '{}{0:N1} file', '{}{0:N1} files', Count={Binding FileCount}, Domain=WpfFormats}" />
            </StackPanel>
            """);
        var model = new ViewModel { Balance = 1234.6m, FileCount = 1 };
        panel.DataContext = model;
        await WpfXaml.Pump();

        Enumerable.Range(0, 4).Select(x => Text(panel, x)).Should().Equal("Saldo 1,234.60", "Saldo 1,234.60", "1.0 file", "1.0 file");
        LanguageScope.Set("da");
        await WpfXaml.Pump();
        Enumerable.Range(0, 4).Select(x => Text(panel, x)).Should().Equal("Balance 1.235", "Balance   1.234,60", "1,0 fil", "1 fil");
        model.FileCount = 1200;
        await WpfXaml.Pump();

        Enumerable.Range(0, 4).Select(x => Text(panel, x)).Should().Equal("Balance 1.235", "Balance   1.234,60", "1.200,00 filer", "1.200,0 filer");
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
                            <sgt:Arg Placeholder="Count" Value="{Binding FileCount}" />
                            <sgt:Arg Placeholder="Who" Value="{Binding UserName}" />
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
    [Arguments("{sgt:Localize '{}{Who} signed in', {Binding}, Domain=WpfUnnamed}", "{Who} signed in")]
    [Arguments("{sgt:Localize '{}{Who} signed in', {Binding [0]}, Domain=WpfUnnamed}", "{Who} signed in")]
    [Arguments("{sgt:Localize '{}{Who} signed in', Carol, Domain=WpfUnnamed}", "{Who} signed in")]
    [Arguments("{sgt:Localize '{}{Who} signed in', Argument0=Carol, Domain=WpfUnnamed}", "{Who} signed in")]
    [Arguments("{sgt:Localize '{}{Who} signed in', Argument0={sgt:Localize Carol}, Domain=WpfUnnamed}", "{Who} signed in")]
    [Arguments("{sgt:Localize '{}{Text} signed in', {Binding Source={sgt:Localize Carol}}, Domain=WpfUnnamed}", "{Text} signed in")]
    [Arguments("{sgt:Localize '{}{0} and {Who}', {Binding}, Domain=WpfUnnamed}", "Carol and {Who}")]
    [Arguments("{sgt:Localize '{}{Who} and {0}', {Binding}, Domain=WpfUnnamed}", "{Who} and {0}")]
    [Arguments("{sgt:Localize '{}{0} and {1}', {Binding}, Dave, Domain=WpfUnnamed}", "Carol and Dave")]
    [Arguments("{sgt:Localize '{}{Length} of {Who}', {Binding Length}, {Binding}, Domain=WpfUnnamed}", "5 of {Who}")]
    public async Task Localize_When_AnArgumentHasNoName_Then_ItFillsOnlyTheHoleWithItsNumber(string usage, string text)
    {
        using var language = new LanguageScope("en");
        var block = WpfXaml.Parse<TextBlock>("<TextBlock Text=\"" + usage + "\" />");
        block.DataContext = "Carol";
        await WpfXaml.Pump();

        block.Text.Should().Be(text);
    }

    [Test]
    [Arguments("{Binding Text, Source={sgt:Localize Carol}}")]
    [Arguments("{Binding Source={sgt:Localize Carol}, Path=Text}")]
    [Arguments("{Binding Text, Source={x:Static local:LiveTexts.Carol}}")]
    [Arguments("{sgt:Arg ' Text ', {Binding}}")]
    public async Task Localize_When_ThePathOrPlaceholderIsWritten_Then_ItNamesTheArgument(string argument)
    {
        using var language = new LanguageScope("en");
        var block = WpfXaml.Parse<TextBlock>("<TextBlock Text=\"{sgt:Localize '{}{Text} signed in', " + argument + ", Domain=WpfNamedByPath}\" />");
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

    [Test]
    public async Task Localize_When_TheCatalogsChangeOnAnotherThread_Then_TheTextUpdatesOnTheUIThread()
    {
        using var language = new LanguageScope("da");
        var panel = WpfXaml.Parse<StackPanel>("""<StackPanel><TextBlock Text="{sgt:Localize Open, Domain=WpfReload}" /><TextBlock Text="{sgt:Localize '{}{0} files', 3, Domain=WpfReload}" /></StackPanel>""");
        await WpfXaml.Pump();
        Text(panel, 0).Should().Be("Open");

        // As a .po file that was saved does, from a thread of the thread pool.
        using var catalogs = await Task.Run(() => LocalizationManager.RegisterCatalogs("WpfReload", new DictionaryCatalogSource().Add("da", "Open", "Åbn").Add("da", "{0} files", "{0} filer")));
        await WpfXaml.Pump();

        Text(panel, 0).Should().Be("Åbn");
        Text(panel, 1).Should().Be("3 filer");
    }

    private static string Text(Panel panel, int index)
    {
        return ((TextBlock)panel.Children[index]).Text;
    }
}
