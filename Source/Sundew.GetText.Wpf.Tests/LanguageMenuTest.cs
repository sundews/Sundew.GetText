// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LanguageMenuTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using Sundew.GetText.Wpf.Tests.Infrastructure;
using TUnit.Core;
using TUnit.Core.Executors;

/// <summary>
/// A language menu and an indicator for the catalog mode, bound to <see cref="LocalizationManager.Default"/> as an application writes them.
/// </summary>
[NotInParallel]
[TestExecutor<STAThreadExecutor>]
public class LanguageMenuTest
{
    private const string Menu = """
        <ComboBox xmlns:core="clr-namespace:Sundew.GetText;assembly=Sundew.GetText"
                  ItemsSource="{Binding AvailableCultures, Source={x:Static core:LocalizationManager.Default}}"
                  SelectedItem="{Binding Culture, Source={x:Static core:LocalizationManager.Default}}"
                  DisplayMemberPath="NativeName" />
        """;

    private const string ViewModelMenu = """
        <ComboBox ItemsSource="{Binding Languages}" SelectedItem="{Binding Selected, Mode=TwoWay}" DisplayMemberPath="NativeName" />
        """;

    private const string Indicator = """
        <Border xmlns:core="clr-namespace:Sundew.GetText;assembly=Sundew.GetText">
            <Border.Style>
                <Style TargetType="Border">
                    <Style.Triggers>
                        <DataTrigger Binding="{Binding CatalogMode, Source={x:Static core:LocalizationManager.Default}}" Value="Compiled">
                            <Setter Property="Visibility" Value="Collapsed" />
                        </DataTrigger>
                    </Style.Triggers>
                </Style>
            </Border.Style>
            <TextBlock Text="{Binding CatalogMode, Source={x:Static core:LocalizationManager.Default}, StringFormat='Catalogs: {0}'}" />
        </Border>
        """;

    [Test]
    public async Task Menu_When_ALanguageIsChosen_Then_TheCultureChangesAndTheMenuFollowsTheCulture()
    {
        using var language = new LanguageScope("da");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfMenu", new DictionaryCatalogSource().Add("da", "Open", "Åbn").Add("sw", "Open", "Fungua"));
        var panel = WpfXaml.Parse<StackPanel>("<StackPanel>" + Menu + """<TextBlock Text="{sgt:Localize Open, Domain=WpfMenu}" /></StackPanel>""");
        var menu = (ComboBox)panel.Children[0];
        await Pump();
        Names(menu).Should().Contain(new[] { "da", "en", "sw" });
        Selected(menu).Should().Be("da");

        menu.SelectedItem = menu.Items.OfType<CultureInfo>().Single(x => x.Name == "sw");
        await Pump();

        LocalizationManager.Default.Culture.Name.Should().Be("sw");
        ((TextBlock)panel.Children[1]).Text.Should().Be("Fungua");
        LanguageScope.Set("en");
        await Pump();
        Selected(menu).Should().Be("en");
    }

    [Test]
    public async Task Menu_When_ALanguageIsAddedOnAnotherThread_Then_ItAppearsAndTheSelectionStays()
    {
        using var language = new LanguageScope("en");
        using var danish = LocalizationManager.RegisterCatalogs("WpfMenuBase", new DictionaryCatalogSource().Add("da", "Open", "Åbn"));
        LanguageScope.Set("da");
        var menu = WpfXaml.Parse<ComboBox>(Menu);
        await Pump();
        Selected(menu).Should().Be("da");
        Names(menu).Should().NotContain("sw");

        // As the reload of the .po files does, from a thread of the thread pool.
        var catalogs = await Task.Run(() => LocalizationManager.RegisterCatalogs("WpfMenuLate", new DictionaryCatalogSource().Add("sw", "Open", "Fungua")));
        await Pump();

        Names(menu).Should().Contain("sw");
        Selected(menu).Should().Be("da");
        LocalizationManager.Default.Culture.Name.Should().Be("da");
        await Task.Run(catalogs.Dispose);
        await Pump();
        Names(menu).Should().NotContain("sw");
        Selected(menu).Should().Be("da");
        LocalizationManager.Default.Culture.Name.Should().Be("da");
    }

