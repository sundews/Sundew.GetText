// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AvailableCulturesTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Loaders;
using Sundew.GetText.Tests.Infrastructure;
using Sundew.GetText.Tests.Live;
using TUnit.Core;

/// <summary>
/// <see cref="LocalizationManager.AvailableCultures"/> and <see cref="LocalizationManager.GetAvailableCultures"/>. The property answers for every
/// registration, so the tests must not run alongside those that register catalogs. This assembly registers da, de, fr and ru itself, and
/// it and the sample library are written in en.
/// </summary>
[NotInParallel("CatalogRefresh")]
public class AvailableCulturesTest
{
    private const string App = "App";
    private const string LiveDomain = "Live";
    private const string DanishFile = "Live/da/Live.po";

    /// <summary>
    /// Lets go of the managers of earlier tests, which may ask the sources of this one.
    /// </summary>
    [Before(Test)]
    public void CollectUnusedManagers() => UnusedManagers.Collect();

    [Test]
    [Arguments("Catalogs/da.mo Catalogs/pt_BR.mo Catalogs/zh-Hant-TW.po", "da pt-BR zh-Hant-TW")]
    [Arguments("Locales/da/App.mo Locales/pt_BR/App.po Locales/sr_Latn/App.mo", "da pt-BR sr-Latn")]
    [Arguments("Locales/da/LC_MESSAGES/App.mo Locales/fr_CA/LC_MESSAGES/App.po", "da fr-CA")]
    [Arguments("DA/app.PO es-419/App.mo ca_ES_valencia/App.mo", "ca-ES-VALENCIA da es-419")]
    [Arguments("da.po da/App.po da/LC_MESSAGES/App.mo", "da")]
    [Arguments("Catalogs/App.mo Locales/App.po LC_MESSAGES/App.po bin-x/App.po App.mo", "")]
    [Arguments("App/src/App.mo App/obj/LC_MESSAGES/App.mo Catalogs/old.mo Catalogs/da-old/App.mo Catalogs/i18n.po", "")]
    [Arguments("da/Other.mo Catalogs/Other.po Other/de/LC_MESSAGES/Other.po", "")]
    [Arguments("zh_Hant-TW/App.mo Catalogs/readme.txt", "")]
    [Arguments("ast.mo an-ES.mo ace.mo io.po", "an-ES ast io")]
    public void GetAvailableCultures_When_CatalogsAreEmbedded_Then_TheyAreExactlyTheCulturesWhoseCatalogIsFound(string paths, string expected)
    {
        var assembly = new FakeAssembly(null, paths.Split(' '));
        var source = new EmbeddedCatalogSource(assembly);
        using var registration = LocalizationManager.RegisterCatalogs(App, source);

        var cultures = new LocalizationManager(Cultures.English).GetAvailableCultures(App);

        cultures.Select(x => x.Name).Should().Equal(Split(expected));
        foreach (var culture in cultures)
        {
            TryLoad(source, culture.Name).Should().BeTrue("switching to {0} finds a catalog", culture);
        }

        GC.KeepAlive(assembly);
    }

    [Test]
    public void GetAvailableCultures_When_TheCatalogIsOfAPseudoLanguage_Then_ItIsListed()
    {
        var assembly = new FakeAssembly(null, "Catalogs/qps-ploc.po");
        using var registration = LocalizationManager.RegisterCatalogs(App, new EmbeddedCatalogSource(assembly));
        var manager = new LocalizationManager(Cultures.English);

        // The spelling is that of the platform: qps-Ploc or qps-PLOC.
        var culture = manager.GetAvailableCultures(App).Should().ContainSingle().Subject;
        culture.Name.Should().BeEquivalentTo("qps-ploc");
        manager.Culture = culture;
        manager.GetString(App, "Open").Should().Be("Catalogs/qps-ploc.po");
        manager.CatalogMode.Should().Be(CatalogMode.Po);
        GC.KeepAlive(assembly);
    }

