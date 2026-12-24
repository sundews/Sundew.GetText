// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NamesTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests;

using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using global::Avalonia.Data;
using Sundew.GetText.Avalonia.Tests.Infrastructure;
using Sundew.GetText.Avalonia.Tests.Views;
using Sundew.GetText.Internal;
using TUnit.Core;

/// <summary>
/// The names that compiled bindings give their arguments, which are the ones of the path as written in XAML.
/// </summary>
[NotInParallel]
public class NamesTest
{
    [Test]
    public Task Localize_When_TheCompiledPathStreams_Then_ItIsNamedByTheMemberBeforeTheStreamOperator()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            var view = AvaloniaUi.Show(new NamesView { DataContext = new ViewModel { Total = 7 } });
            AvaloniaUi.Pump();

            view.OfTask.Text.Should().Be("Reading Dune");
            view.OfObservable.Text.Should().Be("3 percent read");
            view.AfterTask.Text.Should().Be("7 pages in all");
            view.Counted.Text.Should().Be("3 pages read");
            view.CountedByArg.Text.Should().Be("3 pages to go");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Localize_When_ThePathToALiveTextIsWritten_Then_ItIsNamedByItAndFollowsTheLanguage()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = TestCatalogs.Register();
            var view = AvaloniaUi.Show(new NamesView { DataContext = new ViewModel() });

            view.OfLiveText.Text.Should().Be("Carol is open");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();
            view.OfLiveText.Text.Should().Be("Karoline is open");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task CompiledPathText_When_ThePathIsCompiled_Then_ItsNameIsTheOneOfThePathAsWritten()
    {
        return AvaloniaUi.Run(() =>
        {
            var probes = new NamesView().Probes.Children.Cast<PathProbe>().ToList();

            probes.Should().HaveCountGreaterThan(15);
            foreach (var probe in probes)
            {
                var text = CompiledPathText.Get(((CompiledBinding)probe.Binding!).Path);

                BindingPathName.DeriveAvalonia(text, out _).Should().Be(BindingPathName.DeriveAvalonia(probe.Written, out _), "the path {0} is printed as {1}", probe.Written, text);
            }
        });
    }
}
