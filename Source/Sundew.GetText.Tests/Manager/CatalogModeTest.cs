// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogModeTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using Sundew.GetText.Tests.Live;
using TUnit.Core;

/// <summary>
/// <see cref="LocalizationManager.CatalogMode"/> and its change notification. It answers for every registration, so the tests must not run
/// alongside those that register .po files. The catalogs this assembly registers itself are compiled.
/// </summary>
[NotInParallel("CatalogRefresh")]
public class CatalogModeTest
{
    private const string LiveDomain = "Live";
    private const string DanishFile = "Live/da/Live.po";

    /// <summary>
    /// Lets go of the managers of earlier tests, which may ask the sources of this one.
    /// </summary>
    [Before(Test)]
    public void CollectUnusedManagers() => UnusedManagers.Collect();

    [Test]
    public void CatalogMode_When_EveryCatalogIsCompiled_Then_ItIsCompiled()
    {
        var assembly = new FakeAssembly("en", "Catalogs/da.mo");
        using var registration = LocalizationManager.RegisterCatalogs(CreateDomain(), new EmbeddedCatalogSource(assembly));
        using var custom = LocalizationManager.RegisterCatalogs(CreateDomain(), new DictionaryCatalogSource().Add("da", "Open", "Åbn"));

        new LocalizationManager(Cultures.Danish).CatalogMode.Should().Be(CatalogMode.Compiled);
        GC.KeepAlive(assembly);
    }

    [Test]
    [Arguments("Catalogs/da.po")]
    [Arguments("Locales/fr_CA/App.po")]
    [Arguments("Locales/da/LC_MESSAGES/App.po")]
    public void CatalogMode_When_OneAssemblyOfTheSolutionEmbedsPoFiles_Then_ItIsPoUntilItIsRemoved(string path)
    {
        var domain = path.Contains("App", StringComparison.Ordinal) ? "App" : CreateDomain();
        var compiled = new FakeAssembly("en", "Catalogs/da.mo");
        var embedding = new FakeAssembly("en", path, "Catalogs/de.mo");
        using var first = LocalizationManager.RegisterCatalogs(CreateDomain(), new EmbeddedCatalogSource(compiled));
        var manager = new LocalizationManager(Cultures.Danish);
        var changes = Listen(manager);
        manager.CatalogMode.Should().Be(CatalogMode.Compiled);

        var second = LocalizationManager.RegisterCatalogs(domain, new EmbeddedCatalogSource(embedding));

        manager.CatalogMode.Should().Be(CatalogMode.Po);
        changes.Should().Equal((CatalogMode.Po, Environment.CurrentManagedThreadId));

        second.Dispose();
        manager.CatalogMode.Should().Be(CatalogMode.Compiled);
        changes.Should().Equal((CatalogMode.Po, Environment.CurrentManagedThreadId), (CatalogMode.Compiled, Environment.CurrentManagedThreadId));
        GC.KeepAlive(compiled);
        GC.KeepAlive(embedding);
    }

    [Test]
    public void CatalogMode_When_ThePoFilesAreFollowed_Then_ItIsLivePoWithoutALookupAWatcherOrAFileRead()
    {
        using var folder = CreateFolder();
        var environment = new ManualEnvironment();
        using var failures = new FailureRecorder(LiveDomain);
        folder.Write(DanishFile, "broken");
        using var registration = LocalizationManager.RegisterCatalogs(LiveDomain, folder.CreateSource(environment));

        new LocalizationManager(Cultures.Danish).CatalogMode.Should().Be(CatalogMode.LivePo);

        environment.Watchers.Should().BeEmpty();
        environment.Delay.Should().BeNull();
        failures.Failures.Should().BeEmpty();
    }

    [Test]
    public void CatalogMode_When_ThePoFilesAreNotOnThisMachine_Then_ItIsPo()
    {
        using var folder = new LiveFolder();
        folder.Locate("missing/Live/da/Live.po", DanishFile);
        using var registration = LocalizationManager.RegisterCatalogs(LiveDomain, folder.CreateSource(new ManualEnvironment()));

        new LocalizationManager(Cultures.Danish).CatalogMode.Should().Be(CatalogMode.Po);
    }

    [Test]
    public void CatalogMode_When_LiveCatalogsAreSwitchedOff_Then_ItIsPo()
    {
        const string SwitchName = "Sundew.GetText.LiveCatalogs";
        using var folder = CreateFolder();
        AppContext.SetSwitch(SwitchName, false);
        try
        {
            using var registration = LocalizationManager.RegisterCatalogs(LiveDomain, folder.CreateSource(new ManualEnvironment()));

            new LocalizationManager(Cultures.Danish).CatalogMode.Should().Be(CatalogMode.Po);
        }
        finally
        {
            AppContext.SetSwitch(SwitchName, true);
        }
    }

