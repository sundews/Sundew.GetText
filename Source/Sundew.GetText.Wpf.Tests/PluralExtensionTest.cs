// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralExtensionTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using Sundew.GetText.Wpf.Tests.Infrastructure;
using Sundew.GetText.Wpf.Tests.Views;
using TUnit.Core;
using TUnit.Core.Executors;

/// <summary>
/// {sgt:Plural}: the count by binding, by name, by a template binding and as a constant, and the text of a plural without one.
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
    public async Task Plural_When_ThereIsNoCount_Then_TheTextIsShownAsWrittenAndTraced()
    {
        using var language = new LanguageScope("da");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfNoCount", new DictionaryCatalogSource().Add("da", "{FileCount} file", "{FileCount} fil", "{FileCount} filer"));
        using var trace = new TraceRecorder("SGT3011");
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBlock Text="{sgt:Plural '{}{FileCount} file', '{}{FileCount} files', {Binding FileCount}, Domain=WpfNoCount}" />
                <TextBlock Text="{sgt:Plural '{}{FileCount} file', '{}{FileCount} files', Argument0=5, Domain=WpfNoCount}" />
                <TextBlock>
                    <TextBlock.Text>
                        <sgt:Plural Text="{}{FileCount} file" PluralText="{}{FileCount} files" Domain="WpfNoCount">
                            <Binding Path="FileCount" />
                        </sgt:Plural>
                    </TextBlock.Text>
                </TextBlock>
                <TextBlock Text="{sgt:Plural 'One file', 'Many files', NullText='No count', Domain=WpfNoCount}" />
                <TextBlock Text="{sgt:Plural '{}{0} of {1} file', '{}{0} of {1} files', 1, 2, Domain=WpfNoCount}" />
            </StackPanel>
            """);
        panel.DataContext = new ViewModel { FileCount = 5 };
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("{FileCount} file", "{FileCount} file", "{FileCount} file", "One file", "{0} of {1} file");
        new PluralExtension("One file", "Many files", 3).ProvideValue(null!).Should().Be("One file");
        trace.Messages.Should().HaveCount(6);
        trace.Messages[0].Should().Be("Sundew.GetText: {sgt:Plural '{FileCount} file', '{FileCount} files'} has no Count, so it shows its text untranslated; set Count={Binding ...}, Count=<argument name> or a number such as Count=2 (SGT3011).");
    }

    [Test]
    public async Task Plural_When_TheCountIsAConstantNull_Then_TheNullTextShowsAndNothingIsTraced()
    {
        using var language = new LanguageScope("en");
        using var trace = new TraceRecorder("{sgt:Plural 'One constant null'");
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBlock Text="{sgt:Plural 'One constant null', 'Many', Count={x:Null}, NullText='No count', Domain=WpfConstantNull}" />
                <TextBlock Text="{sgt:Plural 'One constant null', 'Many', 5, Count={x:Null}, Domain=WpfConstantNull}" />
            </StackPanel>
            """);
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("No count", string.Empty);
        trace.Messages.Should().BeEmpty();
    }

    [Test]
    public async Task Plural_When_ATemplateBindingIsAnArgumentAndTheCountIsItsName_Then_TheFormFollowsTheTemplatedParent()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfTemplateCount", new DictionaryCatalogSource().Add("da", "{FileCount} file", "{FileCount} fil", "{FileCount} filer"));
        var control = new TemplateControl();
        control.Measure(new Size(400, 400));
        control.Arrange(new Rect(0, 0, 400, 400));
        await WpfXaml.Pump();

        ShownCount(control).Should().Be("1 file");
        control.Counter.FileCount = 3;
        await WpfXaml.Pump();
        ShownCount(control).Should().Be("3 files");
        LanguageScope.Set("da");
        await WpfXaml.Pump();
        ShownCount(control).Should().Be("3 filer");
        control.Counter.FileCount = 1;
        await WpfXaml.Pump();
        ShownCount(control).Should().Be("1 fil");
    }

    [Test]
    [Arguments("{sgt:Plural '{}{0} file', '{}{0} files', Count={TemplateBinding FileCount}}")]
    [Arguments("{sgt:Localize '{}{0} files', Argument0={TemplateBinding FileCount}}")]
    [Arguments("{sgt:Localize Value={TemplateBinding FileCount}}")]
    [Arguments("<sgt:Localize Text=\"{}{0} files\"><TemplateBinding Property=\"FileCount\" /></sgt:Localize>")]
    public void Provide_When_ATemplateBindingIsNotAPositionalArgument_Then_TheXamlDoesNotLoad(string usage)
    {
        // WPF gives a {TemplateBinding} only to a parameter or property that takes any object (SGT3203).
        var load = () =>
        {
            var counter = WpfXaml.Parse<FileCounter>("""
                <local:FileCounter FileCount="1">
                    <local:FileCounter.Template>
                        <ControlTemplate TargetType="local:FileCounter">
                            USAGE
                        </ControlTemplate>
                    </local:FileCounter.Template>
                </local:FileCounter>
                """.Replace("USAGE", usage.StartsWith('<') ? "<TextBlock><TextBlock.Text>" + usage + "</TextBlock.Text></TextBlock>" : "<TextBlock Text=\"" + usage + "\" />"));
            counter.ApplyTemplate();
        };

        load.Should().Throw<XamlParseException>();
    }

    [Test]
    public async Task Provide_When_ABindingToTheTemplatedParentReplacesATemplateBinding_Then_TheTextFollowsIt()
    {
        using var language = new LanguageScope("en");
        var counter = WpfXaml.Parse<FileCounter>("""
            <local:FileCounter FileCount="1">
                <local:FileCounter.Template>
                    <ControlTemplate TargetType="local:FileCounter">
                        <StackPanel>
                            <TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount, RelativeSource={RelativeSource TemplatedParent}}}" />
                            <TextBlock Text="{sgt:Localize 'Files: {0}', Argument0={Binding FileCount, RelativeSource={RelativeSource TemplatedParent}}}" />
                            <TextBlock Text="{sgt:Localize 'Files: {0}', Value={Binding FileCount, RelativeSource={RelativeSource TemplatedParent}}}" />
                            <TextBlock>
                                <TextBlock.Text>
                                    <sgt:Localize Text="Files: {0}"><Binding Path="FileCount" RelativeSource="{RelativeSource TemplatedParent}" /></sgt:Localize>
                                </TextBlock.Text>
                            </TextBlock>
                        </StackPanel>
                    </ControlTemplate>
                </local:FileCounter.Template>
            </local:FileCounter>
            """);
        counter.Measure(new Size(400, 400));
        counter.Arrange(new Rect(0, 0, 400, 400));
        await WpfXaml.Pump();
        var panel = (StackPanel)VisualTreeHelper.GetChild(counter, 0);

        Texts(panel).Should().Equal("1 file", "Files: 1", "Files: 1", "Files: 1");
        counter.FileCount = 3;
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("3 files", "Files: 3", "Files: 3", "Files: 3");
    }

    [Test]
    [Arguments("{sgt:Plural '{}{Count} file', '{}{Count} files', Count={Binding}, Domain=WpfUnnamedCount}", "{Count} file", "{Count} files")]
    [Arguments("{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding}, Domain=WpfUnnamedCount}", "1 file", "5 files")]
    [Arguments("{sgt:Plural 'One file', 'Many files', Count={Binding}, Domain=WpfUnnamedCount}", "One file", "Many files")]
    public async Task Plural_When_TheBoundCountHasNoName_Then_ItCountsButFillsOnlyTheNumberedHole(string usage, string one, string many)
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
            </StackPanel>
            """);
        await WpfXaml.Pump();

        ((TextBlock)panel.Children[0]).Text.Should().Be("One file");
        ((TextBlock)panel.Children[1]).Text.Should().Be("Many files");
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
                <TextBlock Text="{sgt:Plural '{}{Amount} file', '{}{Amount} files', Count={Binding Amount}, Domain=WpfNullCount}" />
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
                        <sgt:Plural Text="{}{Amount} file" PluralText="{}{Amount} files" Count="Amount" NullText="No files yet" Domain="WpfNullText">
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

    private static string ShownCount(TemplateControl control)
    {
        return ((TextBlock)VisualTreeHelper.GetChild(control.Counter, 0)).Text;
    }

    private static string[] Texts(Panel panel)
    {
        return panel.Children.Cast<TextBlock>().Select(x => x.Text).ToArray();
    }
}
