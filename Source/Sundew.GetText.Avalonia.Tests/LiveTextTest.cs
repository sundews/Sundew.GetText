// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveTextTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using global::Avalonia.VisualTree;
using Sundew.GetText.Avalonia.Tests.Infrastructure;
using Sundew.GetText.Avalonia.Tests.Views;
using Sundew.GetText.Internal;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Be lenient: a live text that reaches {sgt:Localize} as the Value, as the Converter's result or as an argument is shown as its text and
/// followed, so the control changes when the live text does.
/// </summary>
[NotInParallel]
public class LiveTextTest
{
    [Test]
    public Task Live_When_TheValueTheConverterResultOrAnArgumentIsALiveTextAndItChanges_Then_TheControlsUpdate()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var model = new LiveViewModel("alice", 1);
            var view = AvaloniaUi.Show(new LiveView { DataContext = model });
            Texts(view).Should().Equal("Logget ind som alice", "Tilstand: Logget ind som alice", "1 fil", "Tilstand: Logget ind som alice", "Tilstand: Logget ind som alice", "Logget ind som alice", "Logget ind som alice");

            model.SignedIn[0] = "bob";
            model.Job.Progress.Count = 5;
            AvaloniaUi.Pump();

            Texts(view).Should().Equal("Logget ind som bob", "Tilstand: Logget ind som bob", "5 filer", "Tilstand: Logget ind som bob", "Tilstand: Logget ind som bob", "Logget ind som bob", "Logget ind som bob");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Live_When_ALiveTextInCodeIsItselfAnArgumentAndChanges_Then_TheControlsUpdate()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var model = new LiveViewModel("alice", 1);
            model.SignedIn[0] = model.Job.Progress;
            var view = AvaloniaUi.Show(new LiveView { DataContext = model });
            new[] { view.Signed.Text, view.Status.Text }.Should().Equal("Logget ind som 1 fil", "Tilstand: Logget ind som 1 fil");

            model.Job.Progress.Count = 5;
            AvaloniaUi.Pump();
            new[] { view.Signed.Text, view.Status.Text }.Should().Equal("Logget ind som 5 filer", "Tilstand: Logget ind som 5 filer");

            LanguageScope.Set("de");
            AvaloniaUi.Pump();
            view.Signed.Text.Should().Be("Angemeldet als 5 Dateien");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Live_When_TheLanguageChanges_Then_TheLiveTextsShowTheNewLanguage()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var model = new LiveViewModel("alice", 2);
            var view = AvaloniaUi.Show(new LiveView { DataContext = model });

            LanguageScope.Set("de");
            AvaloniaUi.Pump();
            new[] { view.Signed.Text, view.Progress.Text, Templated(view) }.Should().Equal("Angemeldet als alice", "2 Dateien", "Angemeldet als alice");

