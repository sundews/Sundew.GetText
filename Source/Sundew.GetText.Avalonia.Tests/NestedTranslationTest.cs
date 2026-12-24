// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NestedTranslationTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests;

using System;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using global::Avalonia.Controls;
using Sundew.GetText.Avalonia.Tests.Infrastructure;
using Sundew.GetText.Avalonia.Tests.Views;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// A {sgt:Localize} or {sgt:Plural} that is an argument of another one: with bindings, constants or no arguments of its own, in every
/// form an argument can be written in, it follows its bindings and the language.
/// </summary>
[NotInParallel]
public class NestedTranslationTest
{
    [Test]
    public Task Localize_When_ANestedPluralIsBound_Then_EveryFormFollowsItsBindingAndTheLanguage()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = Register();
            var model = new ViewModel { FileCount = 1 };
            var view = AvaloniaUi.Show(new NestedView { DataContext = model });

            Texts(view.Bound).Should().Equal(Enumerable.Repeat("In 1 file", 11));
            model.FileCount = 2;
            AvaloniaUi.Pump();
            Texts(view.Bound).Should().Equal(Enumerable.Repeat("In 2 files", 11));
            LanguageScope.Set("da");
            AvaloniaUi.Pump();

            Texts(view.Bound).Should().Equal(Enumerable.Repeat("I 2 filer", 11));
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Localize_When_NestedWithoutBindingsInTheSourceOfABinding_Then_EveryFormFollowsTheLanguage()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = Register();
            using var trace = new TraceRecorder("SGT3016");
            var view = AvaloniaUi.Show(new NestedView());

            AssertSources(view, "In Name", "In Hi Carol", "In 2 files", "In Hi 2 files");
            for (var attempt = 0; attempt < 3; attempt++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            LanguageScope.Set("da");
            AvaloniaUi.Pump();

            AssertSources(view, "I Navn", "I Hej Carol", "I 2 filer", "I Hej 2 filer");
            trace.Messages.Should().HaveCount(4, "only the four texts with a bound value cannot show it");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Localize_When_NestedWithABindingInTheSourceOfABinding_Then_ItShowsWithoutTheValueAndFollowsTheLanguage()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = Register();
            var view = AvaloniaUi.Show(new NestedView { DataContext = new ViewModel { UserName = "Eve" } });

            Texts(view.SourceBound).Should().Equal(Enumerable.Repeat("In Hi ", 4));
            LanguageScope.Set("da");
            AvaloniaUi.Pump();

            Texts(view.SourceBound).Should().Equal(Enumerable.Repeat("I Hej ", 4));
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Localize_When_NestedInAPlainProperty_Then_BothAreTranslatedOnce()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = Register();
            var view = AvaloniaUi.Show(new NestedView());

            LanguageScope.Set("da");
            AvaloniaUi.Pump();

            view.Captions.Children.Cast<PlainCard>().Select(x => x.Caption).Should().Equal(Enumerable.Repeat("In Hi Carol", 4));
            AvaloniaUi.Close(view);
        });
    }

    private static void AssertSources(NestedView view, string name, string constant, string plural, string deep)
    {
        Texts(view.SourceNames).Should().Equal(Enumerable.Repeat(name, 5));
        Texts(view.SourceConstants).Should().Equal(Enumerable.Repeat(constant, 5));
        Texts(view.SourceNamedConstants).Should().Equal(Enumerable.Repeat(constant, 5));
        Texts(view.SourcePlurals).Should().Equal(Enumerable.Repeat(plural, 5));
        Texts(view.SourceDeep).Should().Equal(Enumerable.Repeat(deep, 5));
    }

    private static IDisposable Register()
    {
        return LocalizationManager.RegisterCatalogs("AvNest", new DictionaryCatalogSource()
            .Add("da", "In {0}", "I {0}")
            .Add("da", "In {What}", "I {What}")
            .Add("da", "Hi {0}", "Hej {0}")
            .Add("da", "Name", "Navn")
            .Add("da", "{0} file", "{0} fil", "{0} filer")
            .Add("da", "{FileCount} file", "{FileCount} fil", "{FileCount} filer"));
    }

    private static string?[] Texts(Panel panel)
    {
        return panel.Children.Cast<TextBlock>().Select(x => x.Text).ToArray();
    }
}
