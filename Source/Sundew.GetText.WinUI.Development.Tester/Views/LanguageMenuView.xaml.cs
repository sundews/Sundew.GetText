// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LanguageMenuView.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Views;

using System.Globalization;
using System.Linq;
using Microsoft.UI.Xaml.Controls;
using Sundew.GetText.WinUI.Development.Tester.ViewModels;

public sealed partial class LanguageMenuView : UserControl
{
    public LanguageMenuView()
    {
        this.InitializeComponent();
        this.ShowCatalogMode();
        LocalizationManager.Default.PropertyChanged += (_, _) => this.DispatcherQueue.TryEnqueue(this.ShowCatalogMode);
    }

    public LanguageMenu Menu { get; } = new LanguageMenu();

    /// <summary>
    /// Gets the names of the listed languages, the selected one and the text of the catalog mode.
    /// </summary>
    public string Value => $"{string.Join(",", this.LanguageBox.Items.OfType<CultureInfo>().Select(x => x.Name))}|{(this.LanguageBox.SelectedItem as CultureInfo)?.Name ?? "none"}|{this.Catalogs.Text}";

    /// <summary>
    /// Gets the box that shows the languages.
    /// </summary>
    internal ComboBox Box => this.LanguageBox;

    /// <summary>
    /// Selects a language as a user does.
    /// </summary>
    /// <param name="name">The culture name.</param>
    public void Choose(string name)
    {
        this.LanguageBox.SelectedItem = this.LanguageBox.Items.OfType<CultureInfo>().Single(x => x.Name == name);
    }

    private void ShowCatalogMode() => this.Catalogs.Text = "Catalogs: " + LocalizationManager.Default.CatalogMode;
}