    [Test]
    [Arguments("en", "da", "da en")]
    [Arguments("en-US", "da", "da en-US")]
    [Arguments("en-US", "da en-GB", "da en-GB en-US")]
    [Arguments("en-US", "da en", "da en")]
    [Arguments("en", "da en-GB", "da en en-GB")]
    [Arguments("en-US", "da en-US", "da en-US")]
    [Arguments("zh-CN", "zh-Hans", "zh-Hans")]
    [Arguments("de", "", "de")]
    [Arguments(null, "da", "da")]
    [Arguments("", "da", "da")]
    [Arguments("not a culture", "da", "da")]
    public void GetAvailableCultures_When_TheAssemblyHasANeutralLanguage_Then_ItIsAddedUnlessTheListHasACultureItFallsBackTo(string? neutralLanguage, string catalogs, string expected)
    {
        var assembly = new FakeAssembly(neutralLanguage, Split(catalogs).Select(x => "Catalogs/" + x + ".mo").ToArray());
        using var registration = LocalizationManager.RegisterCatalogs(App, new EmbeddedCatalogSource(assembly));

        new LocalizationManager(Cultures.English).GetAvailableCultures(App).Select(x => x.Name).Should().Equal(Split(expected));
        GC.KeepAlive(assembly);
    }

    [Test]
    public void AvailableCultures_When_LibrariesHaveOtherLanguagesThanTheApp_Then_AllAreListedAndTheDomainOfTheAppHasItsOwn()
    {
        var app = new FakeAssembly("en-US", "Catalogs/sw.mo", "Catalogs/cy.mo");
        var library = new FakeAssembly("nb", "Catalogs/sw.mo", "Catalogs/gd.mo");
        using var first = LocalizationManager.RegisterCatalogs(App, new EmbeddedCatalogSource(app));
        using var second = LocalizationManager.RegisterCatalogs("Library", new EmbeddedCatalogSource(library));
        var manager = new LocalizationManager(Cultures.English);

        var names = manager.AvailableCultures.Select(x => x.Name).ToList();

        names.Should().Contain(new[] { "cy", "da", "en", "gd", "nb", "sw" }).And.NotContain("en-US", "this assembly is written in en");
        names.Should().OnlyHaveUniqueItems().And.BeInAscendingOrder(StringComparer.OrdinalIgnoreCase);
        manager.GetAvailableCultures(App).Select(x => x.Name).Should().Equal("cy", "en-US", "sw");
        manager.GetAvailableCultures("Library").Select(x => x.Name).Should().Equal("gd", "nb", "sw");
        GC.KeepAlive(app);
        GC.KeepAlive(library);
    }

    [Test]
    public void GetAvailableCultures_When_NothingIsRegistered_Then_ItIsEmptyAndTheArgumentIsChecked()
    {
        var manager = new LocalizationManager(Cultures.English);

        manager.GetAvailableCultures(CreateDomain()).Should().BeEmpty();
        var act = () => manager.GetAvailableCultures(null!);
        act.Should().Throw<ArgumentNullException>();
    }

    [Test]
    public void AvailableCultures_When_ReadAgain_Then_ItIsTheSameUnchangeableListAndNoCatalogIsLoaded()
    {
        var source = new DictionaryCatalogSource().Add("sw", "Open", "Fungua");
        var broken = new FakeAssembly("en", "Catalogs/cy.mo", "Catalogs/gd.po");
        using var failures = new FailureRecorder(App);
        using var first = LocalizationManager.RegisterCatalogs(CreateDomain(), source);
        using var second = LocalizationManager.RegisterCatalogs(App, new EmbeddedCatalogSource(broken));
        var manager = new LocalizationManager(Cultures.English);

        var cultures = manager.AvailableCultures;

        cultures.Select(x => x.Name).Should().Contain(new[] { "cy", "gd", "sw" }, "a catalog is listed without looking into it");
        manager.AvailableCultures.Should().BeSameAs(cultures);
        var act = () => ((IList<CultureInfo>)cultures).Add(Cultures.Japanese);
        act.Should().Throw<NotSupportedException>();
        source.LoadCount.Should().Be(0);
        failures.Failures.Should().BeEmpty();
        GC.KeepAlive(broken);
    }

