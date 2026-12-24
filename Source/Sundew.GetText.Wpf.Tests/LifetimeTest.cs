// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LifetimeTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Data;
using AwesomeAssertions;
using Sundew.GetText.Wpf.Tests.Infrastructure;
using TUnit.Core;
using TUnit.Core.Executors;

/// <summary>
/// An element that is dropped is collected with its live texts: the manager holds them weakly.
/// </summary>
[NotInParallel]
[TestExecutor<STAThreadExecutor>]
public class LifetimeTest
{
    [Test]
    public async Task Localize_When_TheElementIsDropped_Then_ItAndItsLiveTextAreCollected()
    {
        using var language = new LanguageScope("en");
        var (element, text, other) = Create();
        await WpfXaml.Pump();
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        for (var attempt = 0; attempt < 5 && (element.IsAlive || text.IsAlive || other.IsAlive); attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            await WpfXaml.Pump();
        }

        element.IsAlive.Should().BeFalse();
        text.IsAlive.Should().BeFalse();
        other.IsAlive.Should().BeFalse();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Element, WeakReference Text, WeakReference Other) Create()
    {
        var panel = WpfXaml.Parse<StackPanel>("""<StackPanel><TextBlock Text="{sgt:Localize Open, Domain=WpfLifetime}" /><TextBlock Text="{sgt:Localize '{}{0} files', {Binding Done}, Domain=WpfLifetime}" /><TextBlock Text="{sgt:Localize 'In {0} {1} {2}', {sgt:Localize Open, Domain=WpfLifetime}, {sgt:Localize '{}{0} files', 3, Domain=WpfLifetime}, Argument2={sgt:Localize '{}{0} files', {Binding Done}, Domain=WpfLifetime}, Domain=WpfLifetime}" /></StackPanel>""");
        panel.DataContext = new ViewModel { Done = 3 };
        var text = BindingOperations.GetBinding(panel.Children[0], TextBlock.TextProperty)!.Source;
        text.Should().BeOfType<LocalizedText>();
        return (new WeakReference(panel), new WeakReference(text), new WeakReference(panel.Children[1]));
    }
}
