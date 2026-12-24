// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FolderCatalogSourceTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Sources;

using System;
using System.Collections.Generic;
using System.IO;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The folder layout of <see cref="FolderCatalogSource"/>.
/// </summary>
public class FolderCatalogSourceTest
{
    private const string Po = "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=UTF-8\\n\"\n\nmsgid \"Open\"\nmsgstr \"Åbn\"\n";

    [Test]
    [Arguments("da/Messages.mo", "da")]
    [Arguments("da/LC_MESSAGES/Messages.mo", "da")]
    [Arguments("fr_CA/Messages.mo", "fr-CA")]
    [Arguments("fr-CA/LC_MESSAGES/Messages.mo", "fr-CA")]
    [Arguments("DA/messages.mo", "da")]
    public void TryLoad_When_TheFileIsInASupportedLayout_Then_TheCatalogIsLoaded(string relativePath, string cultureName)
    {
        using var folder = new TemporaryFolder();
        folder.Write(relativePath, "Open", "Åbn");
        var source = new FolderCatalogSource(folder.Path);

        var catalog = source.TryLoad("Messages", cultureName);

        catalog.Should().NotBeNull();
        catalog!.GetString("Open").Should().Be("Åbn");
        catalog.CultureInfo.Name.Should().Be(cultureName);
    }

    [Test]
    [Arguments("da/Messages.po", "da")]
    [Arguments("da/LC_MESSAGES/Messages.po", "da")]
    [Arguments("fr_CA/Messages.po", "fr-CA")]
    [Arguments("DA/messages.PO", "da")]
    public void TryLoad_When_AMoAndAPoAreAtTheSamePlace_Then_ThePoIsLoaded(string relativePath, string cultureName)
    {
        using var folder = new TemporaryFolder();
        folder.Write(Path.ChangeExtension(relativePath, ".mo"), "Open", "Åbn (mo)");
        folder.WriteBytes(relativePath, System.Text.Encoding.UTF8.GetBytes(Po));

        var catalog = new FolderCatalogSource(folder.Path).TryLoad("Messages", cultureName);

        catalog!.GetString("Open").Should().Be("Åbn");
        catalog.CultureInfo.Name.Should().Be(cultureName);
    }

    [Test]
    public void TryLoad_When_TheMoIsAtAnEarlierPlaceThanThePo_Then_TheMoIsLoaded()
    {
        using var folder = new TemporaryFolder();
        folder.Write("da/Messages.mo", "Open", "Åbn (mo)");
        folder.WriteBytes("da/LC_MESSAGES/Messages.po", System.Text.Encoding.UTF8.GetBytes(Po));

        new FolderCatalogSource(folder.Path).TryLoad("Messages", "da")!.GetString("Open").Should().Be("Åbn (mo)");
    }

    [Test]
    public void TryLoad_When_NoFileExists_Then_NullIsReturned()
    {
        using var folder = new TemporaryFolder();
        folder.Write("da/Messages.mo", "Open", "Åbn");
        var source = new FolderCatalogSource(folder.Path);

        source.TryLoad("Messages", "fr").Should().BeNull();
        source.TryLoad("Other", "da").Should().BeNull();
        new FolderCatalogSource(System.IO.Path.Combine(folder.Path, "missing")).TryLoad("Messages", "da").Should().BeNull();
    }

    [Test]
    public void Folder_When_NotGiven_Then_ItIsTheApplicationBaseDirectory()
    {
        new FolderCatalogSource().Folder.Should().Be(Path.GetFullPath(AppContext.BaseDirectory));
    }

    [Test]
    public void Equals_When_TheFoldersAreTheSame_Then_TheSourcesAreEqual()
    {
        var relative = new FolderCatalogSource(".");
        var absolute = new FolderCatalogSource(Directory.GetCurrentDirectory());
        var other = new FolderCatalogSource(AppContext.BaseDirectory + "other");

        relative.Should().Be(absolute);
        relative.GetHashCode().Should().Be(absolute.GetHashCode());
        relative.Should().NotBe(other);
    }

    [Test]
    public void RegisterCatalogs_When_AFolderSourceIsRegistered_Then_TheManagerFallsBackThroughIt()
    {
        using var folder = new TemporaryFolder();
        var domain = "Test." + Guid.NewGuid().ToString("N");
        folder.Write("fr/" + domain + ".mo", "Open", "Ouvrir");
        LocalizationManager.RegisterCatalogs(domain, new FolderCatalogSource(folder.Path));

        new LocalizationManager(Cultures.CanadianFrench).GetString(domain, "Open").Should().Be("Ouvrir");
    }

    // Disposing the registration of a looked-up domain invalidates every manager, so it must not run alongside the tests that count notifications.
    [Test]
    [NotInParallel("CatalogRefresh")]
    [Arguments(-1)]
    [Arguments(int.MinValue)]
    [Arguments(int.MaxValue)]
    [Arguments(0x10000000)]
    public void Lookups_When_TheStringCountOfTheFileIsCorrupt_Then_TheMsgidIsReturned(int stringCount)
    {
        // A corrupt count used to make MoFileParser throw OverflowException or OutOfMemoryException, which escaped
        // CatalogRegistry.TryLoad, so every lookup and LocalizedText.Text of the culture threw.
        using var folder = new TemporaryFolder();
        var domain = "Test." + Guid.NewGuid().ToString("N");
        var bytes = MoWriter.Write("Content-Type: text/plain; charset=UTF-8\n", new[] { new KeyValuePair<string, string[]>("Open", new[] { "Åbn" }) });
        BitConverter.GetBytes(stringCount).CopyTo(bytes, 8);
        folder.WriteBytes("da/" + domain + ".mo", bytes);
        using var registration = LocalizationManager.RegisterCatalogs(domain, new FolderCatalogSource(folder.Path));
        var manager = new LocalizationManager(Cultures.Danish);

        manager.GetString(domain, "Open").Should().Be("Open");
        manager.Text(domain, "Open").Text.Should().Be("Open");
        new LocalizationManager(Cultures.Danish, new Dictionary<string, ICatalogSource> { [domain] = new FolderCatalogSource(folder.Path) }).Text(domain, "Open").Text.Should().Be("Open");
    }

    private sealed class TemporaryFolder : IDisposable
    {
        public TemporaryFolder()
        {
            this.Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Sundew.GetText.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(this.Path);
        }

        public string Path { get; }

        public void Write(string relativePath, string text, string translation)
        {
            var path = System.IO.Path.Combine(this.Path, relativePath);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, MoWriter.Write("Content-Type: text/plain; charset=UTF-8\n", new[] { new KeyValuePair<string, string[]>(text, new[] { translation }) }));
        }

        public void WriteBytes(string relativePath, byte[] bytes)
        {
            var path = System.IO.Path.Combine(this.Path, relativePath);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, bytes);
        }

        public void Dispose()
        {
            Directory.Delete(this.Path, true);
        }
    }
}