    [Test]
    public void AvailableCultures_When_APluginIsRegisteredAndRemoved_Then_ItIsRaisedOnceEachAndOnlyWhenTheListChanged()
    {
        var plugin = new FakeAssembly("en", "Catalogs/sw.mo", "Catalogs/da.mo");
        var sameLanguages = new FakeAssembly("en", "Catalogs/da.mo");
        var manager = new LocalizationManager(Cultures.English);
        var raised = Listen(manager);
        var before = manager.AvailableCultures;

        using var none = LocalizationManager.RegisterCatalogs(CreateDomain(), new EmbeddedCatalogSource(sameLanguages));
        manager.AvailableCultures.Should().BeSameAs(before);
        raised.Should().BeEmpty();

        var registration = LocalizationManager.RegisterCatalogs(CreateDomain(), new EmbeddedCatalogSource(plugin));
        raised.Should().Equal(Environment.CurrentManagedThreadId);
        manager.AvailableCultures.Select(x => x.Name).Should().Equal(before.Select(x => x.Name).Append("sw").OrderBy(x => x, StringComparer.OrdinalIgnoreCase));

        registration.Dispose();
        raised.Should().HaveCount(2);
        manager.AvailableCultures.Should().Equal(before);
        GC.KeepAlive(plugin);
        GC.KeepAlive(sameLanguages);
    }

    [Test]
    public void AvailableCultures_When_ItWasNotReadBefore_Then_NothingIsRaised()
    {
        var manager = new LocalizationManager(Cultures.English);
        var raised = Listen(manager);
        var source = new CountingSource();

        using var registration = LocalizationManager.RegisterCatalogs(App, source);

        raised.Should().BeEmpty();
        source.Calls.Should().Be(0);
        manager.AvailableCultures.Select(x => x.Name).Should().Contain("sw");
        manager.AvailableCultures.Select(x => x.Name).Should().Contain("sw");
        source.Calls.Should().Be(1);
    }

    [Test]
    public void AvailableCultures_When_ASourceThrows_Then_ItIsReportedOnceAndTheOthersAreListed()
    {
        using var failures = new FailureRecorder(App);
        var source = new DictionaryCatalogSource { Failure = new InvalidOperationException("custom source") };
        using var first = LocalizationManager.RegisterCatalogs(App, new DictionaryCatalogSource().Add("sw", "Open", "Fungua"));
        using var second = LocalizationManager.RegisterCatalogs(App, source);
        var manager = new LocalizationManager(Cultures.English);
        IReadOnlyList<CultureInfo>? seenBySubscriber = null;
        EventHandler<CatalogLoadFailed> onFailed = (_, _) => seenBySubscriber = manager.AvailableCultures;
        LocalizationManager.CatalogLoadFailed += onFailed;
        try
        {
            manager.AvailableCultures.Select(x => x.Name).Should().Contain("sw");
        }
        finally
        {
            LocalizationManager.CatalogLoadFailed -= onFailed;
        }

        using var other = LocalizationManager.RegisterCatalogs(CreateDomain(), new DictionaryCatalogSource().Add("cy", "Open", "Agor"));

        manager.AvailableCultures.Select(x => x.Name).Should().Contain(new[] { "cy", "sw" });
        seenBySubscriber!.Select(x => x.Name).Should().Contain("sw");
        var failure = failures.Failures.Should().ContainSingle().Subject;
        failure.CultureName.Should().BeEmpty();
        failure.Source.Should().BeSameAs(source);
        failure.Exception.Should().BeSameAs(source.Failure);
    }

    [Test]
    public void GetAvailableCultures_When_ASourceNamesOddCultures_Then_TheUsableOnesAreListedOnce()
    {
        using var registration = LocalizationManager.RegisterCatalogs(App, new NamingSource("pt_BR", "PT-br", string.Empty, null!, "no such culture", "da", "tlh"));
        using var silent = LocalizationManager.RegisterCatalogs(App, new NamingSource(null!));

        new LocalizationManager(Cultures.English).GetAvailableCultures(App).Select(x => x.Name).Should().Equal("da", "pt-BR", "tlh");
    }

