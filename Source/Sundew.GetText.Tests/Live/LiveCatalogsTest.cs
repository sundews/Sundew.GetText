// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveCatalogsTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Live;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base.Notifications;
using Sundew.GetText.Internal;
using Sundew.GetText.Loaders;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Catalogs read from the .po files an assembly was built from, with changes and time under the control of the test. The assembly has the .po
/// of the domain Live embedded, which translates "Open" as "Åbn (embedded)".
/// </summary>
/// <remarks>
/// A change refreshes every manager, so the tests must not run alongside those that count notifications.
/// </remarks>
[NotInParallel("CatalogRefresh")]
public class LiveCatalogsTest
{
    private const string Domain = "Live";
    private const string DanishFile = "Live/da/Live.po";

    // The assembly has no catalog for it, not even for a single language.
    private static readonly CultureInfo BelgianDutch = CultureInfo.GetCultureInfo("nl-BE");

    /// <summary>
    /// Lets go of the managers of earlier tests, which may ask the sources of this one.
    /// </summary>
    [Before(Test)]
    public void CollectUnusedManagers() => UnusedManagers.Collect();

    [Test]
    public void GetString_When_ThePoOfTheBuildExists_Then_ItIsReadInsteadOfTheEmbeddedOne()
    {
        using var folder = CreateFolder("Åbn (source)");
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(new ManualEnvironment()));

