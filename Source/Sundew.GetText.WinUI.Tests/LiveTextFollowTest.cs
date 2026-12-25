// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveTextFollowTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Tests;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using AwesomeAssertions;
using Sundew.GetText.Internal;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Be lenient: a live text that reaches {sgt:Localize} (as the Value, as the Converter's result or as an argument) is shown as its text,
/// never looked up, and followed. The rules shared by WinUI, WPF and Avalonia, tested without a UI thread.
/// </summary>
public class LiveTextFollowTest
{
    private const string Domain = "LiveTextFollow";

    [Test]
    public void Translate_When_TheValueIsALiveText_Then_ItIsShownAsItsTextAndRecorded()
    {
        var manager = Danish();
        var signedIn = manager.Format(Domain, "Signed in as {0}");
        signedIn[0] = "alice";
        var shown = new LiveTextCollector();

        Request(string.Empty).Translate(manager, WithValue(signedIn), null, shown).Should().Be("Logget ind som alice");

        shown.Count.Should().Be(1);
        shown[0].Should().BeSameAs(signedIn);
        shown.ShownText(0).Should().Be("Logget ind som alice");
    }

    [Test]
    public void Translate_When_TheTextTakesALiveValueAsZero_Then_ItIsShownAsItsTextAndRecorded()
    {
        var manager = Danish();
        var signedIn = manager.Format(Domain, "Signed in as {0}");
        signedIn[0] = "alice";
        var shown = new LiveTextCollector();

        Request("Status: {0}").Translate(manager, WithValue(signedIn), null, shown).Should().Be("Status: Logget ind som alice");

        shown.Count.Should().Be(1);
        shown[0].Should().BeSameAs(signedIn);
    }

    [Test]
    public void Translate_When_TheConverterReturnsALiveText_Then_ItIsShownAsItsTextAndRecorded()
    {
        var manager = Danish();
        var progress = manager.Plural(Domain, "{0} file", "{0} files", 3);
        var shown = new LiveTextCollector();

        Request(string.Empty, new FakeConversion(_ => progress)).Translate(manager, WithValue(new object()), null, shown).Should().Be("3 filer");

        shown.Count.Should().Be(1);
        shown[0].Should().BeSameAs(progress);
        shown.ShownText(0).Should().Be("3 filer");
    }

    [Test]
    public void Translate_When_TheValueIsNotShown_Then_NothingIsRecorded()
    {
        var manager = Danish();
        var signedIn = manager.Format(Domain, "Signed in as {0}");
        var arguments = new object?[ArgumentInput.ArgumentCount];
        arguments[0] = "Carol";
        var shown = new LiveTextCollector();

        Request("Status: {0}").Translate(manager, new ArgumentInput(signedIn, true, arguments, null, false, Array.Empty<KeyValuePair<string, object?>>(), null), null, shown).Should().Be("Status: Carol");

        shown.Count.Should().Be(0);
    }

    [Test]
    public void Translate_When_AnArgumentIsALiveText_Then_ItIsShownAsItsTextAndRecorded()
    {
        var manager = Danish();
        var signedIn = manager.Format(Domain, "Signed in as {0}");
        signedIn[0] = "bob";
        var numbered = new object?[ArgumentInput.ArgumentCount];
        numbered[1] = signedIn;
        var shownNumbered = new LiveTextCollector();
        var shownNamed = new LiveTextCollector();
        var shownPlural = new LiveTextCollector();

        Request("{0} - {1}").Translate(manager, new ArgumentInput(null, false, numbered, null, false, Array.Empty<KeyValuePair<string, object?>>(), null), null, shownNumbered)
            .Should().Be(" - Logget ind som bob");
        Request("Status: {User}").Translate(manager, new ArgumentInput(null, false, new object?[ArgumentInput.ArgumentCount], null, false, new[] { new KeyValuePair<string, object?>("User", signedIn) }, null), null, shownNamed)
            .Should().Be("Status: Logget ind som bob");
        new LocalizationRequest(Domain, null, "{Count} file for {User}", "{Count} files for {User}", null)
            .Translate(manager, new ArgumentInput(null, false, new object?[ArgumentInput.ArgumentCount], 2, true, new[] { new KeyValuePair<string, object?>("User", signedIn) }, null), new ArgumentNameEntry(Array.Empty<string?>(), "Count"), shownPlural)
            .Should().Be("2 files for Logget ind som bob");

        shownNumbered.Count.Should().Be(1);
        shownNamed.Count.Should().Be(1);
        shownPlural.Count.Should().Be(1);
        shownPlural[0].Should().BeSameAs(signedIn);
    }

    [Test]
    public void Translate_When_TheSameLiveTextIsShownTwice_Then_ItIsRecordedOnce()
    {
        var manager = Danish();
        var open = manager.Text(Domain, "Open");
        var arguments = new object?[ArgumentInput.ArgumentCount];
        arguments[1] = open;
        var shown = new LiveTextCollector();

        Request("{0} / {1}").Translate(manager, new ArgumentInput(open, true, arguments, null, false, Array.Empty<KeyValuePair<string, object?>>(), null), null, shown).Should().Be("Åbn / Åbn");

        shown.Count.Should().Be(1);
    }

    [Test]
    public void Translate_When_TheValueIsNotALiveText_Then_NothingIsRecorded()
    {
        var manager = Danish();
        var shown = new LiveTextCollector();

        Request(string.Empty).Translate(manager, WithValue(new LocalizableText(Domain, null, "Open")), null, shown).Should().Be("Åbn");
        Request(string.Empty).Translate(manager, WithValue("Open"), null, shown).Should().Be("Åbn");
        Request("Day: {0}").Translate(manager, WithValue(DayOfWeek.Monday), null, shown).Should().Be("Day: Monday");

        shown.Count.Should().Be(0);
    }

    [Test]
    public void Translate_When_NoCollectorIsGiven_Then_ALiveTextIsStillShownAsItsText()
    {
        var manager = Danish();

        Request(string.Empty).Translate(manager, WithValue(manager.Text(Domain, "Open")), null).Should().Be("Åbn");
    }

    [Test]
    public void Follow_When_TheLiveTextRaisesItsText_Then_ChangedIsCalled()
    {
        var live = new FakeLive("one");
        var calls = 0;
        var follower = new LiveTextFollower(() => calls++);
        follower.Follow(Shown(live));

        live.Raise(nameof(ILocalized.Text));
        live.Raise(null);
        live.Raise(string.Empty);

        calls.Should().Be(3);
    }

    [Test]
    public void Follow_When_TheLiveTextRaisesAnInput_Then_ChangedIsNotCalled()
    {
        var live = new FakeLive("one");
        var calls = 0;
        var follower = new LiveTextFollower(() => calls++);
        follower.Follow(Shown(live));

        live.Raise("Count");
        live.Raise("Member");

        calls.Should().Be(0);
    }

    [Test]
    public void Follow_When_ANewSetIsFollowed_Then_TheDroppedLiveTextIsUnsubscribedAndTheKeptOneStaysSubscribedOnce()
    {
        var kept = new FakeLive("kept");
        var dropped = new FakeLive("dropped");
        var added = new FakeLive("added");
        var calls = 0;
        var follower = new LiveTextFollower(() => calls++);
        follower.Follow(Shown(kept, dropped));

        follower.Follow(Shown(added, kept));
        dropped.Raise(nameof(ILocalized.Text));

        kept.HandlerCount.Should().Be(1);
        dropped.HandlerCount.Should().Be(0);
        added.HandlerCount.Should().Be(1);
        follower.Count.Should().Be(2);
        calls.Should().Be(0);
    }

    [Test]
    public void Follow_When_NothingIsShownAnyMore_Then_EveryLiveTextIsUnsubscribed()
    {
        var live = new FakeLive("one");
        var follower = new LiveTextFollower(() => { });
        follower.Follow(Shown(live));

        follower.Follow(new LiveTextCollector());

        live.HandlerCount.Should().Be(0);
        follower.IsEmpty.Should().BeTrue();
    }

    [Test]
    public void Follow_When_TheFollowerIsCollected_Then_TheLiveTextDoesNotKeepItAliveAndTheNextRaiseRemovesTheRelay()
    {
        var live = new FakeLive("one");
        var follower = FollowAndForget(live);

        for (var attempt = 0; attempt < 10 && IsAlive(follower); attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        IsAlive(follower).Should().BeFalse();
        live.HandlerCount.Should().Be(1);
        live.Raise(nameof(ILocalized.Text));
        live.HandlerCount.Should().Be(0);
    }

    [Test]
    public void HasChanged_When_TheTextIsTheOneShown_Then_False()
    {
        var live = new FakeLive("one");
        var follower = new LiveTextFollower(() => { });
        follower.Follow(Shown(live));

        follower.HasChanged().Should().BeFalse();
        live.Text = "two";
        follower.HasChanged().Should().BeTrue();
        follower.Follow(Shown(live));
        follower.HasChanged().Should().BeFalse();
    }

    [Test]
    public void Follow_When_ARealLiveTextChangesItsContentOrLanguage_Then_ChangedIsCalledAndHasChangedSeesTheNewText()
    {
        var manager = Danish();
        var signedIn = manager.Format(Domain, "Signed in as {0}");
        signedIn[0] = "alice";
        var request = Request(string.Empty);
        var calls = 0;
        var follower = new LiveTextFollower(() => calls++);
        var shown = new LiveTextCollector();
        request.Translate(manager, WithValue(signedIn), null, shown).Should().Be("Logget ind som alice");
        follower.Follow(shown);

        signedIn[0] = "bob";

        calls.Should().Be(1);
        follower.HasChanged().Should().BeTrue();
        shown = new LiveTextCollector();
        request.Translate(manager, WithValue(signedIn), null, shown).Should().Be("Logget ind som bob");
        follower.Follow(shown);
        follower.HasChanged().Should().BeFalse();

        manager.Culture = CultureInfo.GetCultureInfo("de");

        calls.Should().Be(2);
        follower.HasChanged().Should().BeTrue();
        request.Translate(manager, WithValue(signedIn), null).Should().Be("Angemeldet als bob");
    }

    [Test]
    public void Follow_When_TheUsagesManagerChangesItsLanguage_Then_ALanguageChangeIsPendingUntilTheUsageTranslatesAgain()
    {
        var manager = Danish();
        var signedIn = manager.Format(Domain, "Signed in as {0}");
        signedIn[0] = "alice";
        var request = Request(string.Empty);
        var follower = new LiveTextFollower(() => { });
        var shown = new LiveTextCollector(manager);
        request.Translate(manager, WithValue(signedIn), null, shown);
        follower.Follow(shown);
        follower.IsLanguageChangePending.Should().BeFalse();

        manager.Culture = CultureInfo.GetCultureInfo("de");

        follower.HasChanged().Should().BeTrue();
        follower.IsLanguageChangePending.Should().BeTrue();
        shown = new LiveTextCollector(manager);
        request.Translate(manager, WithValue(signedIn), null, shown).Should().Be("Angemeldet als alice");
        follower.Follow(shown);
        follower.HasChanged().Should().BeFalse();
        follower.IsLanguageChangePending.Should().BeFalse();
    }

    [Test]
    public void Follow_When_TheTranslationRecordedNoManager_Then_NoLanguageChangeIsPending()
    {
        var manager = Danish();
        var signedIn = manager.Format(Domain, "Signed in as {0}");
        signedIn[0] = "alice";
        var follower = new LiveTextFollower(() => { });
        follower.Follow(Shown(signedIn));

        manager.Culture = CultureInfo.GetCultureInfo("de");

        follower.HasChanged().Should().BeTrue();
        follower.IsLanguageChangePending.Should().BeFalse();
    }

    [Test]
    public void Set_When_TheLanguageChangesOnTheUiThread_Then_AUsageThatFollowsALiveTextOfItsManagerTranslatesOnce()
    {
        var manager = Danish();
        var signedIn = manager.Format(Domain, "Signed in as {0}");
        signedIn[0] = "alice";
        var uiThread = new FakeUiThread { HasAccess = true };
        var usage = new FollowingUsage(manager, uiThread, signedIn, true);

        manager.Culture = CultureInfo.GetCultureInfo("de");
        uiThread.RunPosted();

        usage.Translations.Should().Be(1);
        usage.Text.Should().Be("Angemeldet als alice");
        uiThread.Posted.Should().BeEmpty();

        signedIn[0] = "bob";

        usage.Translations.Should().Be(2);
        usage.Text.Should().Be("Angemeldet als bob");
        uiThread.Posted.Should().BeEmpty();
    }

    [Test]
    public void Set_When_TheLanguageChangesOffTheUiThread_Then_AUsageThatFollowsALiveTextOfItsManagerTranslatesOnce()
    {
        var manager = Danish();
        var signedIn = manager.Format(Domain, "Signed in as {0}");
        signedIn[0] = "alice";
        var uiThread = new FakeUiThread { HasAccess = false };
        var usage = new FollowingUsage(manager, uiThread, signedIn, true);

        // The live text's change is posted before the language signal, as a live text without a synchronization context posts it.
        manager.Culture = CultureInfo.GetCultureInfo("de");
        uiThread.RunPosted();
        uiThread.RunPosted();

        usage.Translations.Should().Be(1);
        usage.Text.Should().Be("Angemeldet als alice");
        uiThread.Posted.Should().BeEmpty();
    }

    [Test]
    public void Set_When_ALiveTextOfAnotherManagerChangesItsLanguage_Then_TheUsageTranslatesAtOnce()
    {
        var manager = Danish();
        var other = Danish();
        var signedIn = other.Format(Domain, "Signed in as {0}");
        signedIn[0] = "alice";
        var uiThread = new FakeUiThread { HasAccess = true };
        var usage = new FollowingUsage(manager, uiThread, signedIn, true);

        other.Culture = CultureInfo.GetCultureInfo("de");

        usage.Translations.Should().Be(1);
        usage.Text.Should().Be("Angemeldet als alice");
        uiThread.Posted.Should().BeEmpty();
    }

    [Test]
    public void Set_When_TheLanguageSignalDoesNotTranslateTheUsage_Then_ThePostedCheckTranslatesIt()
    {
        var manager = Danish();
        var signedIn = manager.Format(Domain, "Signed in as {0}");
        signedIn[0] = "alice";
        var uiThread = new FakeUiThread { HasAccess = true };
        var usage = new FollowingUsage(manager, uiThread, signedIn, false);

        manager.Culture = CultureInfo.GetCultureInfo("de");

        usage.Translations.Should().Be(0);
        uiThread.Posted.Should().ContainSingle();
        uiThread.RunPosted();
        usage.Translations.Should().Be(1);
        usage.Text.Should().Be("Angemeldet als alice");
        uiThread.Posted.Should().BeEmpty();
    }

    [Test]
    public void Set_When_LiveTextsChangeOffTheUiThread_Then_OneCheckIsPostedAndTheSignalIsBumpedOnce()
    {
        var uiThread = new FakeUiThread { HasAccess = false };
        var bumps = 0;
        var set = new LiveTextFollowerSet(uiThread, () => bumps++);
        var first = new FakeLive("one");
        var second = new FakeLive("two");
        set.Follow("usage", Shown(first, second));

        first.Text = "1";
        first.Raise(nameof(ILocalized.Text));
        second.Raise(nameof(ILocalized.Text));

        uiThread.Posted.Should().HaveCount(1);
        bumps.Should().Be(0);
        uiThread.RunPosted();
        bumps.Should().Be(1);
    }

    [Test]
    public void Set_When_TheChangeIsRaisedOnTheUiThread_Then_TheSignalIsBumpedAtOnceOnlyWhenTheTextChanged()
    {
        var uiThread = new FakeUiThread { HasAccess = true };
        var bumps = 0;
        var set = new LiveTextFollowerSet(uiThread, () => bumps++);
        var live = new FakeLive("one");
        set.Follow("usage", Shown(live));

        live.Raise(nameof(ILocalized.Text));
        bumps.Should().Be(0);

        live.Text = "two";
        live.Raise(nameof(ILocalized.Text));
        bumps.Should().Be(1);
        uiThread.Posted.Should().BeEmpty();
    }

    [Test]
    public void Set_When_TwoUsagesFollowOnOneElement_Then_EachKeepsItsOwnLiveTexts()
    {
        var set = new LiveTextFollowerSet(new FakeUiThread { HasAccess = true }, () => { });
        var text = new FakeLive("text");
        var toolTip = new FakeLive("toolTip");
        var replacement = new FakeLive("replacement");
        set.Follow("Text", Shown(text));
        set.Follow("ToolTip", Shown(toolTip));

        set.Follow("ToolTip", Shown(replacement));

        set.Count.Should().Be(2);
        text.HandlerCount.Should().Be(1);
        toolTip.HandlerCount.Should().Be(0);
        replacement.HandlerCount.Should().Be(1);

        set.Follow("Text", new LiveTextCollector());

        set.Count.Should().Be(1);
        text.HandlerCount.Should().Be(0);
    }

    [Test]
    public void Set_When_TheBumpThrows_Then_ItIsTracedAndNotThrownIntoTheRaiser()
    {
        using var trace = new TraceRecorder("BumpThrowsProbe");
        var set = new LiveTextFollowerSet(new FakeUiThread { HasAccess = true }, () => throw new InvalidOperationException("BumpThrowsProbe"));
        var live = new FakeLive("one");
        set.Follow("usage", Shown(live));
        live.Text = "two";

        var raise = () => live.Raise(nameof(ILocalized.Text));

        raise.Should().NotThrow();
        trace.Messages.Should().ContainSingle().Which.Should().Contain("BumpThrowsProbe");
    }

    [Test]
    public void Follow_When_ManyFollowersShowOneLiveText_Then_TheLiveTextHasOneHandlerUntilTheLastStops()
    {
        var live = new FakeLive("one");
        var followers = Enumerable.Range(0, 50).Select(_ => new LiveTextFollower(() => { })).ToList();
        followers.ForEach(follower => follower.Follow(Shown(live)));

        live.HandlerCount.Should().Be(1);
        followers.Skip(1).ToList().ForEach(follower => follower.Clear());
        live.HandlerCount.Should().Be(1);
        followers[0].Clear();
        live.HandlerCount.Should().Be(0);
        LiveTextFollower.GetListeners(live).Should().Be((0, false));
    }

    [Test]
    public void Follow_When_ManyFollowersAreCollected_Then_OneRaiseRemovesThemAllAndTheHandler()
    {
        var live = new FakeLive("one");
        var followers = FollowAndForgetMany(live, 2000);
        CollectUntil(() => followers.TrueForAll(follower => !IsAlive(follower)));

        LiveTextFollower.GetListeners(live).Subscribed.Should().BeTrue();
        live.HandlerCount.Should().Be(1);
        live.Raise(nameof(ILocalized.Text));

        live.HandlerCount.Should().Be(0);
        LiveTextFollower.GetListeners(live).Should().Be((0, false));
    }

    [Test]
    [Arguments(0)]
    [Arguments(5)]
    [Arguments(700)]
    public void Follow_When_NewFollowersComeAfterCollectedOnes_Then_TheCollectedOnesAreRemovedWithoutARaise(int collectedEarly)
    {
        // A garbage collection while the first followers are added, as another test may cause, moves the counts at which the list is cleaned.
        // So the test only relies on the rule: the list is cleaned before it holds more than twice the relays it had after the last clean.
        const int Forgotten = 1000;
        var live = new FakeLive("one");
        var forgotten = FollowAndForgetMany(live, collectedEarly);
        CollectUntil(() => forgotten.TrueForAll(follower => !IsAlive(follower)));
        forgotten.AddRange(FollowAndForgetMany(live, Forgotten - collectedEarly));
        CollectUntil(() => forgotten.TrueForAll(follower => !IsAlive(follower)));
        var calls = 0;
        var kept = Enumerable.Range(0, Forgotten + 1).Select(_ => new LiveTextFollower(() => calls++)).ToList();

        kept.ForEach(follower => follower.Follow(Shown(live)));

        LiveTextFollower.GetListeners(live).Should().Be((kept.Count, true));
        live.HandlerCount.Should().Be(1);
        live.Raise(nameof(ILocalized.Text));
        calls.Should().Be(kept.Count);
        LiveTextFollower.GetListeners(live).Should().Be((kept.Count, true));

        // The live text holds the followers only weakly.
        GC.KeepAlive(kept);
    }

    [Test]
    public void Set_When_ABumpDoesNotTranslateAUsageAgain_Then_TheUsageIsDroppedAndBumpsNoMore()
    {
        var bumps = 0;
        var live = new FakeLive("one");
        var set = new LiveTextFollowerSet(new FakeUiThread { HasAccess = true }, () => bumps++);
        set.Follow("removed usage", Shown(live));

        live.Text = "two";
        live.Raise(nameof(ILocalized.Text));
        live.Text = "three";
        live.Raise(nameof(ILocalized.Text));

        bumps.Should().Be(1);
        set.Count.Should().Be(0);
        live.HandlerCount.Should().Be(0);
    }

    [Test]
    public void Set_When_ABumpTranslatesOneOfTwoUsagesAgain_Then_OnlyTheOtherIsDropped()
    {
        var live = new FakeLive("one");
        var stale = new FakeLive("stale");
        LiveTextFollowerSet? set = null;
        var bumps = 0;
        set = new LiveTextFollowerSet(new FakeUiThread { HasAccess = true }, () =>
        {
            bumps++;
            set!.Follow("kept usage", Shown(live));
        });
        set.Follow("kept usage", Shown(live));
        set.Follow("removed usage", Shown(stale));

        live.Text = "two";
        live.Raise(nameof(ILocalized.Text));
        live.Text = "three";
        live.Raise(nameof(ILocalized.Text));

        bumps.Should().Be(2);
        set.Count.Should().Be(1);
        live.HandlerCount.Should().Be(1);
        stale.HandlerCount.Should().Be(0);
    }

    private static List<WeakReference<LiveTextFollower>> FollowAndForgetMany(FakeLive live, int count)
    {
        return Enumerable.Range(0, count).Select(_ => FollowAndForget(live)).ToList();
    }

    private static void CollectUntil(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 10 && !condition(); attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        condition().Should().BeTrue();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsAlive(WeakReference<LiveTextFollower> reference)
    {
        // Not inline: the target read must not stay in a local of the test, which keeps it alive in a Debug build.
        return reference.TryGetTarget(out _);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<LiveTextFollower> FollowAndForget(FakeLive live)
    {
        var follower = new LiveTextFollower(() => { });
        follower.Follow(Shown(live));
        return new WeakReference<LiveTextFollower>(follower);
    }

    private static LiveTextCollector Shown(params ILocalized[] lives)
    {
        var shown = new LiveTextCollector();
        foreach (var live in lives)
        {
            shown.Show(live);
        }

        return shown;
    }

    private static LocalizationRequest Request(string text, XamlValueConversion? conversion = null)
    {
        return new LocalizationRequest(Domain, null, text, null, null, null, conversion);
    }

    private static LocalizationManager Danish()
    {
        var source = new DictionaryCatalogSource()
            .Add("da", "Open", "Åbn")
            .Add("da", "Signed in as {0}", "Logget ind som {0}")
            .Add("de", "Signed in as {0}", "Angemeldet als {0}")
            .Add("da", "{0} file", "{0} fil", "{0} filer");
        return new LocalizationManager(CultureInfo.GetCultureInfo("da"), new Dictionary<string, ICatalogSource> { [Domain] = source });
    }

    private static ArgumentInput WithValue(object? value)
    {
        return new ArgumentInput(value, true, new object?[ArgumentInput.ArgumentCount], null, false, Array.Empty<KeyValuePair<string, object?>>(), null);
    }

    /// <summary>
    /// A live text whose text is set by the test, which counts its PropertyChanged handlers and raises on demand.
    /// </summary>
    private sealed class FakeLive : ILocalized
    {
        private PropertyChangedEventHandler? propertyChanged;

        public FakeLive(string text)
        {
            this.Text = text;
        }

        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                this.propertyChanged += value;
                this.HandlerCount++;
            }

            remove
            {
                this.propertyChanged -= value;
                this.HandlerCount--;
            }
        }

        public LocalizationManager Manager => LocalizationManager.Default;

        public string Text { get; set; }

        public int HandlerCount { get; private set; }

        public void Raise(string? propertyName)
        {
            this.propertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public IDisposable Subscribe(IObserver<string> observer)
        {
            throw new NotSupportedException("The XAML side follows PropertyChanged only.");
        }
    }

    /// <summary>
    /// A usage on one element, as WPF and Avalonia have it: its bump translates it again, and its language signal (the manager's
    /// <see cref="LocalizationManager.Culture"/> change, raised after the live texts were refreshed) translates it, posted when off the
    /// UI thread.
    /// </summary>
    private sealed class FollowingUsage
    {
        private readonly LocalizationManager manager;
        private readonly IUiThread uiThread;
        private readonly ILocalized live;
        private readonly LiveTextFollowerSet set;

        public FollowingUsage(LocalizationManager manager, IUiThread uiThread, ILocalized live, bool hasLanguageSignal)
        {
            this.manager = manager;
            this.uiThread = uiThread;
            this.live = live;
            this.set = new LiveTextFollowerSet(uiThread, this.Translate);
            if (hasLanguageSignal)
            {
                manager.PropertyChanged += this.OnManagerChanged;
            }

            this.Translate();
            this.Translations = 0;
        }

        public int Translations { get; private set; }

        public string Text { get; private set; } = string.Empty;

        private void Translate()
        {
            this.Translations++;
            var shown = new LiveTextCollector(this.manager);
            this.Text = Request(string.Empty).Translate(this.manager, WithValue(this.live), null, shown);
            this.set.Follow(this, shown);
        }

        private void OnManagerChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (this.uiThread.CheckAccess())
            {
                this.Translate();
            }
            else
            {
                this.uiThread.Post(this.Translate);
            }
        }
    }

    /// <summary>
    /// A UI thread whose access is set by the test, and whose posts run when the test says so.
    /// </summary>
    private sealed class FakeUiThread : IUiThread
    {
        public bool HasAccess { get; set; }

        public List<Action> Posted { get; } = new List<Action>();

        public bool CheckAccess()
        {
            return this.HasAccess;
        }

        public bool Post(Action action)
        {
            this.Posted.Add(action);
            return true;
        }

        public void RunPosted()
        {
            var posted = this.Posted.ToArray();
            this.Posted.Clear();
            foreach (var action in posted)
            {
                action();
            }
        }
    }

    /// <summary>
    /// A converter that returns what a function gives.
    /// </summary>
    private sealed class FakeConversion : XamlValueConversion
    {
        private readonly Func<object?, object?> convert;

        public FakeConversion(Func<object?, object?> convert)
            : base(new object(), null)
        {
            this.convert = convert;
        }

        public override object? Convert(object? value, CultureInfo culture, out Exception? error)
        {
            error = null;
            return this.convert(value);
        }
    }
}