    [Test]
    public void CatalogMode_When_ThePlatformCannotWatchFiles_Then_ItIsPo()
    {
        using var folder = CreateFolder();
        var environment = new ManualEnvironment { IsWatchingPromised = false, IsWatchingUnsupported = true };
        using var registration = LocalizationManager.RegisterCatalogs(LiveDomain, folder.CreateSource(environment));
        var manager = new LocalizationManager(Cultures.Danish);
        var changes = Listen(manager);

        manager.CatalogMode.Should().Be(CatalogMode.Po);
        manager.GetString(LiveDomain, "Open").Should().Be("Åbn");

        environment.Delay.Should().BeNull("nothing changed");
        changes.Should().BeEmpty();
    }

    [Test]
    public void CatalogMode_When_TheFolderCannotBeWatchedAfterAll_Then_ItChangesToPoOutsideTheLookup()
    {
        using var folder = CreateFolder();
        var environment = new ManualEnvironment { IsWatchingUnsupported = true };
        using var registration = LocalizationManager.RegisterCatalogs(LiveDomain, folder.CreateSource(environment));
        var manager = new LocalizationManager(Cultures.Danish);
        var changes = Listen(manager);
        manager.CatalogMode.Should().Be(CatalogMode.LivePo);

        manager.GetString(LiveDomain, "Open").Should().Be("Åbn");
        changes.Should().BeEmpty();
        environment.RunTimer().Should().BeTrue();

        changes.Should().Equal((CatalogMode.Po, Environment.CurrentManagedThreadId));
        manager.CatalogMode.Should().Be(CatalogMode.Po);
        environment.Delay.Should().BeNull();
    }

    [Test]
    public void CatalogMode_When_TheWatchedFolderIsGoneForGood_Then_ItIsPoAfterTheLastTryAndLivePoOnceItIsBack()
    {
        using var folder = CreateFolder();
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(LiveDomain, folder.CreateSource(environment));
        var manager = new LocalizationManager(Cultures.Danish);
        manager.GetString(LiveDomain, "Open").Should().Be("Åbn");
        var changes = Listen(manager);
        manager.CatalogMode.Should().Be(CatalogMode.LivePo);

        Directory.Delete(folder.GetPath("Live"), true);
        environment.Watchers[0].Failed();
        environment.RunTimer().Should().BeTrue();
        changes.Should().BeEmpty("the folder may come back");
        while (environment.RunTimer())
        {
            // Until it gives up.
        }

        changes.Should().Equal((CatalogMode.Po, Environment.CurrentManagedThreadId));
        folder.Write(DanishFile, LiveFolder.Po("Åbn"));
        manager.GetString(LiveDomain, "Open").Should().Be("Åbn (embedded)");
        manager.Culture = Cultures.Japanese;
        manager.GetString(LiveDomain, "Open").Should().Be("Open");
        environment.RunTimer().Should().BeTrue("the lookup of another culture watched the folder again");
        manager.CatalogMode.Should().Be(CatalogMode.LivePo);
        changes.Should().HaveCount(2);
    }

    [Test]
    public void CatalogMode_When_ALowerModeIsAddedOrRemoved_Then_NothingIsRaised()
    {
        using var folder = CreateFolder();
        using var live = LocalizationManager.RegisterCatalogs(LiveDomain, folder.CreateSource(new ManualEnvironment()));
        var assembly = new FakeAssembly("en", "Catalogs/da.po");
        var manager = new LocalizationManager(Cultures.Danish);
        var changes = Listen(manager);
        manager.CatalogMode.Should().Be(CatalogMode.LivePo);

        LocalizationManager.RegisterCatalogs(CreateDomain(), new EmbeddedCatalogSource(assembly)).Dispose();

        changes.Should().BeEmpty();
        manager.CatalogMode.Should().Be(CatalogMode.LivePo);
        GC.KeepAlive(assembly);
    }

    [Test]
    public void CatalogMode_When_ItWasNotReadBefore_Then_NothingIsRaised()
    {
        var assembly = new FakeAssembly("en", "Catalogs/da.po");
        var manager = new LocalizationManager(Cultures.Danish);
        var changes = Listen(manager);

        using var registration = LocalizationManager.RegisterCatalogs(CreateDomain(), new EmbeddedCatalogSource(assembly));

        changes.Should().BeEmpty();
        manager.CatalogMode.Should().Be(CatalogMode.Po);
        GC.KeepAlive(assembly);
    }

