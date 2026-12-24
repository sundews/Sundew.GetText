// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestSequence.LanguageMenu.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Testing;

using System;
using System.IO;
using System.Threading.Tasks;
using Sundew.GetText.WinUI.Development.Tester.Views;

/// <content>
/// Checks of the language menu and the catalog mode (LM1-LM9): the menu switches the language, keeps a culture that is not in its list, and
/// follows languages that are added and removed on a worker thread, as a followed .po file does.
/// </content>
internal sealed partial class TestSequence
{
    private const string MenuPo = "msgid \"\"\nmsgstr \"\"\n\"Language: nl\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\nmsgid \"Open file\"\nmsgstr \"Bestand openen\"\n";

    private async Task CheckLanguageMenu()
    {
        const string Languages = "da,de,en";
        const string LanguagesWithDutch = "da,de,en,nl";
        var texts = this.window.TextsView;
        var folder = Path.Combine(Path.GetTempPath(), "Sundew.GetText.WinUI.Development.Tester", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "nl"));
        await File.WriteAllTextAsync(Path.Combine(folder, "nl", AppDomain + ".po"), MenuPo);
        var mode = LocalizationManager.Default.CatalogMode;
        var modeWithPo = mode == CatalogMode.LivePo ? CatalogMode.LivePo : CatalogMode.Po;
        SetCulture(Danish);
        var view = new LanguageMenuView();
        this.window.Dynamic.Children.Add(view);
        try
        {
            await Delay(500);
            this.runner.Check("LM1a", "language menu: da is selected for da-DK", () => view.Value, $"{Languages}|da|Catalogs: {mode}");
            this.runner.Check("LM1b", "language menu: the culture keeps its region", () => LocalizationManager.Default.Culture.Name, "da-DK");
            this.runner.Check("LM1c", "language menu: the item template shows the native name", () => VisualTree.TaggedTexts(view.Box, "Language", 1), "dansk");

            view.Choose("en");
            await Delay(300);
            this.runner.Check("LM2", "language menu: choosing a language switches to it", () => $"{LocalizationManager.Default.Culture.Name}|{texts.OpenFileValue}|{view.Value}", $"en|Open file|{Languages}|en|Catalogs: {mode}");

            await this.Switch(Danish);
            this.runner.Check("LM3", "language menu: follows a switch in code, which keeps its region", () => $"{LocalizationManager.Default.Culture.Name}|{view.Value}", $"da-DK|{Languages}|da|Catalogs: {mode}");

            var dutch = await Task.Run(() => LocalizationManager.RegisterCatalogs(AppDomain, new FolderCatalogSource(folder)));
            await Delay(300);
            this.runner.Check("LM4", "language menu: a language added on a worker thread is listed, and the catalog mode is shown", () => $"{LocalizationManager.Default.Culture.Name}|{view.Value}", $"da-DK|{LanguagesWithDutch}|da|Catalogs: {modeWithPo}");

            view.Choose("nl");
            await Delay(300);
            this.runner.Check("LM5", "language menu: choosing the added language", () => $"{LocalizationManager.Default.Culture.Name}|{texts.OpenFileValue}|{view.Value}", $"nl|Bestand openen|{LanguagesWithDutch}|nl|Catalogs: {modeWithPo}");

            await Task.Run(dutch.Dispose);
            await Delay(300);
            this.runner.Check("LM6", "language menu: the chosen language removed on a worker thread: no selection, and the culture stays", () => $"{LocalizationManager.Default.Culture.Name}|{view.Value}", $"nl|{Languages}|none|Catalogs: {mode}");

            dutch = await Task.Run(() => LocalizationManager.RegisterCatalogs(AppDomain, new FolderCatalogSource(folder)));
            await Delay(300);
            this.runner.Check("LM7", "language menu: it is selected again when it comes back", () => $"{LocalizationManager.Default.Culture.Name}|{view.Value}", $"nl|{LanguagesWithDutch}|nl|Catalogs: {modeWithPo}");

            await Task.Run(() => SetCulture(English));
            await Delay(300);
            this.runner.Check("LM8", "language menu: follows a switch on a worker thread", () => $"{LocalizationManager.Default.Culture.Name}|{view.Value}", $"en-US|{LanguagesWithDutch}|en|Catalogs: {modeWithPo}");

            dutch.Dispose();
            await Delay(300);
            this.runner.Check("LM9", "language menu: a language removed on the UI thread", () => $"{LocalizationManager.Default.Culture.Name}|{view.Value}", $"en-US|{Languages}|en|Catalogs: {mode}");
        }
        finally
        {
            this.window.Dynamic.Children.Remove(view);
            Directory.Delete(folder, true);
        }

        await this.Switch(English);
    }
}