    [Test]
    public void AvailableCultures_When_AManagerHasOverrides_Then_TheyReplaceTheCulturesOfTheirDomainButNotItsSourceLanguage()
    {
        var app = new FakeAssembly("nb", "Catalogs/sw.mo");
        var preview = new FakeAssembly("nn", "Catalogs/cy.mo");
        using var registration = LocalizationManager.RegisterCatalogs(App, new EmbeddedCatalogSource(app));
        var custom = new LocalizationManager(Cultures.English, new Dictionary<string, ICatalogSource> { [App] = new DictionaryCatalogSource().Add("gd", "Open", "Fosgail") });
        var embedded = new LocalizationManager(Cultures.English, new Dictionary<string, ICatalogSource> { [App] = new EmbeddedCatalogSource(preview) });

        custom.GetAvailableCultures(App).Select(x => x.Name).Should().Equal("gd", "nb");
        custom.AvailableCultures.Select(x => x.Name).Should().Contain(new[] { "da", "gd", "nb" }).And.NotContain("sw");
        embedded.GetAvailableCultures(App).Select(x => x.Name).Should().Equal("cy", "nb", "nn");
        new LocalizationManager(Cultures.English).GetAvailableCultures(App).Select(x => x.Name).Should().Equal("nb", "sw");
        GC.KeepAlive(app);
        GC.KeepAlive(preview);
    }

    [Test]
    public void AvailableCultures_When_ALanguageIsAddedOrDeletedInLiveMode_Then_ItIsRaisedOnceWithoutALookup()
    {
        using var folder = CreateFolder();
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(LiveDomain, folder.CreateSource(environment));
        var manager = new LocalizationManager(Cultures.Danish);
        var raised = Listen(manager);
        var before = manager.AvailableCultures;
        environment.Watchers.Should().ContainSingle("the list follows the folder from the first read");

        folder.Write("Live/sw/Live.po", string.Empty);
        environment.RaiseChanged();
        raised.Should().BeEmpty();
        environment.RunTimer();
        raised.Should().ContainSingle();
        manager.GetAvailableCultures(LiveDomain).Select(x => x.Name).Should().Equal("da", "de", "en", "fr", "ru", "sw");
        manager.AvailableCultures.Should().HaveCount(before.Count + 1);

        folder.Write("Live/sw/Live.po", LiveFolder.Po("Fungua"));
        environment.Change();
        raised.Should().ContainSingle("the languages are the same");
        manager.Culture = CultureInfo.GetCultureInfo("sw");
        manager.GetString(LiveDomain, "Open").Should().Be("Fungua");

        File.Delete(folder.GetPath("Live/sw/Live.po"));
        environment.Change();
        raised.Should().HaveCount(2);
        manager.AvailableCultures.Should().Equal(before);
        environment.Delay.Should().BeNull();
    }

    [Test]
    public void AvailableCultures_When_OnlyALanguageIsAdded_Then_TheTextsAreNotRefreshedAndLoadedCatalogsAreKept()
    {
        using var folder = CreateFolder();
        var environment = new ManualEnvironment();
        var other = new DictionaryCatalogSource().Add("da", "Save", "Gem");
        using var first = LocalizationManager.RegisterCatalogs(LiveDomain, folder.CreateSource(environment));
        using var second = LocalizationManager.RegisterCatalogs(LiveDomain, other);
        var manager = new LocalizationManager(Cultures.Danish);
        manager.GetString(LiveDomain, "Open").Should().Be("Åbn");
        manager.AvailableCultures.Should().NotBeEmpty();
        var text = manager.Text(LiveDomain, "Open");
        var values = new List<string>();
        using var subscription = text.Subscribe(new DelegateObserver(values.Add));

        folder.Write("Live/sw/Live.po", LiveFolder.Po("Fungua"));
        environment.Change();

        manager.AvailableCultures.Select(x => x.Name).Should().Contain("sw");
        manager.GetString(LiveDomain, "Save").Should().Be("Gem");
        values.Should().Equal("Åbn");
        other.LoadCount.Should().Be(1);
    }

