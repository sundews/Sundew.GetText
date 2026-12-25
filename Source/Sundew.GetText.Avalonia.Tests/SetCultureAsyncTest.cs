// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SetCultureAsyncTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::Avalonia.Threading;
using Sundew.Base.Notifications;
using Sundew.GetText.Avalonia.Tests.Infrastructure;
using Sundew.GetText.Avalonia.Tests.Views;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// <see cref="LocalizationManager.SetCultureAsync"/> on Avalonia's dispatcher.
/// </summary>
[NotInParallel]
public class SetCultureAsyncTest
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Test]
    public Task SetCultureAsync_When_CalledOnTheUiThread_Then_TheXamlSwitchesAtOnceAndSubscribersAndCallerContinueOnTheUiThread()
    {
        return AvaloniaUi.Run(async () =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var view = AvaloniaUi.Show(new LanguageCommandsView { DataContext = new LanguageCommands() });
            view.Open.Text.Should().Be("Åbn");
            Dispatcher.UIThread.CheckAccess().Should().BeTrue();
            var uiThread = Environment.CurrentManagedThreadId;
            var owner = new Owner();
            using var subscriptions = owner.TargetSubscriptions.AsDisposable();
            var order = new List<string>();
            LocalizationManager.Default.LocalizationInvalidated.Subscribe(async (_, _, _) => await Work("first"), owner);
            LocalizationManager.Default.LocalizationInvalidated.Subscribe(async (_, _, _) => await Work("second"), owner);
            LocalizationManager.Default.LanguageChanged.Subscribe(async (_, _, _) => await Work("third"), owner);

            var task = LocalizationManager.Default.SetCultureAsync(CultureInfo.GetCultureInfo("de"));

            order.Should().Equal("first: Öffnen", "second: Öffnen", "third: Öffnen");
            view.Open.Text.Should().Be("Öffnen");
            task.IsCompleted.Should().BeFalse();
            await task;
            Environment.CurrentManagedThreadId.Should().Be(uiThread);
            Dispatcher.UIThread.CheckAccess().Should().BeTrue();
            order.Skip(3).Should().BeEquivalentTo("first done", "second done", "third done");
            AvaloniaUi.Close(view);

            async Task Work(string name)
            {
                // Reading the control throws on any other thread.
                order.Add(name + ": " + view.Open.Text);
                await Task.Run(() => Thread.Sleep(20));
                Environment.CurrentManagedThreadId.Should().Be(uiThread);
                view.Open.Tag = name;
                order.Add(name + " done");
            }
        }).WaitAsync(Timeout);
    }

    [Test]
    public Task MenuCommand_When_ItAwaitsTheChange_Then_ItSavesTheLanguageOnTheUiThreadAfterTheSubscribers()
    {
        return AvaloniaUi.Run(async () =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var commands = new LanguageCommands();
            var view = AvaloniaUi.Show(new LanguageCommandsView { DataContext = commands });
            var uiThread = Environment.CurrentManagedThreadId;
            var owner = new Owner();
            using var subscriptions = owner.TargetSubscriptions.AsDisposable();
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            LocalizationManager.Default.LanguageChanged.Subscribe(
                async (changed, _, _) =>
                {
                    await gate.Task;
                    commands.Record("loaded " + changed.Culture.Name);
                },
                owner);

            view.German.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            AvaloniaUi.Pump();

            view.Open.Text.Should().Be("Öffnen");
            commands.Log.Should().BeEmpty("the subscriber still works");
            gate.SetResult();
            await commands.LastRun;
            commands.Log.Should().Equal(("loaded de", uiThread), ("saved de", uiThread));
            AvaloniaUi.Close(view);
        }).WaitAsync(Timeout);
    }

    [Test]
    public Task MenuCommand_When_TheCommandOfAnEarlierChoiceEndsLast_Then_OnlyTheCurrentLanguageIsSaved()
    {
        return AvaloniaUi.Run(async () =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = RegisterCatalogs();
            var commands = new LanguageCommands();
            var view = AvaloniaUi.Show(new LanguageCommandsView { DataContext = commands });
            var uiThread = Environment.CurrentManagedThreadId;
            var owner = new Owner();
            using var subscriptions = owner.TargetSubscriptions.AsDisposable();
            var gates = new Dictionary<string, TaskCompletionSource>
            {
                ["de"] = new(TaskCreationOptions.RunContinuationsAsynchronously), ["da"] = new(TaskCreationOptions.RunContinuationsAsynchronously),
            };
            LocalizationManager.Default.LanguageChanged.Subscribe(async (changed, _, _) => await gates[changed.Culture.Name].Task, owner);

            view.German.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            var german = commands.LastRun;
            view.Danish.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            var danish = commands.LastRun;
            gates["da"].SetResult();
            await danish;
            german.IsCompleted.Should().BeFalse();
            gates["de"].SetResult();
            await german;

            view.Open.Text.Should().Be("Åbn");
            commands.Log.Should().Equal(("saved da", uiThread));
            AvaloniaUi.Close(view);
        }).WaitAsync(Timeout);
    }

    [Test]
    public Task MenuCommand_When_TheUICultureIsSynchronized_Then_OnlyACommandThatIsNotAsyncChangesItForTheUiThread()
    {
        return AvaloniaUi.Run(async () =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var commands = new LanguageCommands();
            var view = AvaloniaUi.Show(new LanguageCommandsView { DataContext = commands });
            var uiCulture = CultureInfo.CurrentUICulture;
            var defaultUICulture = CultureInfo.DefaultThreadCurrentUICulture;
            LocalizationManager.Default.SynchronizeUICulture = true;
            try
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("da");

                view.German.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                view.Open.Text.Should().Be("Öffnen");
                CultureInfo.CurrentUICulture.Name.Should().Be("da");
                CultureInfo.DefaultThreadCurrentUICulture!.Name.Should().Be("de");
                await commands.LastRun;

                LocalizationManager.Default.Culture = CultureInfo.GetCultureInfo("da");
                view.GermanUICulture.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                view.Open.Text.Should().Be("Öffnen");
                CultureInfo.CurrentUICulture.Name.Should().Be("de");
                await commands.LastRun;
                commands.Log.Select(x => x.Entry).Should().Equal("saved de", "saved de");
            }
            finally
            {
                LocalizationManager.Default.SynchronizeUICulture = false;
                CultureInfo.CurrentUICulture = uiCulture;
                CultureInfo.DefaultThreadCurrentUICulture = defaultUICulture;
            }

            AvaloniaUi.Close(view);
        }).WaitAsync(Timeout);
    }

    [Test]
    public Task SetCultureAsync_When_CalledOnAnotherThread_Then_ItDoesNotWaitForTheXamlOfTheUiThread()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            var view = AvaloniaUi.Show(new LanguageCommandsView { DataContext = new LanguageCommands() });

            // Blocks the UI thread on purpose: the change on the other thread completes all the same.
            Task.Run(() => LocalizationManager.Default.SetCultureAsync(CultureInfo.GetCultureInfo("de"))).Wait(Timeout).Should().BeTrue();

            view.Open.Text.Should().Be("Åbn");
            AvaloniaUi.Pump();
            view.Open.Text.Should().Be("Öffnen");
            AvaloniaUi.Close(view);
        }).WaitAsync(Timeout);
    }

    private static IDisposable RegisterCatalogs()
    {
        return LocalizationManager.RegisterCatalogs("AvCommands", new DictionaryCatalogSource().Add("da", "Open", "Åbn").Add("de", "Open", "Öffnen"));
    }

    private sealed class Owner : INotificationOwner
    {
        public Subscriptions TargetSubscriptions { get; } = new();
    }
}