    [Test]
    public async Task Menu_When_TheChosenLanguageIsRemoved_Then_NothingIsSelectedAndTheCultureStays()
    {
        using var language = new LanguageScope("sw");
        var catalogs = LocalizationManager.RegisterCatalogs("WpfMenuGone", new DictionaryCatalogSource().Add("sw", "Open", "Fungua"));
        var menu = WpfXaml.Parse<ComboBox>(Menu);
        await Pump();
        Selected(menu).Should().Be("sw");

        catalogs.Dispose();
        await Pump();

        Selected(menu).Should().BeNull();
        LocalizationManager.Default.Culture.Name.Should().Be("sw");
        Validation.GetHasError(menu).Should().BeFalse();
    }

    [Test]
    public async Task ViewModelMenu_When_TheSystemLanguageHasARegion_Then_TheBestMatchIsSelectedAndTheCultureKeepsTheRegion()
    {
        using var language = new LanguageScope("da-DK");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfMenuMatch", new DictionaryCatalogSource().Add("da", "Open", "Åbn"));
        var plainMenu = WpfXaml.Parse<ComboBox>(Menu);
        var menu = WpfXaml.Parse<ComboBox>(ViewModelMenu);
        menu.DataContext = new LanguageMenu();
        await Pump();
        Selected(plainMenu).Should().BeNull("the list has da, not da-DK");
        Selected(menu).Should().Be("da");
        LocalizationManager.Default.Culture.Name.Should().Be("da-DK");

        menu.SelectedItem = menu.Items.OfType<CultureInfo>().Single(x => x.Name == "en");
        await Pump();
        LocalizationManager.Default.Culture.Name.Should().Be("en");
        LanguageScope.Set("da-DK");
        await Pump();

        Selected(menu).Should().Be("da");
        LocalizationManager.Default.Culture.Name.Should().Be("da-DK");
    }

    [Test]
    public async Task ViewModelMenu_When_TheChosenLanguageIsRemovedAndComesBack_Then_ItIsSelectedAgain()
    {
        using var language = new LanguageScope("sw");
        var source = new DictionaryCatalogSource().Add("sw", "Open", "Fungua");
        var catalogs = LocalizationManager.RegisterCatalogs("WpfMenuBack", source);
        var menu = WpfXaml.Parse<ComboBox>(ViewModelMenu);
        menu.DataContext = new LanguageMenu();
        await Pump();
        Selected(menu).Should().Be("sw");

        await Task.Run(catalogs.Dispose);
        await Pump();
        Selected(menu).Should().BeNull();
        LocalizationManager.Default.Culture.Name.Should().Be("sw");
        Validation.GetHasError(menu).Should().BeFalse();

        using var registration = await Task.Run(() => LocalizationManager.RegisterCatalogs("WpfMenuBack", source));
        await Pump();
        Selected(menu).Should().Be("sw");
        LocalizationManager.Default.Culture.Name.Should().Be("sw");
    }

    [Test]
    public async Task Indicator_When_PoFilesAreUsed_Then_ItIsVisibleAndOtherwiseCollapsed()
    {
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "Sundew.GetText.Wpf.Tests", Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(folder, "da"));
            File.WriteAllText(Path.Combine(folder, "da", "WpfIndicator.po"), "msgid \"Open\"\nmsgstr \"Luk op\"\n");
            var border = WpfXaml.Parse<Border>(Indicator);
            await Pump();
            border.Visibility.Should().Be(Visibility.Collapsed);

            var catalogs = await Task.Run(() => LocalizationManager.RegisterCatalogs("WpfIndicator", new FolderCatalogSource(folder)));
            await Pump();

            border.Visibility.Should().Be(Visibility.Visible);
            ((TextBlock)border.Child).Text.Should().Be("Catalogs: Po");
            catalogs.Dispose();
            await Pump();
            border.Visibility.Should().Be(Visibility.Collapsed);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    private static async Task Pump()
    {
        // WPF delivers property changes of other threads when its dispatcher is idle.
        await WpfXaml.Pump();
        Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
    }

    private static string[] Names(ComboBox menu) => menu.Items.OfType<CultureInfo>().Select(x => x.Name).ToArray();

    private static string? Selected(ComboBox menu) => (menu.SelectedItem as CultureInfo)?.Name;
}