    [Test]
    public void CatalogMode_When_AManagerHasOverrides_Then_TheyCountForItAlone()
    {
        using var folder = CreateFolder();
        var assembly = new FakeAssembly("en", "Catalogs/da.po");
        var domain = CreateDomain();
        var preview = new LocalizationManager(Cultures.Danish, new Dictionary<string, ICatalogSource> { [domain] = new EmbeddedCatalogSource(assembly) });
        var live = new LocalizationManager(Cultures.Danish, new Dictionary<string, ICatalogSource> { [LiveDomain] = folder.CreateSource(new ManualEnvironment()) });

        preview.CatalogMode.Should().Be(CatalogMode.Po);
        live.CatalogMode.Should().Be(CatalogMode.Po, "the files of an override are read once and not followed");
        new LocalizationManager(Cultures.Danish).CatalogMode.Should().Be(CatalogMode.Compiled);
        GC.KeepAlive(assembly);
    }

    [Test]
    public void CatalogMode_When_AFolderIsRegistered_Then_ItIsPoOnlyWithAPoOfTheDomain()
    {
        using var folder = new LiveFolder();
        folder.Write("de/App.mo", "not read");
        folder.Write("da/Other.po", LiveFolder.Po("Åbn"));
        var manager = new LocalizationManager(Cultures.Danish);
        using (LocalizationManager.RegisterCatalogs("App", new FolderCatalogSource(folder.Path)))
        {
            manager.CatalogMode.Should().Be(CatalogMode.Compiled);
        }

        using (LocalizationManager.RegisterCatalogs("Other", new FolderCatalogSource(folder.Path)))
        {
            manager.CatalogMode.Should().Be(CatalogMode.Po);
        }

        using (LocalizationManager.RegisterCatalogs("App", new FolderCatalogSource(folder.GetPath("missing"))))
        {
            manager.CatalogMode.Should().Be(CatalogMode.Compiled);
        }
    }

    [Test]
    public void PropertyChanged_When_ASubscriberThrows_Then_TheOthersAreCalledAndTheRegistrationDoesNotThrow()
    {
        var assembly = new FakeAssembly("en", "Catalogs/da.po");
        var manager = new LocalizationManager(Cultures.Danish);
        manager.CatalogMode.Should().Be(CatalogMode.Compiled);
        manager.PropertyChanged += (_, _) => throw new InvalidOperationException("indicator");
        var changes = Listen(manager);
        IDisposable? registration = null;

        var act = () => registration = LocalizationManager.RegisterCatalogs(CreateDomain(), new EmbeddedCatalogSource(assembly));

        act.Should().NotThrow();
        changes.Should().ContainSingle();
        registration!.Dispose();
        GC.KeepAlive(assembly);
    }

    [Test]
    public void PropertyChanged_When_ALiveTextRegistersCatalogsWhileItComputes_Then_ItIsRaisedOutsideTheLockOfTheText()
    {
        // As a module initializer does that runs because of a lookup.
        var assembly = new FakeAssembly("en", "Catalogs/da.po");
        IDisposable? late = null;
        var domain = CreateDomain();
        using var registration = LocalizationManager.RegisterCatalogs(domain, new RegisteringSource(() => late ??= LocalizationManager.RegisterCatalogs(CreateDomain(), new EmbeddedCatalogSource(assembly))));
        var manager = new LocalizationManager(Cultures.Danish);
        manager.CatalogMode.Should().Be(CatalogMode.Compiled);
        var text = manager.Text(domain, "Open");
        var isReadByOtherThread = false;
        manager.PropertyChanged += (_, _) => isReadByOtherThread = Task.Run(() => text.Text).Wait(TimeSpan.FromSeconds(10));

        text.Text.Should().Be("Open");

        isReadByOtherThread.Should().BeTrue();
        late!.Dispose();
        GC.KeepAlive(assembly);
    }