            model.SignedIn[0] = "bob";
            LanguageScope.Set("en");
            AvaloniaUi.Pump();
            new[] { view.Signed.Text, view.Progress.Text, Templated(view) }.Should().Equal("Signed in as bob", "2 files", "Signed in as bob");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Live_When_TheValueIsReplaced_Then_TheOldLiveTextIsNoLongerFollowedAndIsCollected()
    {
        return AvaloniaUi.Run(async () =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var model = new LiveViewModel("alice", 1);
            var view = AvaloniaUi.Show(new LiveView { DataContext = model });
            var old = Replace(model, "carol");
            AvaloniaUi.Pump();
            view.Signed.Text.Should().Be("Logget ind som carol");

            ((LocalizedFormat)old.Target!)[0] = "mallory";
            AvaloniaUi.Pump();
            view.Signed.Text.Should().Be("Logget ind som carol");

            for (var attempt = 0; attempt < 10 && old.IsAlive; attempt++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                await Task.Yield();
                AvaloniaUi.Pump();
            }

            old.IsAlive.Should().BeFalse();
            model.SignedIn[0] = "dave";
            AvaloniaUi.Pump();
            view.Signed.Text.Should().Be("Logget ind som dave");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Live_When_InAStyleSetterAndADataTemplate_Then_EachControlFollowsItsOwnLiveText()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var model = new LiveViewModel("alice", 1);
            var first = new LiveViewModel("carol", 1);
            var second = new LiveViewModel("dave", 1);
            model.Rows.Add(first);
            model.Rows.Add(second);
            var view = AvaloniaUi.Show(new LiveView { DataContext = model });
            var other = new TextBlock { Classes = { "live" }, DataContext = new LiveViewModel("erin", 1) };
            ((StackPanel)view.Content!).Children.Add(other);
            AvaloniaUi.Pump();
            Rows(view).Should().Equal("Logget ind som carol", "Logget ind som dave");
            new[] { view.Styled.Text, other.Text }.Should().Equal("Logget ind som alice", "Logget ind som erin");

            second.SignedIn[0] = "eve";
            ((LiveViewModel)other.DataContext).SignedIn[0] = "frank";
            AvaloniaUi.Pump();

            Rows(view).Should().Equal("Logget ind som carol", "Logget ind som eve");
            new[] { view.Styled.Text, other.Text }.Should().Equal("Logget ind som alice", "Logget ind som frank");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Live_When_TwoUsagesOnOneControlShowDifferentLiveTexts_Then_EachFollowsItsOwn()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var model = new LiveViewModel("alice", 1);
            var view = AvaloniaUi.Show(new LiveView { DataContext = model });
            LiveTextSignal.GetSet(view.Both)!.Count.Should().Be(2);

            model.Job = new LiveJob(3);
            AvaloniaUi.Pump();
            ToolTip.GetTip(view.Both).Should().Be("3 filer");
            model.SignedIn[0] = "bob";
            model.Job.Progress.Count = 4;
            AvaloniaUi.Pump();

            view.Both.Text.Should().Be("Logget ind som bob");
            ToolTip.GetTip(view.Both).Should().Be("4 filer");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Live_When_TheLiveTextChangesOnAnotherThread_Then_TheControlUpdatesOnTheUiThread()
    {
        return AvaloniaUi.Run(async () =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var model = new LiveViewModel("alice", 1);
            var view = AvaloniaUi.Show(new LiveView { DataContext = model });

            await Task.Run(() => model.SignedIn[0] = "eve");
            AvaloniaUi.Pump();

            view.Signed.Text.Should().Be("Logget ind som eve");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Live_When_TheViewIsDroppedWhileTheLiveTextsLive_Then_ItIsCollected()
    {
        return AvaloniaUi.Run(async () =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var model = new LiveViewModel("alice", 1);
            var (view, styled, card) = CreateAndClose(model);
            model.SignedIn[0] = "bob";
            AvaloniaUi.Pump();

            for (var attempt = 0; attempt < 10 && (view.IsAlive || styled.IsAlive || card.IsAlive); attempt++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                await Task.Yield();
                AvaloniaUi.Pump();
            }

            view.IsAlive.Should().BeFalse();
            styled.IsAlive.Should().BeFalse();
            card.IsAlive.Should().BeFalse();
            var change = () => model.SignedIn[0] = "carol";
            change.Should().NotThrow();
            model.SignedIn.Text.Should().Be("Logget ind som carol");
        });
    }

    [Test]
    public Task Live_When_AUsageIsRemovedFromAControl_Then_TheControlStopsFollowingItsLiveTextAndKeepsItsOtherUsage()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var model = new LiveViewModel("alice", 1);
            var block = AvaloniaUi.Show(new TextBlock { DataContext = model });
            var text = block.Bind(TextBlock.TextProperty, Provide(block, new LocalizeExtension { Value = new ReflectionBinding("SignedIn") }));
            block.Bind(ToolTip.TipProperty, Provide(block, new LocalizeExtension { Value = new ReflectionBinding("SignedIn") }));
            AvaloniaUi.Pump();
            block.Text.Should().Be("Logget ind som alice");
            LiveTextSignal.GetSet(block)!.Count.Should().Be(2);

            text.Dispose();
            block.Text = "plain";
            model.SignedIn[0] = "bob";
            AvaloniaUi.Pump();
            var version = block.GetValue(LiveTextSignal.VersionProperty);
            model.SignedIn[0] = "carol";
            AvaloniaUi.Pump();
            model.SignedIn[0] = "dave";
            AvaloniaUi.Pump();

            block.Text.Should().Be("plain");
            ToolTip.GetTip(block).Should().Be("Logget ind som dave");
            LiveTextSignal.GetSet(block)!.Count.Should().Be(1);
            block.GetValue(LiveTextSignal.VersionProperty).Should().Be(version + 2);
            AvaloniaUi.Close(block);
        });
    }