    [Test]
    public void AvailableCultures_When_TheFolderIsReplacedInLiveMode_Then_NoLanguageIsMissingInBetween()
    {
        using var folder = CreateFolder();
        folder.Write("Live/sw/Live.po", LiveFolder.Po("Fungua"));
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(LiveDomain, folder.CreateSource(environment));
        var manager = new LocalizationManager(Cultures.Danish);
        var raised = Listen(manager);
        manager.AvailableCultures.Select(x => x.Name).Should().Contain("sw");
        manager.GetString(LiveDomain, "Open").Should().Be("Åbn");

        Directory.Move(folder.GetPath("Live"), folder.GetPath("Away"));
        environment.Watchers[0].Failed();
        environment.RunTimer().Should().BeTrue();
        manager.GetString(LiveDomain, "Open").Should().Be("Åbn (embedded)");
        raised.Should().BeEmpty();
        Directory.Move(folder.GetPath("Away"), folder.GetPath("Live"));
        environment.RunTimer().Should().BeTrue();

        raised.Should().BeEmpty();
        manager.AvailableCultures.Select(x => x.Name).Should().Contain("sw");
        environment.Delay.Should().BeNull();
    }

    [Test]
    public void GetAvailableCultures_When_AFolderIsRegistered_Then_TheLayoutsOfALookupAreListed()
    {
        using var folder = new LiveFolder();
        foreach (var path in new[] { "da/App.mo", "pt_BR/App.po", "sr-Latn/LC_MESSAGES/App.mo", "de/Other.mo", "Catalogs/App.mo", "obj/App.mo", "ja.po", "FR/app.PO" })
        {
            folder.Write(path, LiveFolder.Po("x"));
        }

        Directory.CreateDirectory(folder.GetPath("it"));
        var source = new FolderCatalogSource(folder.Path);
        using var registration = LocalizationManager.RegisterCatalogs(App, source);
        using var missing = LocalizationManager.RegisterCatalogs(App, new FolderCatalogSource(folder.GetPath("missing")));

        var cultures = new LocalizationManager(Cultures.English).GetAvailableCultures(App);

        cultures.Select(x => x.Name).Should().Equal("da", "fr", "pt-BR", "sr-Latn");
        cultures.Should().OnlyContain(x => TryLoad(source, x.Name));
        TryLoad(source, "ja").Should().BeFalse();
    }

    [Test]
    public void PropertyChanged_When_ACultureIsChosenFromTheList_Then_TheTextsAreInThatLanguage()
    {
        var manager = new LocalizationManager(Cultures.English);

        foreach (var culture in manager.GetAvailableCultures(TestCatalogData.TestDomain))
        {
            manager.Culture = culture;
            manager.AvailableCultures.Should().Contain(manager.Culture);
            manager.GetString(TestCatalogData.TestDomain, "Open").Should().Match(x => culture.Name == "en" ? x == "Open" : x != "Open");
        }
    }

    private static bool TryLoad(ICatalogSource source, string cultureName)
    {
        try
        {
            return source.TryLoad(App, cultureName) != null;
        }
        catch (Exception exception) when (exception is CatalogLoadingException or ArgumentException)
        {
            // The .mo files of the tests are found and broken.
            return true;
        }
    }

    private static List<int> Listen(LocalizationManager manager)
    {
        var threads = new List<int>();
        ((INotifyPropertyChanged)manager).PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LocalizationManager.AvailableCultures))
            {
                threads.Add(Environment.CurrentManagedThreadId);
            }
        };
        return threads;
    }

    private static LiveFolder CreateFolder()
    {
        var folder = new LiveFolder().Locate(DanishFile);
        folder.Write(DanishFile, LiveFolder.Po("Åbn"));
        return folder;
    }

    private static string[] Split(string names) => names.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    private static string CreateDomain()
    {
        return "Test." + Guid.NewGuid().ToString("N");
    }

    /// <summary>
    /// A source that counts how often it is asked for its cultures.
    /// </summary>
    private sealed class CountingSource : ICatalogSource
    {
        public int Calls { get; private set; }

        public Catalog? TryLoad(string domain, string cultureName) => null;

        public IReadOnlyCollection<string> GetCultureNames(string domain)
        {
            this.Calls++;
            return new[] { "sw" };
        }
    }

    /// <summary>
    /// A source without catalogs that names cultures.
    /// </summary>
    private sealed class NamingSource : ICatalogSource
    {
        private readonly string[]? names;

        public NamingSource(params string[]? names)
        {
            this.names = names;
        }

        public Catalog? TryLoad(string domain, string cultureName) => null;

        public IReadOnlyCollection<string> GetCultureNames(string domain) => this.names!;
    }
}