    [Test]
    public async Task PropertyChanged_When_APluginIsUnloaded_Then_ItsCatalogsAreRemovedAndUnloadDoesNotRaiseIt()
    {
        using var folder = CreateFolder();
        var compiledDomain = CreateDomain();
        var manager = new LocalizationManager(Cultures.Danish);
        manager.CatalogMode.Should().Be(CatalogMode.Compiled);
        var raised = new TaskCompletionSource<(CatalogMode Mode, bool IsRaisedByUnload)>(TaskCreationOptions.RunContinuationsAsynchronously);

        var context = RegisterPlugin(folder, compiledDomain);
        manager.CatalogMode.Should().Be(CatalogMode.LivePo);
        manager.GetAvailableCultures(compiledDomain).Should().NotBeEmpty();

        // The thread of the test is free again while the test waits, so the change may be raised on it then, but not by Unload.
        var unloadingThread = Environment.CurrentManagedThreadId;
        manager.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LocalizationManager.CatalogMode))
            {
                raised.TrySetResult((manager.CatalogMode, Environment.CurrentManagedThreadId == Volatile.Read(ref unloadingThread)));
            }
        };
        context.Unload();
        Volatile.Write(ref unloadingThread, 0);

        // The values are right at once.
        manager.CatalogMode.Should().Be(CatalogMode.Compiled);
        manager.GetAvailableCultures(compiledDomain).Should().BeEmpty();
        new LocalizationManager(Cultures.Danish).CatalogMode.Should().Be(CatalogMode.Compiled);
        var change = await raised.Task.WaitAsync(TimeSpan.FromSeconds(20));
        change.Mode.Should().Be(CatalogMode.Compiled);
        change.IsRaisedByUnload.Should().BeFalse();
    }

    [Test]
    public async Task CatalogMode_When_ThreadsRegisterAndRemoveCatalogs_Then_TheLastAnnouncedValueIsTheCurrentOne()
    {
        var assembly = new FakeAssembly("en", "Catalogs/da.po", "Catalogs/sw.po");
        for (var round = 0; round < 200; round++)
        {
            var manager = new LocalizationManager(Cultures.Danish);
            var shownMode = CatalogMode.Compiled;
            IReadOnlyList<System.Globalization.CultureInfo>? shownCultures = null;
            manager.PropertyChanged += (_, e) =>
            {
                lock (assembly)
                {
                    if (e.PropertyName == nameof(LocalizationManager.CatalogMode))
                    {
                        shownMode = manager.CatalogMode;
                    }
                    else
                    {
                        shownCultures = manager.AvailableCultures;
                    }
                }
            };
            using var barrier = new Barrier(3);
            var remaining = round % 2 == 0;
            var kept = new List<IDisposable>();
            var registering = Task.Run(() =>
            {
                barrier.SignalAndWait();
                for (var i = 0; i < 5; i++)
                {
                    LocalizationManager.RegisterCatalogs(CreateDomain(), new EmbeddedCatalogSource(assembly)).Dispose();
                }

                if (remaining)
                {
                    kept.Add(LocalizationManager.RegisterCatalogs(CreateDomain(), new EmbeddedCatalogSource(assembly)));
                }
            });
            var alsoRegistering = Task.Run(() =>
            {
                barrier.SignalAndWait();
                for (var i = 0; i < 5; i++)
                {
                    LocalizationManager.RegisterCatalogs(CreateDomain(), new EmbeddedCatalogSource(assembly)).Dispose();
                }
            });
            barrier.SignalAndWait();
            lock (assembly)
            {
                shownMode = manager.CatalogMode;
                shownCultures = manager.AvailableCultures;
            }

            await Task.WhenAll(registering, alsoRegistering);

            shownMode.Should().Be(manager.CatalogMode).And.Be(remaining ? CatalogMode.Po : CatalogMode.Compiled);
            shownCultures.Should().Equal(manager.AvailableCultures);
            manager.AvailableCultures.Should().Match(x => System.Linq.Enumerable.Any(x, y => y.Name == "sw") == remaining);
            kept.ForEach(x => x.Dispose());
        }

        GC.KeepAlive(assembly);
    }

    private static List<(CatalogMode Mode, int Thread)> Listen(LocalizationManager manager)
    {
        var changes = new List<(CatalogMode, int)>();
        manager.PropertyChanged += (sender, e) =>
        {
            if (e.PropertyName == nameof(LocalizationManager.CatalogMode))
            {
                changes.Add((((LocalizationManager)sender!).CatalogMode, Environment.CurrentManagedThreadId));
            }
        };
        return changes;
    }

    private static LiveFolder CreateFolder()
    {
        var folder = new LiveFolder().Locate(DanishFile);
        folder.Write(DanishFile, LiveFolder.Po("Åbn"));
        return folder;
    }

    /// <summary>
    /// Registers a plugin as its module initializer does, which keeps no token.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static AssemblyLoadContext RegisterPlugin(LiveFolder folder, string compiledDomain)
    {
        var context = new AssemblyLoadContext("plugin", true);
        var assembly = context.LoadFromAssemblyPath(typeof(Sundew.GetText.Development.SampleLibrary.FileDialog).Assembly.Location);
        LocalizationManager.RegisterCatalogs(LiveDomain, new EmbeddedCatalogSource(assembly, folder.OpenLocations, new ManualEnvironment()));
        LocalizationManager.RegisterCatalogs(compiledDomain, new EmbeddedCatalogSource(assembly));
        return context;
    }

    private static string CreateDomain()
    {
        return "Test." + Guid.NewGuid().ToString("N");
    }

    /// <summary>
    /// A source without catalogs that does something when it is asked for one.
    /// </summary>
    private sealed class RegisteringSource : ICatalogSource
    {
        private readonly Action register;

        public RegisteringSource(Action register)
        {
            this.register = register;
        }

        public Catalog? TryLoad(string domain, string cultureName)
        {
            this.register();
            return null;
        }

        public IReadOnlyCollection<string> GetCultureNames(string domain) => Array.Empty<string>();
    }
}