    [Test]
    public Task Live_When_AUsageCannotShowALiveText_Then_ItsMultiBindingGetsNoExtraChildren()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            var block = new TextBlock();

            Provide(block, new LocalizeExtension("Hello {0}", "World") { Domain = LiveViewModel.Domain }).Bindings.Should().HaveCount(1);
            Provide(block, new PluralExtension("{0} file", "{0} files") { Count = new ReflectionBinding("Done"), Domain = LiveViewModel.Domain }).Bindings.Should().HaveCount(2);
            Provide(block, new LocalizeExtension { Value = new ReflectionBinding("UserName") }).Bindings.Should().HaveCount(4);
            Provide(block, new LocalizeExtension { Value = "Idle", Converter = JobProgressConverter.Instance }).Bindings.Should().HaveCount(3);
        });
    }

    [Test]
    public Task Live_When_TheLanguageChanges_Then_AUsageThatFollowsALiveTextTranslatesOnce()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var counters = new[] { new CountingConverter(), new CountingConverter() };
            var panel = ShowCounted(new LiveViewModel("alice", 2), counters);
            var versions = Versions(panel);
            Reset(counters);

            LanguageScope.Set("de");
            AvaloniaUi.Pump();

            // The Value, the Converter's result and an argument: the language signal translates each usage, the live text's own notice does not.
            Texts(panel).Should().Equal("Angemeldet als alice", "Angemeldet als alice", "2 Dateien", "Status: Angemeldet als alice");
            Calls(counters).Should().Equal(1, 1);
            Versions(panel).Should().Equal(versions);
            AvaloniaUi.Close(panel);
        });
    }

    [Test]
    public Task Live_When_TheLiveTextChangesWithoutALanguageChange_Then_AUsageThatFollowsItTranslatesOnce()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var counters = new[] { new CountingConverter(), new CountingConverter() };
            var model = new LiveViewModel("alice", 2);
            var panel = ShowCounted(model, counters);
            var versions = Versions(panel);
            Reset(counters);

            model.SignedIn[0] = "bob";
            AvaloniaUi.Pump();

            Texts(panel).Should().Equal("Logget ind som bob", "Logget ind som bob", "2 filer", "Tilstand: Logget ind som bob");
            Calls(counters).Should().Equal(1, 0);
            Versions(panel).Should().Equal(versions[0] + 1, versions[1] + 1, versions[2], versions[3] + 1);
            AvaloniaUi.Close(panel);
        });
    }

    [Test]
    public Task Live_When_TheLanguageAndTheLiveTextChangeOnOtherThreads_Then_TheControlEndsWithTheRightText()
    {
        return AvaloniaUi.Run(async () =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var model = new LiveViewModel("alice", 2);
            var panel = ShowCounted(model, new[] { new CountingConverter(), new CountingConverter() });

            // Guards the final text only: it does not control whether the language signal or the posted check runs first.
            await Task.Run(() =>
            {
                model.SignedIn[0] = "eve";
                LanguageScope.Set("de");
            });
            AvaloniaUi.Pump();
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
                AvaloniaUi.Pump();
            }

            await worker;
            AvaloniaUi.Pump();
            Texts(panel).Should().Equal("Angemeldet als user199", "Angemeldet als user199", "2 Dateien", "Status: Angemeldet als user199");
            AvaloniaUi.Close(panel);
        });
    }

    [Test]
    public Task Live_When_TheLiveTextIsFromAnotherManager_Then_ItsLanguageChangeUpdatesTheControl()
    {
        return AvaloniaUi.Run(() =>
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
            var counters = new[] { new CountingConverter(), new CountingConverter() };
            var panel = ShowCounted(new LiveViewModel("alice", 2) { SignedIn = signedIn }, counters);
            Reset(counters);

            other.Culture = CultureInfo.GetCultureInfo("de");
            AvaloniaUi.Pump();

            Texts(panel).Should().Equal("Angemeldet als alice", "Angemeldet als alice", "2 filer", "Tilstand: Angemeldet als alice");
            Calls(counters).Should().Equal(1, 0);

            Reset(counters);
            LanguageScope.Set("en");
            AvaloniaUi.Pump();

            Texts(panel).Should().Equal("Angemeldet als alice", "Angemeldet als alice", "2 files", "Status: Angemeldet als alice");
            Calls(counters).Should().Equal(1, 1);
            AvaloniaUi.Close(panel);
        });
    }

    [Test]
    public Task Live_When_TheLanguageChangesAndTwoUsagesOnOneControlFollowLiveTexts_Then_EachTranslatesOnce()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var counters = new[] { new CountingConverter(), new CountingConverter() };
            var model = new LiveViewModel("alice", 2);
            var block = AvaloniaUi.Show(new TextBlock { DataContext = model });
            block.Bind(TextBlock.TextProperty, Provide(block, new LocalizeExtension { Value = new ReflectionBinding("SignedIn"), Converter = counters[0] }));
            block.Bind(ToolTip.TipProperty, Provide(block, new LocalizeExtension { Value = new ReflectionBinding("Job"), Converter = counters[1] }));
            AvaloniaUi.Pump();
            var version = block.GetValue(LiveTextSignal.VersionProperty);
            Reset(counters);

            LanguageScope.Set("de");
            AvaloniaUi.Pump();

            block.Text.Should().Be("Angemeldet als alice");
            ToolTip.GetTip(block).Should().Be("2 Dateien");
            Calls(counters).Should().Equal(1, 1);
            block.GetValue(LiveTextSignal.VersionProperty).Should().Be(version);

            model.SignedIn[0] = "bob";
            model.Job.Progress.Count = 3;
            AvaloniaUi.Pump();
            block.Text.Should().Be("Angemeldet als bob");
            ToolTip.GetTip(block).Should().Be("3 Dateien");
            AvaloniaUi.Close(block);
        });
    }

    private static StackPanel ShowCounted(LiveViewModel model, CountingConverter[] counters)
    {
        // A live text as the Value, as the Value through a counting Converter, as the counting Converter's result, and as an argument.
        var blocks = new[] { new TextBlock(), new TextBlock(), new TextBlock(), new TextBlock() };
        var panel = new StackPanel { DataContext = model };
        panel.Children.AddRange(blocks);
        AvaloniaUi.Show(panel);
        blocks[0].Bind(TextBlock.TextProperty, Provide(blocks[0], new LocalizeExtension { Value = new ReflectionBinding("SignedIn") }));
        blocks[1].Bind(TextBlock.TextProperty, Provide(blocks[1], new LocalizeExtension { Value = new ReflectionBinding("SignedIn"), Converter = counters[0] }));
        blocks[2].Bind(TextBlock.TextProperty, Provide(blocks[2], new LocalizeExtension { Value = new ReflectionBinding("Job"), Converter = counters[1] }));
        blocks[3].Bind(TextBlock.TextProperty, Provide(blocks[3], new LocalizeExtension("Status: {0}", new ReflectionBinding("SignedIn")) { Domain = LiveViewModel.Domain }));
        AvaloniaUi.Pump();
        return panel;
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
        return panel.Children.OfType<TextBlock>().Select(x => x.GetValue(LiveTextSignal.VersionProperty)).ToArray();
    }

    private static string?[] Texts(StackPanel panel)
    {
        return panel.Children.OfType<TextBlock>().Select(x => x.Text).ToArray();
    }

    private static MultiBinding Provide(TextBlock block, global::Avalonia.Markup.Xaml.MarkupExtension extension)
    {
        return extension.ProvideValue(new TestServiceProvider(block, TextBlock.TextProperty)).Should().BeOfType<MultiBinding>().Subject;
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
    private static (WeakReference View, WeakReference Styled, WeakReference Card) CreateAndClose(LiveViewModel model)
    {
        // The model and its live texts live on: they must not keep the view alive.
        var view = AvaloniaUi.Show(new LiveView { DataContext = model });
        Texts(view)[0].Should().Be("Logget ind som alice");
        LiveTextSignal.GetSet(view.Signed)!.Count.Should().Be(1);
        var result = (new WeakReference(view), new WeakReference(view.Styled), new WeakReference(view.Templated));
        AvaloniaUi.Close(view);
        return result;
    }

    private static string?[] Texts(LiveView view)
    {
        return new[] { view.Signed.Text, view.Status.Text, view.Progress.Text, view.Argument.Text, view.Positional.Text, view.Styled.Text, Templated(view) };
    }

    private static string? Templated(LiveView view)
    {
        return view.Templated.GetVisualDescendants().OfType<TextBlock>().Single().Text;
    }

    private static string?[] Rows(LiveView view)
    {
        return view.Rows.GetVisualDescendants().OfType<TextBlock>().Where(x => x.Classes.Contains("row")).Select(x => x.Text).ToArray();
    }
}
