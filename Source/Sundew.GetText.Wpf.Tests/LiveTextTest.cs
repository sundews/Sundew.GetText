// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveTextTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using AwesomeAssertions;
using Sundew.GetText.Internal;
using Sundew.GetText.Tests.Infrastructure;
using Sundew.GetText.Wpf.Tests.Infrastructure;
using TUnit.Core;
using TUnit.Core.Executors;

/// <summary>
/// Be lenient: a live text that reaches {sgt:Localize} as the Value, as the Converter's result or as an argument is shown as its text and
/// followed, so the element changes when the live text does.
/// </summary>
[NotInParallel]
[TestExecutor<STAThreadExecutor>]
public class LiveTextTest
{
    private const string Converter = "Converter={x:Static local:JobProgressConverter.Instance}";

    // A live text as the Value, as the Value through a counting Converter, as the counting Converter's result, and as an argument.
    private const string CountedPanel = """
        <StackPanel>
            <StackPanel.Resources>
                <local:CountingConverter x:Key="ValueCounter" />
                <local:CountingConverter x:Key="ResultCounter" />
            </StackPanel.Resources>
            <TextBlock Text="{sgt:Localize Value={Binding SignedIn}}" />
            <TextBlock Text="{sgt:Localize Value={Binding SignedIn}, Converter={StaticResource ValueCounter}}" />
            <TextBlock Text="{sgt:Localize Value={Binding Job}, Converter={StaticResource ResultCounter}}" />
            <TextBlock Text="{sgt:Localize 'Status: {0}', {Binding SignedIn}, Domain=WpfLive}" />
        </StackPanel>
        """;

