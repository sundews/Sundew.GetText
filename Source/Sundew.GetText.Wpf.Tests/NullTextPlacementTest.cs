// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NullTextPlacementTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using Sundew.GetText.Wpf.Tests.Infrastructure;
using TUnit.Core;
using TUnit.Core.Executors;

/// <summary>
/// The NullText of {sgt:Plural} where a plural is not set on its element directly: a style Setter, a DataTemplate and a DataTrigger Setter.
/// While the count is null the translated NullText shows and follows the language; with a count the plural form shows.
/// </summary>
[NotInParallel]
[TestExecutor<STAThreadExecutor>]
public class NullTextPlacementTest
{
    private const string Domain = "WpfNullTextPlacement";

    [Test]
    public async Task Plural_When_InAStyleSetter_Then_EachStyledElementShowsTheNullTextUntilItsCountIsSet()
    {
        using var language = new LanguageScope("en");
        using var catalogs = RegisterCatalogs();
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <StackPanel.Resources>
                    <Style TargetType="TextBlock">
                        <Setter Property="Text" Value="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding Amount}, NullText='No files yet', Domain=WpfNullTextPlacement}" />
                    </Style>
                </StackPanel.Resources>
                <TextBlock />
                <TextBlock />
            </StackPanel>
            """);
        var first = new ViewModel();
        var second = new ViewModel { Amount = 3 };
        ((TextBlock)panel.Children[0]).DataContext = first;
        ((TextBlock)panel.Children[1]).DataContext = second;
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("No files yet", "3 files");
        LanguageScope.Set("da");
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("Ingen filer endnu", "3 filer");
        first.Amount = 1;
        second.Amount = null;
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("1 fil", "Ingen filer endnu");
    }

    [Test]
    public async Task Plural_When_InADataTemplate_Then_EachRowShowsTheNullTextUntilItsCountIsSet()
    {
        using var language = new LanguageScope("en");
        using var catalogs = RegisterCatalogs();
        var items = WpfXaml.Parse<ItemsControl>("""
            <ItemsControl>
                <ItemsControl.ItemTemplate>
                    <DataTemplate>
                        <TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding Amount}, NullText='No files yet', Domain=WpfNullTextPlacement}" />
                    </DataTemplate>
                </ItemsControl.ItemTemplate>
            </ItemsControl>
            """);
        var rows = new[] { new ViewModel(), new ViewModel { Amount = 2 } };
        items.ItemsSource = rows;
        Realize(items);
        await WpfXaml.Pump();

        Rows(items).Should().Equal("No files yet", "2 files");
        LanguageScope.Set("da");
        await WpfXaml.Pump();
        Rows(items).Should().Equal("Ingen filer endnu", "2 filer");
        rows[0].Amount = 5;
        await WpfXaml.Pump();
        Rows(items).Should().Equal("5 filer", "2 filer");
    }

    [Test]
    public async Task Plural_When_InADataTriggerSetter_Then_TheTriggeredPluralShowsTheNullTextUntilTheCountIsSet()
    {
        using var language = new LanguageScope("en");
        using var catalogs = RegisterCatalogs();
        var block = WpfXaml.Parse<TextBlock>("""
            <TextBlock>
                <TextBlock.Style>
                    <Style TargetType="TextBlock">
                        <Setter Property="Text" Value="Idle" />
                        <Style.Triggers>
                            <DataTrigger Binding="{Binding State}" Value="InProgress">
                                <Setter Property="Text" Value="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding Amount}, NullText='No files yet', Domain=WpfNullTextPlacement}" />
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
        block.Text.Should().Be("No files yet");
        LanguageScope.Set("da");
        await WpfXaml.Pump();
        block.Text.Should().Be("Ingen filer endnu");
        model.Amount = 3;
        await WpfXaml.Pump();
        block.Text.Should().Be("3 filer");
        model.Amount = null;
        await WpfXaml.Pump();
        block.Text.Should().Be("Ingen filer endnu");
    }

    private static IDisposable RegisterCatalogs()
    {
        return LocalizationManager.RegisterCatalogs(Domain, new DictionaryCatalogSource().Add("da", "No files yet", "Ingen filer endnu").Add("da", "{0} file", "{0} fil", "{0} filer"));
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
