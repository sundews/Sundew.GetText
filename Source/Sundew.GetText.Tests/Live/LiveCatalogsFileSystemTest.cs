// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveCatalogsFileSystemTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Live;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Internal;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The live catalogs with the real file system watcher and real time: what editors, sgx and version control do to .po files reaches live texts.
/// </summary>
[NotInParallel("CatalogRefresh")]
public class LiveCatalogsFileSystemTest
{
    private const string Domain = "Live";
    private const string DanishFile = "Live/da/Live.po";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);
    private static readonly CultureInfo Dutch = CultureInfo.GetCultureInfo("nl");

    [Test]
    [Arguments(SaveKind.InPlace)]
    [Arguments(SaveKind.Twice)]
    [Arguments(SaveKind.TemporaryFileMovedOver)]
    [Arguments(SaveKind.BackupThenRename)]
    [Arguments(SaveKind.Replace)]
    [Arguments(SaveKind.DeleteAndCreate)]
    [Arguments(SaveKind.LockedForAWhile)]
    public async Task Text_When_AnEditorSavesThePo_Then_TheLiveTextIsRefreshedEachTime(SaveKind kind)
    {
        using var folder = CreateFolder();
        using var failures = new FailureRecorder(Domain);
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(LiveCatalogEnvironment.Default));
        var text = new LocalizationManager(Cultures.Danish).Text(Domain, "Open");
        text.Text.Should().Be("Åbn");

        for (var i = 1; i <= 3; i++)
        {
            await SaveAsync(folder.GetPath(DanishFile), LiveFolder.Po("Åbn " + i), kind);
            await WaitForAsync(text, "Åbn " + i);
        }

        failures.Failures.Should().BeEmpty();
    }

    [Test]
    [Arguments(DanishFile, null, "Live/nl/Live.po")]
    [Arguments(DanishFile, null, "Live/nl/LC_MESSAGES/Live.po")]
    [Arguments("Catalogs/da.po", null, "Catalogs/nl.po")]
    [Arguments("Catalogs", "Catalogs/", "Catalogs/nl.po")]
    public async Task Text_When_ALanguageIsAdded_Then_TheLiveTextIsTranslated(string location, string? catalogPath, string added)
    {
        using var folder = new LiveFolder();
        folder.Locate(location, catalogPath);
        folder.Write(catalogPath is null ? location : location + "/Live.pot", LiveFolder.Po("Åbn"));
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(LiveCatalogEnvironment.Default));
        var text = new LocalizationManager(Dutch).Text(Domain, "Open");
        text.Text.Should().Be("Open");

        folder.Write(added, LiveFolder.Po("Openen"));

        await WaitForAsync(text, "Openen");
    }

    [Test]
    public async Task AvailableCultures_When_ALanguageIsAddedAndDeleted_Then_ItIsRaisedAndTheTextsAreInTheChosenLanguage()
    {
        using var folder = CreateFolder();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(LiveCatalogEnvironment.Default));
        var manager = new LocalizationManager(Cultures.Danish);
        manager.CatalogMode.Should().Be(CatalogMode.LivePo);
        IReadOnlyList<CultureInfo> shown = manager.AvailableCultures;
        shown.Should().NotContain(Dutch);
        manager.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LocalizationManager.AvailableCultures))
            {
                Volatile.Write(ref shown, manager.AvailableCultures);
            }
        };

        folder.Write("Live/nl/Live.po", LiveFolder.Po("Openen"));
        await WaitForAsync(() => Volatile.Read(ref shown).Contains(Dutch), "a list with the new language");
        manager.Culture = Dutch;
        manager.GetString(Domain, "Open").Should().Be("Openen");

        File.Delete(folder.GetPath("Live/nl/Live.po"));
        await WaitForAsync(() => !Volatile.Read(ref shown).Contains(Dutch), "a list without the deleted language");
    }

    [Test]
    public async Task Text_When_AFolderWithALanguageIsMovedIn_Then_TheLiveTextIsTranslated()
    {
        using var folder = CreateFolder();
        folder.Write("Elsewhere/nl/Live.po", LiveFolder.Po("Openen"));
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(LiveCatalogEnvironment.Default));
        var text = new LocalizationManager(Dutch).Text(Domain, "Open");
        text.Text.Should().Be("Open");

        Directory.Move(folder.GetPath("Elsewhere/nl"), folder.GetPath("Live/nl"));

        await WaitForAsync(text, "Openen");
    }

    [Test]
    public async Task Text_When_AMessagesFolderIsMovedIntoAndOutOfTheFolderOfACulture_Then_TheLiveTextFollows()
    {
        using var folder = CreateFolder();
        folder.Write("Elsewhere/LC_MESSAGES/Live.po", LiveFolder.Po("Openen"));
        Directory.CreateDirectory(folder.GetPath("Live/nl"));
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(LiveCatalogEnvironment.Default));
        var text = new LocalizationManager(Dutch).Text(Domain, "Open");
        text.Text.Should().Be("Open");

        Directory.Move(folder.GetPath("Elsewhere/LC_MESSAGES"), folder.GetPath("Live/nl/LC_MESSAGES"));
        await WaitForAsync(text, "Openen");
        Directory.Move(folder.GetPath("Live/nl/LC_MESSAGES"), folder.GetPath("Elsewhere/LC_MESSAGES"));

        await WaitForAsync(text, "Open");
    }

    [Test]
    public async Task Text_When_ThePoIsBrokenAndMended_Then_TheLastTextIsKeptAndTheFailureIsReportedOnce()
    {
        using var folder = CreateFolder();
        using var failures = new FailureRecorder(Domain);
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(LiveCatalogEnvironment.Default));
        var text = new LocalizationManager(Cultures.Danish).Text(Domain, "Open");
        text.Text.Should().Be("Åbn");

        folder.Write(DanishFile, "msgid \"Open\"\nmsgstr \"Luk");
        await WaitForAsync(() => failures.Failures.Count > 0, "a failure");
        text.Text.Should().Be("Åbn");

        folder.Write(DanishFile, LiveFolder.Po("Luk op"));
        await WaitForAsync(text, "Luk op");
        failures.Failures.Should().ContainSingle();
    }

    [Test]
    public async Task Text_When_TheFolderIsDeletedAndCreatedAgain_Then_TheLiveTextFollows()
    {
        using var folder = CreateFolder();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(LiveCatalogEnvironment.Default));
        var text = new LocalizationManager(Cultures.Danish).Text(Domain, "Open");
        text.Text.Should().Be("Åbn");

        Directory.Delete(folder.GetPath("Live"), true);
        await WaitForAsync(text, "Åbn (embedded)");
        folder.Write(DanishFile, LiveFolder.Po("Åbn (back)"));
        await WaitForAsync(text, "Åbn (back)");
        folder.Write(DanishFile, LiveFolder.Po("Luk op"));

        await WaitForAsync(text, "Luk op");
    }

    [Test]
    public async Task Text_When_TheFolderIsReplacedByAnotherOne_Then_TheLiveTextFollowsTheNewOne()
    {
        using var folder = CreateFolder();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(LiveCatalogEnvironment.Default));
        var text = new LocalizationManager(Cultures.Danish).Text(Domain, "Open");
        text.Text.Should().Be("Åbn");

        for (var i = 1; i <= 2; i++)
        {
            folder.Write("Next/da/Live.po", LiveFolder.Po("Åbn " + i));
            Directory.Move(folder.GetPath("Live"), folder.GetPath("Live.bak" + i));
            Directory.Move(folder.GetPath("Next"), folder.GetPath("Live"));
            await WaitForAsync(text, "Åbn " + i);
            folder.Write(DanishFile, LiveFolder.Po("Luk op " + i));
            await WaitForAsync(text, "Luk op " + i);
        }
    }

    [Test]
    public async Task Text_When_TheFolderAndTheOneAboveAreGoneForLong_Then_TheLiveTextFollowsWhenTheyAreBack()
    {
        const string File = "Texts/Live/da/Live.po";
        using var folder = new LiveFolder().Locate(File, DanishFile);
        folder.Write(File, LiveFolder.Po("Åbn"));
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(LiveCatalogEnvironment.Default));
        var manager = new LocalizationManager(Cultures.Danish);
        var text = manager.Text(Domain, "Open");
        text.Text.Should().Be("Åbn");
        manager.CatalogMode.Should().Be(CatalogMode.LivePo);

        Directory.Delete(folder.GetPath("Texts"), true);
        await WaitForAsync(() => manager.CatalogMode == CatalogMode.Po, "the end of the tries");
        text.Text.Should().Be("Åbn (embedded)");
        folder.Write(File, LiveFolder.Po("Åbn (back)"));
        await WaitForAsync(text, "Åbn (back)");
        folder.Write(File, LiveFolder.Po("Luk op"));

        await WaitForAsync(text, "Luk op");
        manager.CatalogMode.Should().Be(CatalogMode.LivePo);
    }

    [Test]
    public void Dispose_When_TheRegistrationIsRemoved_Then_TheFolderCanBeDeleted()
    {
        using var folder = CreateFolder();
        var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(LiveCatalogEnvironment.Default));
        new LocalizationManager(Cultures.Danish).GetString(Domain, "Open").Should().Be("Åbn");

        registration.Dispose();
        Directory.Delete(folder.Path, true);

        Directory.Exists(folder.Path).Should().BeFalse();
    }

    private static LiveFolder CreateFolder()
    {
        var folder = new LiveFolder().Locate(DanishFile);
        folder.Write(DanishFile, LiveFolder.Po("Åbn"));
        return folder;
    }

    private static async Task SaveAsync(string path, string text, SaveKind kind)
    {
        var temporaryPath = path + ".tmp";
        var backupPath = path + "~";
        switch (kind)
        {
            case SaveKind.InPlace:
                File.WriteAllText(path, text);
                break;
            case SaveKind.Twice:
                File.WriteAllText(path, text.Substring(0, text.Length / 2));
                File.WriteAllText(path, text);
                break;
            case SaveKind.TemporaryFileMovedOver:
                File.WriteAllText(temporaryPath, text);
                File.Move(temporaryPath, path, true);
                break;
            case SaveKind.BackupThenRename:
                File.WriteAllText(temporaryPath, text);
                File.Delete(backupPath);
                File.Move(path, backupPath);
                File.Move(temporaryPath, path);
                break;
            case SaveKind.Replace:
                File.WriteAllText(temporaryPath, text);
                File.Replace(temporaryPath, path, backupPath);
                break;
            case SaveKind.DeleteAndCreate:
                File.Delete(path);
                File.WriteAllText(path, text);
                break;
            case SaveKind.LockedForAWhile:
                await using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    await stream.WriteAsync(Encoding.UTF8.GetBytes(text));
                    await stream.FlushAsync();
                    await Task.Delay(500);
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }

    private static Task WaitForAsync(LocalizedText text, string expected)
    {
        return WaitForAsync(() => text.Text == expected, "the text " + expected);
    }

    private static async Task WaitForAsync(Func<bool> condition, string description)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            if (watch.Elapsed > Timeout)
            {
                throw new TimeoutException("There was not " + description + " in time.");
            }

            await Task.Delay(10);
        }
    }

    /// <summary>
    /// How an editor saves a file.
    /// </summary>
    public enum SaveKind
    {
        /// <summary>The file is overwritten.</summary>
        InPlace,

        /// <summary>The file is overwritten twice, the first time incompletely.</summary>
        Twice,

        /// <summary>A temporary file is moved over the file.</summary>
        TemporaryFileMovedOver,

        /// <summary>The file is renamed to a backup and a temporary file to the file, as Poedit does.</summary>
        BackupThenRename,

        /// <summary>A temporary file replaces the file with File.Replace, as Visual Studio does.</summary>
        Replace,

        /// <summary>The file is deleted and created again.</summary>
        DeleteAndCreate,

        /// <summary>The file cannot be read for half a second after it was written.</summary>
        LockedForAWhile,
    }
}