    [Test]
    public async Task Live_When_TheValueIsALiveTextAndItsArgumentChanges_Then_TheElementUpdates()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBlock Text="{sgt:Localize Value={Binding SignedIn}}" />
                <TextBlock Text="{sgt:Localize 'Status: {0}', Value={Binding SignedIn}, Domain=WpfLive}" />
            </StackPanel>
            """);
        var model = new LiveViewModel("alice", 1);
        panel.DataContext = model;
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("Logget ind som alice", "Tilstand: Logget ind som alice");

        model.SignedIn[0] = "bob";
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("Logget ind som bob", "Tilstand: Logget ind som bob");
    }

    [Test]
    public async Task Live_When_TheConverterReturnsALiveTextAndItChanges_Then_TheElementUpdates()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        var block = WpfXaml.Parse<TextBlock>($$$"""<TextBlock Text="{sgt:Localize Value={Binding Job}, {{{Converter}}}}" />""");
        var model = new LiveViewModel("alice", 1);
        block.DataContext = model;
        await WpfXaml.Pump();
        block.Text.Should().Be("1 fil");

        model.Job.Progress.Count = 5;
        await WpfXaml.Pump();

        block.Text.Should().Be("5 filer");
    }

    [Test]
    public async Task Live_When_TheLanguageChanges_Then_TheLiveTextShowsTheNewLanguage()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        var panel = WpfXaml.Parse<StackPanel>($$$"""
            <StackPanel>
                <TextBlock Text="{sgt:Localize Value={Binding SignedIn}}" />
                <TextBlock Text="{sgt:Localize Value={Binding Job}, {{{Converter}}}}" />
            </StackPanel>
            """);
        var model = new LiveViewModel("alice", 2);
        panel.DataContext = model;
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("Logget ind som alice", "2 filer");

        LanguageScope.Set("de");
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("Angemeldet als alice", "2 Dateien");

        model.SignedIn[0] = "bob";
        LanguageScope.Set("en");
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("Signed in as bob", "2 files");
    }

    [Test]
    public async Task Live_When_TheValueIsReplaced_Then_TheOldLiveTextIsNoLongerFollowedAndIsCollected()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize Value={Binding SignedIn}}" />""");
        var model = new LiveViewModel("alice", 1);
        block.DataContext = model;
        await WpfXaml.Pump();
        var old = Replace(model, "carol");
        await WpfXaml.Pump();
        block.Text.Should().Be("Logget ind som carol");

        ((LocalizedFormat)old.Target!)[0] = "mallory";
        await WpfXaml.Pump();
        block.Text.Should().Be("Logget ind som carol");

        for (var attempt = 0; attempt < 5 && old.IsAlive; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            await WpfXaml.Pump();
        }

        old.IsAlive.Should().BeFalse();
        LiveTextSignal.GetSet(block)!.Count.Should().Be(1);
        model.SignedIn[0] = "dave";
        await WpfXaml.Pump();
        block.Text.Should().Be("Logget ind som dave");
    }

    [Test]
    public async Task Live_When_InAStyleSetterAndADataTemplate_Then_EachElementFollowsItsOwnLiveText()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <StackPanel.Resources>
                    <Style TargetType="TextBlock">
                        <Setter Property="Text" Value="{sgt:Localize Value={Binding SignedIn}}" />
                    </Style>
                </StackPanel.Resources>
                <TextBlock />
                <TextBlock />
                <ItemsControl ItemsSource="{Binding}">
                    <ItemsControl.ItemTemplate>
                        <DataTemplate>
                            <Label Content="{sgt:Localize Value={Binding SignedIn}}" />
                        </DataTemplate>
                    </ItemsControl.ItemTemplate>
                </ItemsControl>
            </StackPanel>
            """);
        var first = new LiveViewModel("alice", 1);
        var second = new LiveViewModel("bob", 1);
        var blocks = panel.Children.OfType<TextBlock>().ToArray();
        blocks[0].DataContext = first;
        blocks[1].DataContext = second;
        var items = (ItemsControl)panel.Children[2];
        items.DataContext = new[] { first, second };
        var window = new Window { Content = panel };
        try
        {
            window.Show();
            await WpfXaml.Pump();
            Shown(blocks, items).Should().Equal("Logget ind som alice", "Logget ind som bob", "Logget ind som alice", "Logget ind som bob");

            second.SignedIn[0] = "eve";
            await WpfXaml.Pump();
            Shown(blocks, items).Should().Equal("Logget ind som alice", "Logget ind som eve", "Logget ind som alice", "Logget ind som eve");

            first.SignedIn[0] = "carol";
            await WpfXaml.Pump();
            Shown(blocks, items).Should().Equal("Logget ind som carol", "Logget ind som eve", "Logget ind som carol", "Logget ind som eve");
        }
        finally
        {
            window.Close();
        }
    }

    [Test]
    public async Task Live_When_TwoUsagesOnOneElementShowDifferentLiveTexts_Then_EachFollowsItsOwn()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        var block = WpfXaml.Parse<TextBlock>($$$"""<TextBlock Text="{sgt:Localize Value={Binding SignedIn}}" ToolTip="{sgt:Localize Value={Binding Job}, {{{Converter}}}}" />""");
        var model = new LiveViewModel("alice", 1);
        block.DataContext = model;
        await WpfXaml.Pump();
        LiveTextSignal.GetSet(block)!.Count.Should().Be(2);

        model.Job = new LiveJob(3);
        await WpfXaml.Pump();
        block.ToolTip.Should().Be("3 filer");
        model.SignedIn[0] = "bob";
        model.Job.Progress.Count = 4;
        await WpfXaml.Pump();

        block.Text.Should().Be("Logget ind som bob");
        block.ToolTip.Should().Be("4 filer");
    }

    [Test]
    public async Task Live_When_AnArgumentIsALiveText_Then_ItIsFollowed()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBlock Text="{sgt:Localize 'Status: {0}', {Binding SignedIn}, Domain=WpfLive}" />
                <TextBlock Text="{sgt:Localize 'Status: {0}', Argument0={Binding SignedIn}, Domain=WpfLive}" />
                <TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding Job.Progress.Count}, Domain=WpfLive}" />
            </StackPanel>
            """);
        var model = new LiveViewModel("alice", 1);
        panel.DataContext = model;
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("Tilstand: Logget ind som alice", "Tilstand: Logget ind som alice", "1 fil");

        model.SignedIn[0] = "bob";
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("Tilstand: Logget ind som bob", "Tilstand: Logget ind som bob", "1 fil");
    }

    [Test]
    public async Task Live_When_TheLiveTextChangesOnAnotherThread_Then_TheElementUpdatesOnTheUiThread()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize Value={Binding SignedIn}}" />""");
        var model = new LiveViewModel("alice", 1);
        block.DataContext = model;
        await WpfXaml.Pump();

        await Task.Run(() => model.SignedIn[0] = "eve");
        await WpfXaml.Pump();

        block.Text.Should().Be("Logget ind som eve");
    }

    [Test]
    public async Task Live_When_TheElementIsDroppedWhileTheLiveTextLives_Then_TheElementIsCollected()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        var signedIn = LiveViewModel.CreateSignedIn("alice");
        var element = Create(signedIn);
        await WpfXaml.Pump();
        signedIn[0] = "bob";
        await WpfXaml.Pump();

        for (var attempt = 0; attempt < 5 && element.IsAlive; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            await WpfXaml.Pump();
        }

        element.IsAlive.Should().BeFalse();
        var change = () => signedIn[0] = "carol";
        change.Should().NotThrow();
        signedIn.Text.Should().Be("Logget ind som carol");
    }

    [Test]
    public async Task Live_When_TheStyleThatShowedALiveTextIsReplaced_Then_TheElementStopsFollowingItAndKeepsItsOtherUsage()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <StackPanel.Resources>
                    <Style x:Key="Live" TargetType="TextBlock">
                        <Setter Property="Text" Value="{sgt:Localize Value={Binding SignedIn}}" />
                    </Style>
                    <Style x:Key="Plain" TargetType="TextBlock">
                        <Setter Property="Text" Value="plain" />
                    </Style>
                </StackPanel.Resources>
                <TextBlock Style="{StaticResource Live}" />
                <TextBlock Style="{StaticResource Live}" ToolTip="{sgt:Localize Value={Binding SignedIn}}" />
            </StackPanel>
            """);
        var model = new LiveViewModel("alice", 1);
        panel.DataContext = model;
        await WpfXaml.Pump();
        var blocks = panel.Children.OfType<TextBlock>().ToArray();
        LiveTextSignal.GetSet(blocks[0])!.Count.Should().Be(1);
        LiveTextSignal.GetSet(blocks[1])!.Count.Should().Be(2);

        blocks[0].Style = (Style)panel.Resources["Plain"];
        blocks[1].Style = (Style)panel.Resources["Plain"];
        await WpfXaml.Pump();
        model.SignedIn[0] = "bob";
        await WpfXaml.Pump();
        var version = (int)blocks[0].GetValue(LiveTextSignal.VersionProperty);
        model.SignedIn[0] = "carol";
        LanguageScope.Set("de");
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("plain", "plain");
        blocks[1].ToolTip.Should().Be("Angemeldet als carol");
        LiveTextSignal.GetSet(blocks[0])!.Count.Should().Be(0);
        LiveTextSignal.GetSet(blocks[1])!.Count.Should().Be(1);
        blocks[0].GetValue(LiveTextSignal.VersionProperty).Should().Be(version);
    }

    [Test]
    public async Task Live_When_ManyElementsShowingOneLiveTextAreDropped_Then_TheLiveTextKeepsOneHandlerAndOneChangeRemovesIt()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        var signedIn = LiveViewModel.CreateSignedIn("alice");
        var elements = CreateMany(signedIn, 300);
        for (var attempt = 0; attempt < 5 && elements.Any(x => x.IsAlive); attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            await WpfXaml.Pump();
        }

        elements.Should().OnlyContain(x => !x.IsAlive);
        LiveTextFollower.GetListeners(signedIn).Subscribed.Should().BeTrue();

        signedIn[0] = "bob";
        await WpfXaml.Pump();

        LiveTextFollower.GetListeners(signedIn).Should().Be((0, false));
    }

    [Test]
    public async Task Live_When_AUsageCannotShowALiveText_Then_ItsMultiBindingGetsNoExtraChildren()
    {
        using var language = new LanguageScope("da");
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBlock Text="{sgt:Localize 'Hello {0}', World, Domain=WpfLive}" />
                <TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding Done}, Domain=WpfLive}" />
                <TextBlock Text="{sgt:Localize Value={Binding UserName}}" />
            </StackPanel>
            """);
        panel.DataContext = new ViewModel { Done = 2, UserName = "Open" };
        await WpfXaml.Pump();

        var blocks = panel.Children.OfType<TextBlock>().ToArray();
        BindingOperations.GetMultiBinding(blocks[0], TextBlock.TextProperty)!.Bindings.Should().HaveCount(1);
        BindingOperations.GetMultiBinding(blocks[1], TextBlock.TextProperty)!.Bindings.Should().HaveCount(2);
        BindingOperations.GetMultiBinding(blocks[2], TextBlock.TextProperty)!.Bindings.Should().HaveCount(4);
        LiveTextSignal.GetSet(blocks[2]).Should().BeNull();
    }

    [Test]
    public async Task Live_When_TheLanguageChanges_Then_AUsageThatFollowsALiveTextTranslatesOnce()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        var panel = WpfXaml.Parse<StackPanel>(CountedPanel);
        var model = new LiveViewModel("alice", 2);
        panel.DataContext = model;
        await WpfXaml.Pump();
        var counters = Counters(panel);
        var versions = Versions(panel);

        LanguageScope.Set("de");
        await WpfXaml.Pump();

        // The Value, the Converter's result and an argument: the language signal translates each usage, the live text's own notice does not.
        Texts(panel).Should().Equal("Angemeldet als alice", "Angemeldet als alice", "2 Dateien", "Status: Angemeldet als alice");
        Calls(counters).Should().Equal(1, 1);
        Versions(panel).Should().Equal(versions);
    }

    [Test]
    public async Task Live_When_TheLiveTextChangesWithoutALanguageChange_Then_AUsageThatFollowsItTranslatesOnce()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        var panel = WpfXaml.Parse<StackPanel>(CountedPanel);
        var model = new LiveViewModel("alice", 2);
        panel.DataContext = model;
        await WpfXaml.Pump();
        var counters = Counters(panel);
        var versions = Versions(panel);

        model.SignedIn[0] = "bob";
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("Logget ind som bob", "Logget ind som bob", "2 filer", "Tilstand: Logget ind som bob");
        Calls(counters).Should().Equal(1, 0);
        Versions(panel).Should().Equal(versions[0] + 1, versions[1] + 1, versions[2], versions[3] + 1);
    }

    [Test]
    public async Task Live_When_TheLanguageAndTheLiveTextChangeOnOtherThreads_Then_TheElementEndsWithTheRightText()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        var panel = WpfXaml.Parse<StackPanel>(CountedPanel);
        var model = new LiveViewModel("alice", 2);
        panel.DataContext = model;
        await WpfXaml.Pump();

        // Guards the final text only, not the order of the posts: the live texts post to the test's synchronization context, not the
        // Dispatcher's, and nothing runs on the UI thread until the Pump, so the language signal and the posted check are both queued.
        await Task.Run(() =>
        {
            model.SignedIn[0] = "eve";
            LanguageScope.Set("de");
        });
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("Angemeldet als eve", "Angemeldet als eve", "2 Dateien", "Status: Angemeldet als eve");

        var worker = Task.Run(() =>
        {
            for (var index = 0; index < 200; index++)
            {
                model.SignedIn[0] = "user" + index;
            }
        });
        for (var index = 0; index < 10; index++)
        {
            LanguageScope.Set(index % 2 == 0 ? "da" : "de");
            await WpfXaml.Pump();
        }

        await worker;
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("Angemeldet als user199", "Angemeldet als user199", "2 Dateien", "Status: Angemeldet als user199");
    }

    [Test]
    public async Task Live_When_TheLiveTextIsFromAnotherManager_Then_ItsLanguageChangeUpdatesTheElement()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        var other = new LocalizationManager(
            CultureInfo.GetCultureInfo("da"),
            new Dictionary<string, ICatalogSource>
            {
                [LiveViewModel.Domain] = new DictionaryCatalogSource()
                    .Add("da", "Signed in as {0}", "Logget ind som {0}")
                    .Add("de", "Signed in as {0}", "Angemeldet als {0}"),
            });
        var signedIn = other.Format(LiveViewModel.Domain, "Signed in as {0}");
        signedIn[0] = "alice";
        var panel = WpfXaml.Parse<StackPanel>(CountedPanel);
        var model = new LiveViewModel("alice", 2) { SignedIn = signedIn };
        panel.DataContext = model;
        await WpfXaml.Pump();
        var counters = Counters(panel);

        other.Culture = CultureInfo.GetCultureInfo("de");
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("Angemeldet als alice", "Angemeldet als alice", "2 filer", "Tilstand: Angemeldet als alice");
        Calls(counters).Should().Equal(1, 0);

        Reset(counters);
        LanguageScope.Set("en");
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("Angemeldet als alice", "Angemeldet als alice", "2 files", "Status: Angemeldet als alice");
        Calls(counters).Should().Equal(1, 1);
    }

    [Test]
    public async Task Live_When_TheLanguageChangesAndTwoUsagesOnOneElementFollowLiveTexts_Then_EachTranslatesOnce()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <StackPanel.Resources>
                    <local:CountingConverter x:Key="ValueCounter" />
                    <local:CountingConverter x:Key="ResultCounter" />
                </StackPanel.Resources>
                <TextBlock Text="{sgt:Localize Value={Binding SignedIn}, Converter={StaticResource ValueCounter}}" ToolTip="{sgt:Localize Value={Binding Job}, Converter={StaticResource ResultCounter}}" />
            </StackPanel>
            """);
        var model = new LiveViewModel("alice", 2);
        panel.DataContext = model;
        await WpfXaml.Pump();
        var block = (TextBlock)panel.Children[0];
        var counters = Counters(panel);
        var version = (int)block.GetValue(LiveTextSignal.VersionProperty);

        LanguageScope.Set("de");
        await WpfXaml.Pump();

        block.Text.Should().Be("Angemeldet als alice");
        block.ToolTip.Should().Be("2 Dateien");
        Calls(counters).Should().Equal(1, 1);
        block.GetValue(LiveTextSignal.VersionProperty).Should().Be(version);

        model.SignedIn[0] = "bob";
        model.Job.Progress.Count = 3;
        await WpfXaml.Pump();
        block.Text.Should().Be("Angemeldet als bob");
        block.ToolTip.Should().Be("3 Dateien");
    }

    private static IDisposable RegisterCatalogs()
    {
        return LocalizationManager.RegisterCatalogs(
            LiveViewModel.Domain,
            new DictionaryCatalogSource()
                .Add("da", "Signed in as {0}", "Logget ind som {0}")
                .Add("de", "Signed in as {0}", "Angemeldet als {0}")
                .Add("da", "Status: {0}", "Tilstand: {0}")
                .Add("da", "{0} file", "{0} fil", "{0} filer")
                .Add("de", "{0} file", "{0} Datei", "{0} Dateien"));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference Replace(LiveViewModel model, string user)
    {
        var old = new WeakReference(model.SignedIn);
        model.SignedIn = LiveViewModel.CreateSignedIn(user);
        return old;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference Create(LocalizedFormat signedIn)
    {
        // The live text lives on: it must not keep the element alive.
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBlock Text="{sgt:Localize 'Status: {0}', Value={Binding}, Domain=WpfLive}" />
                <TextBlock Text="{sgt:Localize Value={Binding}}" />
            </StackPanel>
            """);
        var bound = (TextBlock)panel.Children[1];
        panel.DataContext = signedIn;
        Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.Background);
        bound.Text.Should().Be("Logget ind som alice");
        LiveTextSignal.GetSet(bound)!.Count.Should().Be(1);
        return new WeakReference(bound);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] CreateMany(LocalizedFormat signedIn, int count)
    {
        // Elements made and dropped without showing another value first, like pages made on each navigation.
        var elements = new WeakReference[count];
        for (var index = 0; index < count; index++)
        {
            var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize Value={Binding}}" />""");
            block.DataContext = signedIn;
            elements[index] = new WeakReference(block);
        }

        Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.Background);
        LiveTextFollower.GetListeners(signedIn).Subscribed.Should().BeTrue();
        return elements;
    }

    private static CountingConverter[] Counters(StackPanel panel)
    {
        var counters = new[] { (CountingConverter)panel.Resources["ValueCounter"], (CountingConverter)panel.Resources["ResultCounter"] };
        Reset(counters);
        return counters;
    }

    private static void Reset(CountingConverter[] counters)
    {
        foreach (var counter in counters)
        {
            counter.Reset();
        }
    }

    private static int[] Calls(CountingConverter[] counters)
    {
        return counters.Select(x => x.Calls).ToArray();
    }

    private static int[] Versions(StackPanel panel)
    {
        return panel.Children.OfType<TextBlock>().Select(x => (int)x.GetValue(LiveTextSignal.VersionProperty)).ToArray();
    }

    private static string[] Texts(StackPanel panel)
    {
        return panel.Children.OfType<TextBlock>().Select(x => x.Text).ToArray();
    }

    private static string[] Shown(TextBlock[] blocks, ItemsControl items)
    {
        var labels = Enumerable.Range(0, items.Items.Count)
            .Select(x => (ContentPresenter)items.ItemContainerGenerator.ContainerFromIndex(x))
            .Select(x => (Label)System.Windows.Media.VisualTreeHelper.GetChild(x, 0))
            .Select(x => (string)x.Content);
        return blocks.Select(x => x.Text).Concat(labels).ToArray();
    }
}