        new LocalizationManager(Cultures.Danish).GetString(Domain, "Open").Should().Be("Åbn (source)");
    }

    [Test]
    public void GetString_When_ThePoOfTheBuildIsNotOnThisMachine_Then_TheEmbeddedOneIsUsedSilently()
    {
        using var folder = new LiveFolder();
        folder.Locate("missing/Live/da/Live.po", DanishFile);
        var environment = new ManualEnvironment();
        using var trace = new TraceRecorder(folder.Path);
        using var failures = new FailureRecorder(Domain);
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));

        new LocalizationManager(Cultures.Danish).GetString(Domain, "Open").Should().Be("Åbn (embedded)");

        environment.Watchers.Should().BeEmpty();
        failures.Failures.Should().BeEmpty();
        trace.Messages.Should().BeEmpty();
    }

    [Test]
    public void GetString_When_TheSwitchIsOff_Then_TheEmbeddedOneIsUsed()
    {
        const string SwitchName = "Sundew.GetText.LiveCatalogs";
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        var source = folder.CreateSource(environment);
        AppContext.SetSwitch(SwitchName, false);
        try
        {
            using var registration = LocalizationManager.RegisterCatalogs(Domain, source);

            new LocalizationManager(Cultures.Danish).GetString(Domain, "Open").Should().Be("Åbn (embedded)");
            source.TryLoad(Domain, "da")!.GetString("Open").Should().Be("Åbn (embedded)");
        }
        finally
        {
            AppContext.SetSwitch(SwitchName, true);
        }

        environment.Watchers.Should().BeEmpty();
    }

    [Test]
    public void Watch_When_TheDomainIsFirstLookedUp_Then_ItsFolderIsWatchedOnce()
    {
        using var folder = CreateFolder("Åbn");
        folder.Locate("Other/da/Other.po").Write("Other/da/Other.po", LiveFolder.Po("x"));
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        environment.Watchers.Should().BeEmpty();

        new LocalizationManager(BelgianDutch).GetString(Domain, "Open");
        new LocalizationManager(Cultures.Danish).GetString(Domain, "Open");

        var watcher = environment.Watchers.Should().ContainSingle().Subject;
        watcher.Folder.Should().Be(folder.GetPath("Live"));
        watcher.IncludesSubfolders.Should().BeTrue();
    }

    [Test]
    public void Text_When_ThePoWritesAFormat_Then_ItWinsAndASavedOneReplacesIt()
    {
        static string Po(string format) => LiveFolder.Po("Åbn") + "\n#, python-brace-format\nmsgid \"{price} each\"\nmsgstr \"{price" + format + "} stk.\"\n";
        using var folder = new LiveFolder().Locate(DanishFile);
        folder.Write(DanishFile, Po(":N0"));
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var price = 1234.6;
        var text = new LocalizationManager(Cultures.Danish).Text(Domain, $"{price:N2} each");
        var values = new List<string>();
        using var subscription = text.Subscribe(new DelegateObserver(values.Add));

        foreach (var format in new[] { ":N1", ":Q", string.Empty, ":" })
        {
            folder.Write(DanishFile, Po(format));
            environment.RaiseChanged();
            environment.RunTimer().Should().BeTrue();
            text.Text.Should().Be(values[^1]);
        }

        // :Q cannot be used, so it shows as the code's N2 does.
        values.Distinct().Should().Equal("1.235 stk.", "1.234,6 stk.", "1.234,60 stk.", "1234,6 stk.");
    }

    [Test]
    public void Text_When_ThePoIsSaved_Then_TheLiveTextIsRefreshedOnceTheFileHasSettled()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var text = new LocalizationManager(Cultures.Danish).Text(Domain, "Open");
        var values = new List<string>();
        using var subscription = text.Subscribe(new DelegateObserver(values.Add));

        folder.Write(DanishFile, LiveFolder.Po("Luk op"));
        environment.RaiseChanged();
        environment.RaiseChanged();
        text.Text.Should().Be("Åbn");
        environment.Delay.Should().Be(LiveCatalogs.SettleTime);
        environment.RunTimer().Should().BeTrue();

        text.Text.Should().Be("Luk op");
        values.Should().Equal("Åbn", "Luk op");
        environment.Delay.Should().BeNull();
    }

    [Test]
    public void Check_When_TheContentIsTheSame_Then_NothingIsRefreshed()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        new LocalizationManager(Cultures.Danish).GetString(Domain, "Open");
        var changes = 0;
        var manager = new LocalizationManager(Cultures.Danish);
        var owner = new Owner();
        manager.LocalizationInvalidated.Subscribe(
            (_, _, _) =>
            {
                changes++;
                return default;
            },
            owner);

        environment.Change();

        changes.Should().Be(0);
        folder.Write(DanishFile, LiveFolder.Po("Luk op"));
        environment.Change();
        changes.Should().Be(1);
        GC.KeepAlive(owner);
    }

    [Test]
    public void Check_When_ThePoIsBroken_Then_TheLastTextsAreKeptAndItIsReportedOnceAndItRecovers()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        var source = folder.CreateSource(environment);
        using var failures = new FailureRecorder(Domain);
        using var registration = LocalizationManager.RegisterCatalogs(Domain, source);
        var text = new LocalizationManager(Cultures.Danish).Text(Domain, "Open");
        text.Text.Should().Be("Åbn");

        folder.Write(DanishFile, "msgid \"Open\"\nmsgstr \"Luk");
        environment.Change();
        environment.Change();

        text.Text.Should().Be("Åbn");
        var failure = failures.Failures.Should().ContainSingle().Subject;
        failure.CultureName.Should().Be("da");
        failure.Source.Should().BeSameAs(source);
        failure.Exception.Should().BeOfType<CatalogLoadingException>().Which.Message.Should().StartWith(folder.GetPath(DanishFile) + "(2): ");

        folder.Write(DanishFile, LiveFolder.Po("Luk op"));
        environment.Change();

        text.Text.Should().Be("Luk op");
        failures.Failures.Should().ContainSingle();
    }

    [Test]
    public void GetString_When_ThePoIsBrokenFromTheStart_Then_TheEmbeddedOneIsUsedUntilItIsMended()
    {
        using var folder = CreateFolder("Åbn");
        folder.Write(DanishFile, "msgid");
        var environment = new ManualEnvironment();
        using var failures = new FailureRecorder(Domain);
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var manager = new LocalizationManager(Cultures.Danish);

        manager.GetString(Domain, "Open").Should().Be("Åbn (embedded)");
        failures.Failures.Should().ContainSingle();

        folder.Write(DanishFile, LiveFolder.Po("Åbn (mended)"));
        environment.Change();
        manager.GetString(Domain, "Open").Should().Be("Åbn (mended)");
    }

    [Test]
    public void Check_When_ThePoIsLockedOrEmptyForAWhile_Then_ItIsTriedAgain()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        using var failures = new FailureRecorder(Domain);
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var manager = new LocalizationManager(Cultures.Danish);
        manager.GetString(Domain, "Open").Should().Be("Åbn");

        environment.IsLocked = true;
        environment.Change();
        environment.Delay.Should().Be(LiveCatalogs.RetryTime);
        environment.RunTimer();
        environment.IsLocked = false;
        folder.Write(DanishFile, string.Empty);
        environment.RunTimer().Should().BeTrue();
        manager.GetString(Domain, "Open").Should().Be("Åbn");
        folder.Write(DanishFile, LiveFolder.Po("Luk op"));
        environment.RunTimer().Should().BeTrue();

        manager.GetString(Domain, "Open").Should().Be("Luk op");
        environment.Delay.Should().BeNull();
        failures.Failures.Should().BeEmpty();
    }

    [Test]
    public void Check_When_ThePoStaysLocked_Then_ItIsReportedAndReadAfterTheNextChange()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        using var failures = new FailureRecorder(Domain);
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var manager = new LocalizationManager(Cultures.Danish);
        manager.GetString(Domain, "Open").Should().Be("Åbn");

        environment.IsLocked = true;
        environment.RaiseChanged();
        var tries = 0;
        while (environment.RunTimer())
        {
            tries++;
        }

        tries.Should().Be(LiveCatalogs.MaximumRetries + 1);
        failures.Failures.Should().ContainSingle().Which.Exception.Should().BeOfType<IOException>();
        manager.GetString(Domain, "Open").Should().Be("Åbn");

        environment.IsLocked = false;
        folder.Write(DanishFile, LiveFolder.Po("Luk op"));
        environment.Change();
        manager.GetString(Domain, "Open").Should().Be("Luk op");
    }

    [Test]
    public void Text_When_ThePoIsLockedAtTheFirstLookup_Then_TheEmbeddedOneIsUsedUntilItIsRead()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment { IsLocked = true };
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var text = new LocalizationManager(Cultures.Danish).Text(Domain, "Open");
        text.Text.Should().Be("Åbn (embedded)");

        environment.IsLocked = false;
        environment.RunTimer().Should().BeTrue();

        text.Text.Should().Be("Åbn");
    }

    [Test]
    [Arguments(DanishFile, null, "Live/nl/Live.po", true)]
    [Arguments(DanishFile, null, "Live/nl/LC_MESSAGES/Live.po", true)]
    [Arguments("Catalogs/da.po", null, "Catalogs/nl.po", false)]
    [Arguments("da.po", null, "nl.po", false)]
    [Arguments("Shared/da/LC_MESSAGES/Live.po", "Locales/da/LC_MESSAGES/Live.po", "Shared/nl/LC_MESSAGES/Live.po", true)]
    [Arguments("Catalogs", "Catalogs/", "Catalogs/nl.po", true)]
    [Arguments("Catalogs", "", "Catalogs/nl/Live.po", true)]
    public void Check_When_ALanguageIsAdded_Then_ItIsFound(string location, string? catalogPath, string added, bool includesSubfolders)
    {
        using var folder = new LiveFolder();
        folder.Locate(location, catalogPath);
        folder.Write(location.EndsWith(".po", StringComparison.Ordinal) ? location : location + "/Live.pot", LiveFolder.Po("Åbn"));
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var text = new LocalizationManager(BelgianDutch).Text(Domain, "Open");
        text.Text.Should().Be("Open");

        folder.Write(added, LiveFolder.Po("Openen"));
        environment.Change();

        text.Text.Should().Be("Openen");
        environment.Watchers.Should().ContainSingle().Which.IncludesSubfolders.Should().Be(includesSubfolders);
    }

    [Test]
    public void GetString_When_ALanguageIsAddedBeforeItIsLookedUp_Then_ItIsFound()
    {
        using var folder = CreateFolder("Åbn");
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(new ManualEnvironment()));
        var manager = new LocalizationManager(Cultures.Danish);
        manager.GetString(Domain, "Open");
        folder.Write("Live/nl/Live.po", LiveFolder.Po("Openen"));

        manager.Culture = BelgianDutch;

        manager.GetString(Domain, "Open").Should().Be("Openen");
    }

    [Test]
    public void Check_When_AFileWithALinkOfAnotherNameIsSaved_Then_ItIsReadAndItsNeighboursAreNotTakenForLanguages()
    {
        using var folder = new LiveFolder();
        folder.Locate("Shared/Live.Danish.po", DanishFile).Write("Shared/Live.Danish.po", LiveFolder.Po("Åbn"));
        folder.Write("Shared/nl.po", LiveFolder.Po("Openen"));
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var danish = new LocalizationManager(Cultures.Danish).Text(Domain, "Open");
        danish.Text.Should().Be("Åbn");

        folder.Write("Shared/Live.Danish.po", LiveFolder.Po("Luk op"));
        environment.Change();

        danish.Text.Should().Be("Luk op");
        new LocalizationManager(BelgianDutch).GetString(Domain, "Open").Should().Be("Open");
        environment.Watchers.Should().ContainSingle().Which.Folder.Should().Be(folder.GetPath("Shared"));
    }

    [Test]
    public void Check_When_ThePoIsDeleted_Then_TheEmbeddedOneIsUsed()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        using var failures = new FailureRecorder(Domain);
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var text = new LocalizationManager(Cultures.Danish).Text(Domain, "Open");
        text.Text.Should().Be("Åbn");

        File.Delete(folder.GetPath(DanishFile));
        environment.Change();

        text.Text.Should().Be("Åbn (embedded)");
        failures.Failures.Should().BeEmpty();
    }

    [Test]
    public void GetString_When_TheFolderCannotBeWatched_Then_ThePoIsReadAndNothingIsThrown()
    {
        using var folder = CreateFolder("Åbn");
        using var trace = new TraceRecorder(folder.GetPath("Live"));
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(new ManualEnvironment { IsWatchingUnsupported = true }));
        var manager = new LocalizationManager(Cultures.Danish);

        manager.GetString(Domain, "Open").Should().Be("Åbn");
        manager.Culture = BelgianDutch;
        manager.GetString(Domain, "Open").Should().Be("Open");

        trace.Messages.Should().ContainSingle().Which.Should().Contain("cannot be watched");
    }

    [Test]
    public void Watch_When_AWatcherFails_Then_TheFilesAreReadAgainAndAnotherWatcherIsStarted()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var text = new LocalizationManager(Cultures.Danish).Text(Domain, "Open");
        text.Text.Should().Be("Åbn");

        folder.Write(DanishFile, LiveFolder.Po("Luk op"));
        environment.Watchers[0].Failed();
        environment.RunTimer();

        text.Text.Should().Be("Luk op");
        environment.Watchers.Should().HaveCount(2);
        environment.ActiveWatchers.Should().ContainSingle();
    }

    [Test]
    public void Watch_When_TheFolderIsReplaced_Then_ItIsWatchedAgainWhenItIsBack()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var text = new LocalizationManager(Cultures.Danish).Text(Domain, "Open");
        text.Text.Should().Be("Åbn");

        Directory.Delete(folder.GetPath("Live"), true);
        environment.Watchers[0].Failed();
        environment.RunTimer();
        environment.Delay.Should().Be(LiveCatalogs.RetryTime);
        text.Text.Should().Be("Åbn (embedded)");
        folder.Write(DanishFile, LiveFolder.Po("Åbn (back)"));
        environment.RunTimer();

        text.Text.Should().Be("Åbn (back)");
        environment.ActiveWatchers.Should().ContainSingle();
        environment.Delay.Should().BeNull();
    }

    [Test]
    public void Watch_When_AnotherFolderTakesThePlaceOfTheWatchedOne_Then_ItIsWatchedInstead()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var text = new LocalizationManager(Cultures.Danish).Text(Domain, "Open");
        text.Text.Should().Be("Åbn");
        environment.ActiveParentWatcher.Folder.Should().Be(folder.GetPath("Live"));

        // The watcher of the folder says nothing: it follows Live.bak.
        Directory.Move(folder.GetPath("Live"), folder.GetPath("Live.bak"));
        folder.Write(DanishFile, LiveFolder.Po("Luk op"));
        environment.ActiveParentWatcher.Changed();
        environment.Watchers[0].IsDisposed.Should().BeTrue();
        environment.RunTimer().Should().BeTrue();

        text.Text.Should().Be("Luk op");
        environment.Watchers.Should().HaveCount(2);
        environment.ActiveWatchers.Should().ContainSingle();
        environment.Delay.Should().BeNull();
    }

    [Test]
    public void Watch_When_TheFolderAndTheOneAboveComeBackLate_Then_TheyAreFollowedAgain()
    {
        using var folder = new LiveFolder().Locate("Texts/Live/da/Live.po", DanishFile);
        folder.Write("Texts/Live/da/Live.po", LiveFolder.Po("Åbn"));
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var text = new LocalizationManager(Cultures.Danish).Text(Domain, "Open");
        text.Text.Should().Be("Åbn");

        Directory.Delete(folder.GetPath("Texts"), true);
        environment.ActiveParentWatcher.Changed();
        while (environment.RunTimer())
        {
            // Until it gives up.
        }

        text.Text.Should().Be("Åbn (embedded)");
        environment.ActiveWatchers.Should().BeEmpty();
        environment.ActiveParentWatcher.Folder.Should().Be(folder.GetPath("Texts"), "the nearest folder that exists is watched");
        folder.Write("Texts/Live/da/Live.po", LiveFolder.Po("Åbn (back)"));
        environment.ActiveParentWatcher.Changed();
        environment.RunTimer().Should().BeTrue();

        text.Text.Should().Be("Åbn (back)");
        environment.ActiveParentWatcher.Folder.Should().Be(folder.GetPath("Texts/Live"));
        environment.ActiveWatchers.Should().ContainSingle();
        environment.Delay.Should().BeNull();
    }

    [Test]
    public void Watch_When_TheFolderIsGoneAtTheFirstLookup_Then_ItIsWatchedOnceItIsBack()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var manager = new LocalizationManager(Cultures.Danish);
        manager.CatalogMode.Should().Be(CatalogMode.LivePo);
        Directory.Delete(folder.GetPath("Live"), true);
        var text = manager.Text(Domain, "Open");

        text.Text.Should().Be("Åbn (embedded)");
        environment.Delay.Should().Be(LiveCatalogs.RetryTime);
        while (environment.RunTimer())
        {
            // Until it gives up.
        }

        manager.CatalogMode.Should().Be(CatalogMode.Po);
        folder.Write(DanishFile, LiveFolder.Po("Åbn (back)"));
        environment.ActiveParentWatcher.Changed();
        environment.RunTimer().Should().BeTrue();

        text.Text.Should().Be("Åbn (back)");
        manager.CatalogMode.Should().Be(CatalogMode.LivePo);
    }

    [Test]
    public void Watch_When_TheWatcherFailsWhileItStarts_Then_TheFolderIsNotFollowedAndNotTriedAgain()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment { IsFailingAtStart = true };
        using var trace = new TraceRecorder(folder.GetPath("Live"));
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var manager = new LocalizationManager(Cultures.Danish);
        manager.CatalogMode.Should().Be(CatalogMode.LivePo);

        manager.GetString(Domain, "Open").Should().Be("Åbn");
        environment.RunTimer().Should().BeTrue("the mode is announced outside the lookup");

        manager.CatalogMode.Should().Be(CatalogMode.Po);
        trace.Messages.Should().ContainSingle().Which.Should().Contain("cannot be watched");
        environment.ActiveWatchers.Should().BeEmpty();
        environment.ParentWatchers.Should().OnlyContain(x => x.IsDisposed);
        environment.Delay.Should().BeNull();
    }

    [Test]
    public void Watch_When_EveryWatcherFailsAfterItStarted_Then_ItIsGivenUp()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        using var trace = new TraceRecorder(folder.GetPath("Live"));
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var manager = new LocalizationManager(Cultures.Danish);
        manager.GetString(Domain, "Open").Should().Be("Åbn");

        while (environment.ActiveWatchers.Count > 0)
        {
            environment.ActiveWatchers[0].Failed();
            environment.RunTimer().Should().BeTrue();
        }

        environment.Watchers.Should().HaveCount(LiveCatalogs.MaximumRetries + 1);
        manager.CatalogMode.Should().Be(CatalogMode.Po);
        trace.Messages.Should().ContainSingle().Which.Should().Contain("cannot be watched");
        environment.Delay.Should().BeNull();
    }

    [Test]
    public void Watch_When_TheFolderAboveCannotBeWatched_Then_TheFilesAreStillFollowed()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var text = new LocalizationManager(Cultures.Danish).Text(Domain, "Open");
        text.Text.Should().Be("Åbn");

        while (environment.ParentWatchers.Exists(x => !x.IsDisposed))
        {
            environment.ActiveParentWatcher.Failed();
            environment.RunTimer().Should().BeTrue();
        }

        environment.ParentWatchers.Should().HaveCount(LiveCatalogs.MaximumRetries + 1);
        folder.Write(DanishFile, LiveFolder.Po("Luk op"));
        environment.Change();
        text.Text.Should().Be("Luk op");
    }

    [Test]
    public void Dispose_When_TheRegistrationIsRemoved_Then_TheFolderIsNoLongerWatched()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var manager = new LocalizationManager(Cultures.Danish);
        manager.GetString(Domain, "Open").Should().Be("Åbn");
        var watcher = environment.Watchers.Should().ContainSingle().Subject;
        watcher.Changed();

        registration.Dispose();

        watcher.IsDisposed.Should().BeTrue();
        environment.ParentWatchers.Should().OnlyContain(x => x.IsDisposed);
        environment.Delay.Should().BeNull();
        environment.ParentWatchers[0].Changed();
        environment.ParentWatchers[0].Failed();
        watcher.Changed();
        watcher.Failed();
        environment.Delay.Should().BeNull();
        manager.GetString(Domain, "Open").Should().Be("Open");
    }

    [Test]
    public void Check_When_ASubscriberThrows_Then_NothingReachesTheTimerAndTheOtherTextsAreRefreshed()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var manager = new LocalizationManager(Cultures.Danish);
        var throwing = manager.Text(Domain, "Open");
        throwing.Text.Should().Be("Åbn");
        throwing.PropertyChanged += (_, _) => throw new InvalidOperationException("binding");
        var text = manager.Text(Domain, "Open");
        var values = new List<string>();
        using var subscription = text.Subscribe(new DelegateObserver(values.Add));
        folder.Write(DanishFile, LiveFolder.Po("Luk op"));

        var act = environment.Change;

        act.Should().NotThrow();
        values.Should().Equal("Åbn", "Luk op");
        GC.KeepAlive(throwing);
    }

    [Test]
    public void TryLoad_When_TheSourceIsAskedDirectlyOrAsAnOverride_Then_ThePoIsReadAndNotWatched()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        var source = folder.CreateSource(environment);

        source.TryLoad(Domain, "da")!.GetString("Open").Should().Be("Åbn");
        new LocalizationManager(Cultures.Danish, new Dictionary<string, ICatalogSource> { [Domain] = source }).GetString(Domain, "Open").Should().Be("Åbn");

        environment.Watchers.Should().BeEmpty();
        environment.Delay.Should().BeNull();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void GetString_When_ThePoOfAnOverrideIsBrokenAndTheSubscriberTranslates_Then_ItIsReportedOnce(bool isWrapped)
    {
        using var folder = CreateFolder("Åbn");
        folder.Write(DanishFile, "msgid \"Open\"\nmsgstr \"Luk");
        ICatalogSource source = folder.CreateSource(new ManualEnvironment());
        source = isWrapped ? new WrappingSource(source) : source;
        var manager = new LocalizationManager(Cultures.Danish, new Dictionary<string, ICatalogSource> { [Domain] = source });
        var seen = new List<string>();
        EventHandler<CatalogLoadFailed> onFailed = (_, e) =>
        {
            if (e.Domain == Domain && seen.Count < 10)
            {
                seen.Add(string.Empty);
                seen[^1] = manager.GetString(Domain, "Open");
            }
        };
        LocalizationManager.CatalogLoadFailed += onFailed;
        try
        {
            manager.GetString(Domain, "Open").Should().Be("Åbn (embedded)");
        }
        finally
        {
            LocalizationManager.CatalogLoadFailed -= onFailed;
        }

        seen.Should().Equal("Åbn (embedded)");
    }

    [Test]
    public void GetString_When_AnotherSourceIsRegisteredForTheDomain_Then_TheOrderStaysAfterAChange()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        using var newer = LocalizationManager.RegisterCatalogs(Domain, new DictionaryCatalogSource().Add("da", "Save", "Gem"));
        var manager = new LocalizationManager(Cultures.Danish);
        manager.GetString(Domain, "Save").Should().Be("Gem");
        folder.Write(DanishFile, LiveFolder.Po("Luk op") + "\nmsgid \"Save\"\nmsgstr \"Bevar\"\n");

        environment.Change();

        manager.GetString(Domain, "Open").Should().Be("Luk op");
        manager.GetString(Domain, "Save").Should().Be("Gem");
    }

    [Test]
    public void Text_When_ItWasCreatedOnAUiThread_Then_TheChangeIsDeliveredThere()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        using var ui = new SingleThreadSynchronizationContext();
        var threads = new List<int>();
        var text = ui.Run(
            () =>
            {
                var live = new LocalizationManager(Cultures.Danish).Text(Domain, "Open");
                live.PropertyChanged += (_, _) => threads.Add(Environment.CurrentManagedThreadId);
                return live;
            },
            "create");
        text.Text.Should().Be("Åbn");
        folder.Write(DanishFile, LiveFolder.Po("Luk op"));

        environment.Change();
        ui.Drain("deliver");

        threads.Should().Equal(ui.ManagedThreadId);
        text.Text.Should().Be("Luk op");
    }

    [Test]
    public async Task Check_When_TextsAreReadByOtherThreads_Then_TheyNeverGetTheMsgid()
    {
        using var folder = CreateFolder("Åbn 0");
        var environment = new ManualEnvironment();
        using var failures = new FailureRecorder(Domain);
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(environment));
        var manager = new LocalizationManager(Cultures.Danish);
        using var stop = new CancellationTokenSource();
        var wrong = 0;
        var readers = Enumerable.Range(0, 4).Select(_ => Task.Run(() =>
        {
            var text = manager.Text(Domain, "Open");
            while (!stop.IsCancellationRequested)
            {
                if (!text.Text.StartsWith("Åbn ", StringComparison.Ordinal) || !manager.GetString(Domain, "Open").StartsWith("Åbn ", StringComparison.Ordinal))
                {
                    Interlocked.Increment(ref wrong);
                }
            }
        })).ToArray();

        for (var i = 1; i <= 200; i++)
        {
            folder.Write(DanishFile, LiveFolder.Po("Åbn " + i));
            environment.Change();
            while (environment.RunTimer())
            {
                // A reader had the file open in between, so it was tried again.
            }

            manager.GetString(Domain, "Open").Should().Be("Åbn " + i);
        }

        await stop.CancelAsync();
        await Task.WhenAll(readers);
        wrong.Should().Be(0);
        failures.Failures.Should().BeEmpty();
    }

    [Test]
    public void Watch_When_TheFirstLookupIsInAScope_Then_TheWatcherDoesNotKeepItsManager()
    {
        using var folder = CreateFolder("Åbn");
        using var registration = LocalizationManager.RegisterCatalogs(Domain, folder.CreateSource(LiveCatalogEnvironment.Default));

        var manager = LookUpInScope();
        Collect(() => !manager.TryGetTarget(out _));

        manager.TryGetTarget(out _).Should().BeFalse();
    }

    [Test]
    public void Unload_When_ThePoFilesOfACollectibleAssemblyAreWatched_Then_WatchingStopsAndTheAssemblyIsCollected()
    {
        using var folder = CreateFolder("Åbn");
        var environment = new ManualEnvironment();

        var (assembly, registration) = LookUpInPlugin(folder, environment);
        environment.ActiveWatchers.Should().BeEmpty();
        environment.ParentWatchers.Should().OnlyContain(x => x.IsDisposed);
        Collect(() => !assembly.TryGetTarget(out _));

        assembly.TryGetTarget(out _).Should().BeFalse();
        registration.Dispose();
    }

    [Test]
    public void Read_When_LocationsAreOdd_Then_OnlyTheValidOnesAreKept()
    {
        var folder = Path.GetFullPath("folder");
        var text = "﻿" + folder + "|Catalogs/\r\n\r\nno separator\n|only/a/path.po\nrelative.po|relative.po\n" + folder + "a|b.po|Catalogs/da.po\n" + folder + "|\n";

        var locations = CatalogLocations.Read(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(text)));

        locations.Files.Select(x => (x.Key, x.Value)).Should().Equal(("Catalogs/da.po", folder + "a|b.po"));
        locations.Folders.Select(x => (x.Key, x.Value)).Should().Equal(("Catalogs/", folder), (string.Empty, folder));
    }

    private static LiveFolder CreateFolder(string translation)
    {
        var folder = new LiveFolder().Locate(DanishFile);
        folder.Write(DanishFile, LiveFolder.Po(translation));
        return folder;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<LocalizationManager> LookUpInScope()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        using (manager.Use())
        {
            LocalizationManager.Current.GetString(Domain, "Open").Should().Be("Åbn");
        }

        return new WeakReference<LocalizationManager>(manager);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference<System.Reflection.Assembly> Assembly, IDisposable Registration) LookUpInPlugin(LiveFolder folder, ManualEnvironment environment)
    {
        var context = new AssemblyLoadContext("plugin", true);
        var assembly = context.LoadFromAssemblyPath(typeof(Sundew.GetText.Development.SampleLibrary.FileDialog).Assembly.Location);
        var registration = LocalizationManager.RegisterCatalogs(Domain, new EmbeddedCatalogSource(assembly, folder.OpenLocations, environment));
        new LocalizationManager(Cultures.Danish).GetString(Domain, "Open").Should().Be("Åbn");
        environment.ActiveWatchers.Should().ContainSingle();
        context.Unload();
        return (new WeakReference<System.Reflection.Assembly>(assembly), registration);
    }

    private static void Collect(Func<bool> isCollected)
    {
        for (var i = 0; i < 20 && !isCollected(); i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }

    /// <summary>
    /// A source of an application that asks another one.
    /// </summary>
    private sealed class WrappingSource : ICatalogSource
    {
        private readonly ICatalogSource source;

        public WrappingSource(ICatalogSource source)
        {
            this.source = source;
        }

        public Catalog? TryLoad(string domain, string cultureName) => this.source.TryLoad(domain, cultureName);

        public IReadOnlyCollection<string> GetCultureNames(string domain) => this.source.GetCultureNames(domain);
    }

    private sealed class Owner : INotificationOwner
    {
        public Subscriptions TargetSubscriptions { get; } = new();
    }
}
