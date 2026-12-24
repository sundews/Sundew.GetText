// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LanguageMenuTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests;

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using global::Avalonia.Controls;
using Sundew.GetText.Avalonia.Tests.Infrastructure;
using Sundew.GetText.Avalonia.Tests.Views;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// A language menu and an indicator for the catalog mode, bound to <see cref="LocalizationManager.Default"/> with compiled bindings, as an
/// application writes them.
/// </summary>
[NotInParallel]
public class LanguageMenuTest
{
    [Test]
    public Task Menu_When_ALanguageIsChosen_Then_TheCultureChangesAndTheMenuFollowsTheCulture()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = LocalizationManager.RegisterCatalogs("AvMenu", new DictionaryCatalogSource().Add("da", "Open", "Åbn").Add("sw", "Open", "Fungua"));
            var view = AvaloniaUi.Show(new MenuView { DataContext = new ViewModel() });
            Names(view.Menu).Should().Contain(new[] { "da", "en", "sw" });
            Selected(view.Menu).Should().Be("da");

            view.Menu.SelectedItem = view.Menu.Items.OfType<CultureInfo>().Single(x => x.Name == "sw");
            AvaloniaUi.Pump();

            LocalizationManager.Default.Culture.Name.Should().Be("sw");
            view.Open.Text.Should().Be("Fungua");
            LanguageScope.Set("en");
            AvaloniaUi.Pump();
            Selected(view.Menu).Should().Be("en");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Menu_When_ALanguageIsAddedOnAnotherThread_Then_ItAppearsAndTheSelectionStays()
    {
        return AvaloniaUi.Run(async () =>
        {
            using var language = new LanguageScope("da");
            using var danish = LocalizationManager.RegisterCatalogs("AvMenu", new DictionaryCatalogSource().Add("da", "Open", "Åbn"));
            var view = AvaloniaUi.Show(new MenuView { DataContext = new ViewModel() });
            Selected(view.Menu).Should().Be("da");
            Names(view.Menu).Should().NotContain("sw");

            // As the reload of the .po files does, from a thread of the thread pool.
            var catalogs = await Task.Run(() => LocalizationManager.RegisterCatalogs("AvMenuLate", new DictionaryCatalogSource().Add("sw", "Open", "Fungua")));
            AvaloniaUi.Pump();

            Names(view.Menu).Should().Contain("sw");
            Selected(view.Menu).Should().Be("da");
            LocalizationManager.Default.Culture.Name.Should().Be("da");
            await Task.Run(catalogs.Dispose);
            AvaloniaUi.Pump();
            Names(view.Menu).Should().NotContain("sw");
            Selected(view.Menu).Should().Be("da");
            LocalizationManager.Default.Culture.Name.Should().Be("da");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Menu_When_TheChosenLanguageIsRemoved_Then_NothingIsSelectedAndTheCultureStays()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("sw");
            var catalogs = LocalizationManager.RegisterCatalogs("AvMenuGone", new DictionaryCatalogSource().Add("sw", "Open", "Fungua"));
            var view = AvaloniaUi.Show(new MenuView { DataContext = new ViewModel() });
            Selected(view.Menu).Should().Be("sw");

            catalogs.Dispose();
            AvaloniaUi.Pump();

            Selected(view.Menu).Should().BeNull();
            LocalizationManager.Default.Culture.Name.Should().Be("sw");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task ViewModelMenu_When_TheSystemLanguageHasARegion_Then_TheBestMatchIsSelectedAndTheCultureKeepsTheRegion()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da-DK");
            using var catalogs = LocalizationManager.RegisterCatalogs("AvMenuMatch", new DictionaryCatalogSource().Add("da", "Open", "Åbn"));
            var view = new MenuView { DataContext = new ViewModel() };
            view.ViewModelMenu.DataContext = new LanguageMenu();
            AvaloniaUi.Show(view);
            Selected(view.Menu).Should().BeNull("the list has da, not da-DK");
            Selected(view.ViewModelMenu).Should().Be("da");
            LocalizationManager.Default.Culture.Name.Should().Be("da-DK");

            view.ViewModelMenu.SelectedItem = view.ViewModelMenu.Items.OfType<CultureInfo>().Single(x => x.Name == "en");
            AvaloniaUi.Pump();
            LocalizationManager.Default.Culture.Name.Should().Be("en");
            LanguageScope.Set("da-DK");
            AvaloniaUi.Pump();

            Selected(view.ViewModelMenu).Should().Be("da");
            LocalizationManager.Default.Culture.Name.Should().Be("da-DK");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task ViewModelMenu_When_TheChosenLanguageIsRemovedAndComesBack_Then_ItIsSelectedAgain()
    {
        return AvaloniaUi.Run(async () =>
        {
            using var language = new LanguageScope("sw");
            var source = new DictionaryCatalogSource().Add("sw", "Open", "Fungua");
            var catalogs = LocalizationManager.RegisterCatalogs("AvMenuBack", source);
            var view = new MenuView { DataContext = new ViewModel() };
            view.ViewModelMenu.DataContext = new LanguageMenu();
            AvaloniaUi.Show(view);
            Selected(view.ViewModelMenu).Should().Be("sw");

            await Task.Run(catalogs.Dispose);
            AvaloniaUi.Pump();
            Selected(view.ViewModelMenu).Should().BeNull();
            LocalizationManager.Default.Culture.Name.Should().Be("sw");
            DataValidationErrors.GetHasErrors(view.ViewModelMenu).Should().BeFalse();

            using var registration = await Task.Run(() => LocalizationManager.RegisterCatalogs("AvMenuBack", source));
            AvaloniaUi.Pump();
            Selected(view.ViewModelMenu).Should().Be("sw");
            LocalizationManager.Default.Culture.Name.Should().Be("sw");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Indicator_When_PoFilesAreUsed_Then_ItIsVisibleAndOtherwiseNot()
    {
        return AvaloniaUi.Run(async () =>
        {
            var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "Sundew.GetText.Avalonia.Tests", Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                Directory.CreateDirectory(Path.Combine(folder, "da"));
                File.WriteAllText(Path.Combine(folder, "da", "AvIndicator.po"), "msgid \"Open\"\nmsgstr \"Luk op\"\n");
                var view = AvaloniaUi.Show(new MenuView { DataContext = new ViewModel() });
                view.Indicator.IsVisible.Should().BeFalse();

                var catalogs = await Task.Run(() => LocalizationManager.RegisterCatalogs("AvIndicator", new FolderCatalogSource(folder)));
                AvaloniaUi.Pump();

                view.Indicator.IsVisible.Should().BeTrue();
                view.Mode.Text.Should().Be("Catalogs: Po");
                catalogs.Dispose();
                AvaloniaUi.Pump();
                view.Indicator.IsVisible.Should().BeFalse();
                AvaloniaUi.Close(view);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        });
    }

    private static string[] Names(ComboBox menu) => menu.Items.OfType<CultureInfo>().Select(x => x.Name).ToArray();

    private static string? Selected(ComboBox menu) => (menu.SelectedItem as CultureInfo)?.Name;
}
