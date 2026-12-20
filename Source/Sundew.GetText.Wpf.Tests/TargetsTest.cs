// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TargetsTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using Sundew.GetText.Wpf.Tests.Infrastructure;
using TUnit.Core;
using TUnit.Core.Executors;

/// <summary>
/// What {sgt:Localize} returns for each kind of target: setters, triggers, templates, a Binding's Source, and code.
/// </summary>
[NotInParallel]
[TestExecutor<STAThreadExecutor>]
public class TargetsTest
{
    [Test]
    public async Task Localize_When_InAStyleSetter_Then_EachElementIsLive()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfSetter", new DictionaryCatalogSource().Add("da", "Open", "Åbn").Add("da", "{Done} files", "{Done} filer"));
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <StackPanel.Resources>
                    <Style TargetType="TextBlock">
                        <Setter Property="ToolTip" Value="{sgt:Localize Open, Domain=WpfSetter}" />
                        <Setter Property="Text" Value="{sgt:Localize '{}{Done} files', {Binding Done}, Domain=WpfSetter}" />
                    </Style>
                </StackPanel.Resources>
                <TextBlock />
                <TextBlock />
            </StackPanel>
            """);
        ((TextBlock)panel.Children[0]).DataContext = new ViewModel { Done = 1 };
        ((TextBlock)panel.Children[1]).DataContext = new ViewModel { Done = 2 };
        await WpfXaml.Pump();

        ((TextBlock)panel.Children[1]).ToolTip.Should().Be("Open");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        ((TextBlock)panel.Children[0]).ToolTip.Should().Be("Åbn");
        ((TextBlock)panel.Children[0]).Text.Should().Be("1 filer");
        ((TextBlock)panel.Children[1]).Text.Should().Be("2 filer");
    }

    [Test]
    public async Task Localize_When_InADataTriggerSetter_Then_TheTriggeredValueIsLive()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfTrigger", new DictionaryCatalogSource().Add("da", "Busy", "Optaget"));
        var block = WpfXaml.Parse<TextBlock>("""
            <TextBlock>
                <TextBlock.Style>
                    <Style TargetType="TextBlock">
                        <Setter Property="Text" Value="Idle" />
                        <Style.Triggers>
                            <DataTrigger Binding="{Binding State}" Value="InProgress">
                                <Setter Property="Text" Value="{sgt:Localize Busy, Domain=WpfTrigger}" />
                            </DataTrigger>
                        </Style.Triggers>
                    </Style>
                </TextBlock.Style>
            </TextBlock>
            """);
        var model = new ViewModel();
        block.DataContext = model;
        await WpfXaml.Pump();

        block.Text.Should().Be("Idle");
        model.State = JobState.InProgress;
        await WpfXaml.Pump();
        block.Text.Should().Be("Busy");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        block.Text.Should().Be("Optaget");
    }

    [Test]
    public async Task Localize_When_InADataTemplate_Then_EveryRowIsLive()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfTemplate", new DictionaryCatalogSource().Add("da", "Name: {0}", "Navn: {0}"));
        var items = WpfXaml.Parse<ItemsControl>("""
            <ItemsControl>
                <ItemsControl.ItemTemplate>
                    <DataTemplate>
                        <TextBlock Text="{sgt:Localize 'Name: {0}', {Binding}, Domain=WpfTemplate}" />
                    </DataTemplate>
                </ItemsControl.ItemTemplate>
            </ItemsControl>
            """);
        items.ItemsSource = new[] { "Carol", "Dave" };
        Realize(items);
        await WpfXaml.Pump();

        Rows(items).Should().Equal("Name: Carol", "Name: Dave");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        Rows(items).Should().Equal("Navn: Carol", "Navn: Dave");
    }

    [Test]
    public async Task Localize_When_InAControlTemplate_Then_TheTemplatedElementIsLive()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfControlTemplate", new DictionaryCatalogSource().Add("da", "Open", "Åbn").Add("da", "Tag {Tag}", "Mærke {Tag}"));
        var control = WpfXaml.Parse<ContentControl>("""
            <ContentControl Tag="7">
                <ContentControl.Template>
                    <ControlTemplate TargetType="ContentControl">
                        <StackPanel>
                            <TextBlock Text="{sgt:Localize Open, Domain=WpfControlTemplate}" />
                            <TextBlock Text="{sgt:Localize '{}Tag {Tag}', {TemplateBinding Tag}, Domain=WpfControlTemplate}" />
                        </StackPanel>
                    </ControlTemplate>
                </ContentControl.Template>
            </ContentControl>
            """);
        Realize(control);
        await WpfXaml.Pump();
        var panel = (StackPanel)VisualTreeHelper.GetChild(control, 0);

        ((TextBlock)panel.Children[0]).Text.Should().Be("Open");
        ((TextBlock)panel.Children[1]).Text.Should().Be("Tag 7");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        ((TextBlock)panel.Children[0]).Text.Should().Be("Åbn");
        ((TextBlock)panel.Children[1]).Text.Should().Be("Mærke 7");
    }

    [Test]
    public async Task Localize_When_TheSourceOfABinding_Then_TheLiveTextIsTheSourceAndThePathIsFilled()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfSource", new DictionaryCatalogSource().Add("da", "Open", "Åbn"));
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBox Text="{Binding Source={sgt:Localize Open, Domain=WpfSource}}" />
                <TextBlock Text="{Binding Path=Value, Source={sgt:Localize Open, Domain=WpfSource}, StringFormat='[{0}]'}" />
                <TextBlock Text="{Binding Source={sgt:Plural 'One file', 'Many files', Count=3, Domain=WpfSource}}" />
            </StackPanel>
            """);
        await WpfXaml.Pump();

        var box = (TextBox)panel.Children[0];
        box.Text.Should().Be("Open");
        BindingOperations.GetBinding(box, TextBox.TextProperty)!.Source.Should().BeOfType<LocalizedText>();
        BindingOperations.GetBinding(box, TextBox.TextProperty)!.Mode.Should().Be(BindingMode.OneWay);
        ((TextBlock)panel.Children[1]).Text.Should().Be("[Open]");
        ((TextBlock)panel.Children[2]).Text.Should().Be("Many files");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        box.Text.Should().Be("Åbn");
        ((TextBlock)panel.Children[1]).Text.Should().Be("[Åbn]");
    }

    [Test]
    public async Task Localize_When_TheSourceOfABindingHasConstants_Then_TheyAreFormattedAndFollowTheLanguage()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfSourceConstants", new DictionaryCatalogSource()
            .Add("da", "Signed in as {0}", "Logget ind som {0}")
            .Add("da", "{Who} signed in", "{Who} er logget ind")
            .Add("da", "{Done} of {Total} file", "{Done} af {Total} fil", "{Done} af {Total} filer")
            .Add("da", "Carol", "Karoline"));
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBlock Text="{Binding Source={sgt:Localize 'Signed in as {0}', Carol, Domain=WpfSourceConstants}}" />
                <TextBlock Text="{Binding Source={sgt:Localize 'Signed in as {0}', Argument0=Carol, Domain=WpfSourceConstants}}" />
                <TextBlock Text="{Binding Source={sgt:Localize '{}{Who} signed in', {sgt:Arg Who, Carol}, Domain=WpfSourceConstants}}" />
                <TextBlock Text="{Binding Source={sgt:Plural '{}{Done} of {Total} file', '{}{Done} of {Total} files', 2, 5, Count=Total, Domain=WpfSourceConstants}}" />
                <TextBlock Text="{Binding Source={sgt:Localize Value=Carol, Domain=WpfSourceConstants}}" />
            </StackPanel>
            """);
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("Signed in as Carol", "Signed in as Carol", "Carol signed in", "2 of 5 files", "Carol");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("Logget ind som Carol", "Logget ind som Carol", "Carol er logget ind", "2 af 5 filer", "Karoline");
    }

    [Test]
    [Arguments("TwoWay")]
    [Arguments("OneWayToSource")]
    public async Task Localize_When_TheSourceOfABindingThatWritesBack_Then_ItIsMadeOneWay(string mode)
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfSourceMode", new DictionaryCatalogSource().Add("da", "Open", "Åbn"));
        using var trace = new TraceRecorder("Mode=" + mode);

        // The mode is written first: WPF sets the Source before a Mode written after it, which only the generator's SGT3017 can catch.
        var box = WpfXaml.Parse<TextBox>("<TextBox Text=\"{Binding Mode=" + mode + ", Source={sgt:Localize Open, Domain=WpfSourceMode}}\" />");
        await WpfXaml.Pump();

        box.Text.Should().Be("Open");
        BindingOperations.GetBinding(box, TextBox.TextProperty)!.Mode.Should().Be(BindingMode.OneWay);
        trace.Messages.Should().ContainSingle();
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        box.Text.Should().Be("Åbn");
    }

    [Test]
    public async Task Localize_When_ADataGridColumnHeader_Then_TheHeaderIsLive()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfColumn", new DictionaryCatalogSource().Add("da", "Name", "Navn"));
        var grid = WpfXaml.Parse<DataGrid>("""<DataGrid><DataGrid.Columns><DataGridTextColumn Header="{sgt:Localize Name, Domain=WpfColumn}" /></DataGrid.Columns></DataGrid>""");
        await WpfXaml.Pump();

        grid.Columns[0].Header.Should().Be("Name");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        grid.Columns[0].Header.Should().Be("Navn");
    }

    [Test]
    public async Task Localize_When_NestedInAnotherLocalize_Then_AnArgumentNIsLiveAndAPositionalOneIsTranslatedOnce()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfNested", new DictionaryCatalogSource().Add("da", "Name", "Navn").Add("da", "{0}: {1}", "{0} = {1}"));
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize '{}{0}: {1}', {sgt:Localize Name, Domain=WpfNested}, Argument1={sgt:Localize Name, Domain=WpfNested}, Domain=WpfNested}" />""");
        await WpfXaml.Pump();

        block.Text.Should().Be("Name: Name");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        // A positional argument is a constructor argument, for which WPF gives no target: it is translated once.
        block.Text.Should().Be("Name = Navn");
    }

    [Test]
    public void Localize_When_ProvidedFromCode_Then_TheCurrentTextIsReturned()
    {
        using var language = new LanguageScope("en");

        new LocalizeExtension("Signed in as {0}", "Carol") { Domain = "WpfCode" }.ProvideValue(null!).Should().Be("Signed in as Carol");
        new PluralExtension("One file", "{0} files", 3) { Domain = "WpfCode" }.ProvideValue(null!).Should().Be("3 files");
    }

    private static void Realize(FrameworkElement element)
    {
        element.Measure(new Size(400, 400));
        element.Arrange(new Rect(0, 0, 400, 400));
        element.UpdateLayout();
    }

    private static string[] Rows(ItemsControl items)
    {
        return Enumerable.Range(0, items.Items.Count)
            .Select(x => (ContentPresenter)items.ItemContainerGenerator.ContainerFromIndex(x))
            .Select(x => (TextBlock)VisualTreeHelper.GetChild(x, 0))
            .Select(x => x.Text)
            .ToArray();
    }

    private static string[] Texts(Panel panel)
    {
        return panel.Children.OfType<TextBlock>().Select(x => x.Text).ToArray();
    }
}
