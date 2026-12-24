// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralExtensionTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System.Linq;
using System.Threading.Tasks;
using System.Windows.Controls;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using Sundew.GetText.Wpf.Tests.Infrastructure;
using TUnit.Core;
using TUnit.Core.Executors;

/// <summary>
/// {sgt:Plural}: the count by binding, by name, by its only argument and as a constant.
/// </summary>
[NotInParallel]
[TestExecutor<STAThreadExecutor>]
public class PluralExtensionTest
{
    [Test]
    public async Task Plural_When_TheCountIsBound_Then_TheFormFollowsItAndTheLanguage()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfPlural", new DictionaryCatalogSource().Add("da", "{0} file", "{0} fil", "{0} filer"));
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, Domain=WpfPlural}" />""");
        var model = new ViewModel { FileCount = 1 };
        block.DataContext = model;
        await WpfXaml.Pump();

        block.Text.Should().Be("1 file");
        model.FileCount = 3;
        await WpfXaml.Pump();
        block.Text.Should().Be("3 files");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        block.Text.Should().Be("3 filer");
    }

    [Test]
    public async Task Plural_When_TheCountIsNamed_Then_ThatArgumentCounts()
    {
        using var language = new LanguageScope("en");
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Plural '{}{Done} of {Total} file', '{}{Done} of {Total} files', {Binding Done}, {Binding Total}, Count=Total, Domain=WpfNamedCount}" />""");
        var model = new ViewModel { Done = 1, Total = 1 };
        block.DataContext = model;
        await WpfXaml.Pump();

        block.Text.Should().Be("1 of 1 file");
        model.Total = 4;
        await WpfXaml.Pump();

        block.Text.Should().Be("1 of 4 files");
    }

    [Test]
    public async Task Plural_When_ThereIsNoCountAndOneArgument_Then_TheArgumentCounts()
    {
        using var language = new LanguageScope("en");
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Plural '{}{FileCount} file', '{}{FileCount} files', {Binding FileCount}, Domain=WpfOnlyArgument}" />""");
        block.DataContext = new ViewModel { FileCount = 5 };
        await WpfXaml.Pump();

        block.Text.Should().Be("5 files");
    }

    [Test]
    [Arguments("{sgt:Plural '{}{Count} file', '{}{Count} files', {Binding}, Domain=WpfOnlyUnnamed}", "{Count} file", "{Count} files")]
    [Arguments("{sgt:Plural '{}{0} file', '{}{0} files', {Binding}, Domain=WpfOnlyUnnamed}", "1 file", "5 files")]
    [Arguments("{sgt:Plural 'One file', 'Many files', {Binding}, Domain=WpfOnlyUnnamed}", "One file", "Many files")]
    public async Task Plural_When_TheOnlyArgumentHasNoName_Then_ItCountsButFillsOnlyTheHoleWithItsNumber(string usage, string one, string many)
    {
        using var language = new LanguageScope("en");
        var block = WpfXaml.Parse<TextBlock>("<TextBlock Text=\"" + usage + "\" />");
        block.DataContext = 1;
        await WpfXaml.Pump();

        block.Text.Should().Be(one);
        block.DataContext = 5;
        await WpfXaml.Pump();

        block.Text.Should().Be(many);
    }

    [Test]
    public async Task Plural_When_TheCountIsNamedAfterAnArgumentWithoutThatName_Then_ThereIsNoCount()
    {
        using var language = new LanguageScope("en");
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Plural '{}{Done} of {Total} file', '{}{Done} of {Total} files', 2, 5, Count=Total, NullText='No count', Domain=WpfCountUnnamed}" />""");
        await WpfXaml.Pump();

        block.Text.Should().Be("No count");
    }

    [Test]
    public async Task Plural_When_TheCountIsBoundAndNamedInTheText_Then_TheHoleShowsIt()
    {
        using var language = new LanguageScope("en");
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Plural '{}{FileCount} file', '{}{FileCount} files', Count={Binding FileCount}, Domain=WpfBoundName}" />""");
        block.DataContext = new ViewModel { FileCount = 1 };
        await WpfXaml.Pump();

        block.Text.Should().Be("1 file");
    }

    [Test]
    public async Task Plural_When_TheCountIsAConstant_Then_ItIsUsed()
    {
        using var language = new LanguageScope("en");
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBlock Text="{sgt:Plural 'One file', 'Many files', Count=1, Domain=WpfConstantCount}" />
                <TextBlock Text="{sgt:Plural 'One file', 'Many files', Count=7, Domain=WpfConstantCount}" />
                <TextBlock Text="{sgt:Plural 'One file', 'Many files', Domain=WpfConstantCount}" />
            </StackPanel>
            """);
        await WpfXaml.Pump();

        ((TextBlock)panel.Children[0]).Text.Should().Be("One file");
        ((TextBlock)panel.Children[1]).Text.Should().Be("Many files");

        // A plural without a count (SGT3011) has no count to choose a form with, so it shows nothing.
        ((TextBlock)panel.Children[2]).Text.Should().BeEmpty();
    }

    [Test]
    public async Task Plural_When_TheCountIsNotBoundYet_Then_ItIsEmpty()
    {
        using var language = new LanguageScope("en");
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, Domain=WpfUnbound}" />""");
        await WpfXaml.Pump();

        block.Text.Should().BeEmpty();
    }

    [Test]
    public async Task Plural_When_TheCountIsNull_Then_NumberedAndNamedAreEmptyUntilItIsANumber()
    {
        using var language = new LanguageScope("en");
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding Amount}, Domain=WpfNullCount}" />
                <TextBlock Text="{sgt:Plural '{}{Amount} file', '{}{Amount} files', {Binding Amount}, Domain=WpfNullCount}" />
                <TextBlock Text="{sgt:Plural '{}{Done} of {Amount} file', '{}{Done} of {Amount} files', {Binding Done}, {Binding Amount}, Count=Amount, Domain=WpfNullCount}" />
            </StackPanel>
            """);
        var model = new ViewModel { Done = 1 };
        panel.DataContext = model;
        await WpfXaml.Pump();

        Texts(panel).Should().Equal(string.Empty, string.Empty, string.Empty);
        model.Amount = 4;
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("4 files", "4 files", "1 of 4 files");
        model.Amount = null;
        await WpfXaml.Pump();
        Texts(panel).Should().Equal(string.Empty, string.Empty, string.Empty);
    }

    [Test]
    public async Task Plural_When_TheCountIsNullAndNullTextIsSet_Then_TheTranslatedNullTextFollowsTheLanguage()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs(
            "WpfNullText",
            new DictionaryCatalogSource().Add("da", "No files yet", "Ingen filer endnu").Add("da", "{0} file", "{0} fil", "{0} filer").AddParticular("da", "Disk", "No files yet", "Ingen filer på disken"));
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding Amount}, NullText='No files yet', Domain=WpfNullText}" />
                <TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding Amount}, NullText='No files yet', Context=Disk, Domain=WpfNullText}" />
                <TextBlock>
                    <TextBlock.Text>
                        <sgt:Plural Text="{}{Amount} file" PluralText="{}{Amount} files" NullText="No files yet" Domain="WpfNullText">
                            <Binding Path="Amount" />
                        </sgt:Plural>
                    </TextBlock.Text>
                </TextBlock>
            </StackPanel>
            """);
        var model = new ViewModel();
        panel.DataContext = model;
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("No files yet", "No files yet", "No files yet");
        LanguageScope.Set("da");
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("Ingen filer endnu", "Ingen filer på disken", "Ingen filer endnu");
        model.Amount = 3;
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("3 filer", "3 files", "3 files");
        model.Amount = null;
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("Ingen filer endnu", "Ingen filer på disken", "Ingen filer endnu");
    }

    [Test]
    public async Task Plural_When_TheCountIsNotAWholeNumber_Then_TheNullTextShowsAndItIsTracedOncePerTranslation()
    {
        using var language = new LanguageScope("en");
        using var trace = new TraceRecorder("not a whole number");
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding Amount}, NullText='Unknown', Domain=WpfNotWhole}" />""");
        var model = new ViewModel { Amount = 2.5 };
        block.DataContext = model;
        await WpfXaml.Pump();

        block.Text.Should().Be("Unknown");
        trace.Messages.Should().ContainSingle().Which.Should().Contain("which is not a whole number in the range of a long; it shows its NullText until the count is such a number.");
        model.Amount = 2.0;
        await WpfXaml.Pump();
        block.Text.Should().Be("2 files");
    }

    [Test]
    public async Task Plural_When_TheCountIsNotAWholeNumberAndThereIsNoNullText_Then_NothingShowsAndItIsTraced()
    {
        using var language = new LanguageScope("en");
        using var trace = new TraceRecorder("not a whole number");
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding Amount}, Domain=WpfNotWholeNoNullText}" />""");
        var model = new ViewModel { Amount = "many" };
        block.DataContext = model;
        await WpfXaml.Pump();

        block.Text.Should().BeEmpty();
        trace.Messages.Should().ContainSingle().Which.Should().Contain("which is not a whole number in the range of a long; it shows nothing until the count is such a number.");
        model.Amount = 1;
        await WpfXaml.Pump();
        block.Text.Should().Be("1 file");
    }

    [Test]
    public async Task Plural_When_TheNullTextHasAnEmptyTranslation_Then_TheMsgIdShows()
    {
        using var language = new LanguageScope("da");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfEmptyNullText", new DictionaryCatalogSource().Add("da", "No files yet", string.Empty));
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding Amount}, NullText='No files yet', Domain=WpfEmptyNullText}" />""");
        block.DataContext = new ViewModel();
        await WpfXaml.Pump();

        block.Text.Should().Be("No files yet");
    }

    [Test]
    public async Task Localize_When_TheTextHasHolesButNoArguments_Then_ANumberedHoleIsEmptyAndANamedOneRaw()
    {
        // What sgx's SGX0018 says the run time shows.
        using var language = new LanguageScope("en");
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBlock Text="{sgt:Localize 'Plain {0} no args', Domain=WpfHoles}" />
                <TextBlock Text="{sgt:Localize '{}{Done} of {Total} files', Domain=WpfHoles}" />
            </StackPanel>
            """);
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("Plain  no args", "{Done} of {Total} files");
    }

    private static string[] Texts(Panel panel)
    {
        return panel.Children.Cast<TextBlock>().Select(x => x.Text).ToArray();
    }
}
