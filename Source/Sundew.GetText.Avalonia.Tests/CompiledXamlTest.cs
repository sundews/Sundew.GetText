// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CompiledXamlTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests;

using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AwesomeAssertions;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Documents;
using global::Avalonia.Data;
using global::Avalonia.VisualTree;
using Sundew.GetText.Avalonia.Tests.Infrastructure;
using Sundew.GetText.Avalonia.Tests.Views;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// {sgt:Localize} and {sgt:Plural} in compiled XAML (compiled bindings, x:DataType), as an application writes them.
/// </summary>
[NotInParallel]
public class CompiledXamlTest
{
    [Test]
    public Task Localize_When_TheLanguageChanges_Then_EveryPlainTextFollows()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = TestCatalogs.Register();
            var view = AvaloniaUi.Show(new TextsView { DataContext = new ViewModel() });

            Texts(view).Should().Equal("Open", "Open", "Open", "Signed in as", "Save", "Save", "Search", "Cancel", "Cancel");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();

            Texts(view).Should().Equal("Åbn", "Åbn...", "Open", "Logget ind som", "Gem", "Gem", "Søg", "Annuller", "Annuller");
            LanguageScope.Set("de");
            AvaloniaUi.Pump();

            view.Plain.Text.Should().Be("Öffnen");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Localize_When_ArgumentsAreBound_Then_TheyAreFormattedAndFollowTheValuesAndTheLanguage()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = TestCatalogs.Register();
            var model = new ViewModel { UserName = "Carol", Balance = 1234.5m, Done = 2, Total = 7, FileCount = 3 };
            var view = AvaloniaUi.Show(new TextsView { DataContext = model });

            view.Signed.Text.Should().Be("Signed in as Carol");
            view.Balance.Text.Should().Be("Balance: 1,234.50");
            view.Constant.Text.Should().Be("Signed in as Carol");
            view.TwoPositional.Text.Should().Be("Carol has 1,234.50");
            view.Named.Text.Should().Be("2 of 7 files");
            view.Reversed.Text.Should().Be("2 of 7 files");
            view.ArgInline.Text.Should().Be("Carol has 3 files");
            view.ArgElement.Text.Should().Be("Carol has 3 files");
            view.ElementArguments.Text.Should().Be("Carol has 3.0 files");
            view.Unnamed.Text.Should().Be("Carol signed in");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();

            view.Signed.Text.Should().Be("Logget ind som Carol");
            view.Balance.Text.Should().Be("Balance: 1.234,50", "the pattern has no Danish msgstr, but the number is formatted again");
            view.TwoPositional.Text.Should().Be("Carol har 1.234,50");
            view.Named.Text.Should().Be("7 filer, 2 færdige");
            view.Reversed.Text.Should().Be("7 filer, 2 færdige");
            view.ArgInline.Text.Should().Be("3 filer tilhører Carol");
            view.ArgElement.Text.Should().Be("3 filer tilhører Carol");
            view.ElementArguments.Text.Should().Be("Carol har 3,0 filer");
            model.UserName = "Dave";
            model.Done = 5;
            AvaloniaUi.Pump();

            view.Signed.Text.Should().Be("Logget ind som Dave");
            view.Named.Text.Should().Be("7 filer, 5 færdige");
            LanguageScope.Set("en");
            AvaloniaUi.Pump();

            view.Balance.Text.Should().Be("Balance: 1,234.50");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Localize_When_TheValueIsAnEnumOrAText_Then_ItIsTranslatedInItsContext()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = TestCatalogs.Register();
            var model = new ViewModel { State = JobState.InProgress, UserName = "Carol" };
            var view = AvaloniaUi.Show(new TextsView { DataContext = model });

            view.Enum.Text.Should().Be("In progress");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();

            view.Enum.Text.Should().Be("I gang");
            view.EnumShort.Text.Should().Be("Igang");
            view.EnumFormat.Text.Should().Be("Status: I gang");
            view.ValueText.Text.Should().Be("Karoline");
            model.State = JobState.Idle;
            AvaloniaUi.Pump();

            view.Enum.Text.Should().Be("Idle");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Plural_When_TheCountChanges_Then_TheFormFollowsItAndTheLanguage()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = TestCatalogs.Register();
            var model = new ViewModel { FileCount = 1, Done = 1, Total = 1 };
            var view = AvaloniaUi.Show(new TextsView { DataContext = model });

            view.Files.Text.Should().Be("1 file");
            view.CountTotal.Text.Should().Be("1 of 1 file");
            view.NamedCount.Text.Should().Be("1 file");
            view.ConstantCount.Text.Should().Be("2 files");
            model.FileCount = 5;
            model.Total = 10;
            AvaloniaUi.Pump();

            view.Files.Text.Should().Be("5 files");
            view.CountTotal.Text.Should().Be("1 of 10 files");
            view.NamedCount.Text.Should().Be("5 files");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();

            view.Files.Text.Should().Be("5 filer");
            view.CountTotal.Text.Should().Be("1 af 10 filer");
            view.NamedCount.Text.Should().Be("5 filer");
            view.ConstantCount.Text.Should().Be("2 filer");
            view.PluralContext.Text.Should().Be("5 diskfiler");
            model.FileCount = 1;
            AvaloniaUi.Pump();

            view.Files.Text.Should().Be("1 fil");
            view.PluralContext.Text.Should().Be("1 diskfil");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Localize_When_NestedAsAPositionalArgument_Then_TheInnerTextIsLiveToo()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = TestCatalogs.Register();
            var view = AvaloniaUi.Show(new TextsView { DataContext = new ViewModel { UserName = "Carol" } });

            view.Nested.Text.Should().Be("Open: Carol");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();

            view.Nested.Text.Should().Be("Carol: Åbn");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Localize_When_TheSourceOfABinding_Then_TheLiveTextIsBoundOneWayAndKeptAlive()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = TestCatalogs.Register();
            var view = AvaloniaUi.Show(new TextsView { DataContext = new ViewModel() });

            view.Source.Text.Should().Be("Open");
            view.SourceBox.Text.Should().Be("Open");
            for (var attempt = 0; attempt < 3; attempt++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            LanguageScope.Set("da");
            AvaloniaUi.Pump();

            view.Source.Text.Should().Be("Åbn");
            view.SourceBox.Text.Should().Be("Åbn");
            view.SourceBox.Text = "Typed";
            AvaloniaUi.Pump();
            LanguageScope.Set("de");
            AvaloniaUi.Pump();

            view.Source.Text.Should().Be("Öffnen");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Localize_When_TheSourceOfABindingHasConstants_Then_TheyAreFormattedAndFollowTheLanguage()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = TestCatalogs.Register();
            using var trace = new TraceRecorder("Mode=TwoWay");
            var view = AvaloniaUi.Show(new TextsView { DataContext = new ViewModel() });

            SourceTexts(view).Should().Equal("Signed in as Carol", "Signed in as Carol", "Carol signed in", "2 of 5 files", "Carol", "Open", "2 files", "Signed in as Carol");
            view.SourceTwoWay.Text.Should().Be("Open");
            trace.Messages.Should().ContainSingle();
            for (var attempt = 0; attempt < 3; attempt++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            LanguageScope.Set("da");
            AvaloniaUi.Pump();

            SourceTexts(view).Should().Equal("Logget ind som Carol", "Logget ind som Carol", "Carol er logget ind", "2 af 5 filer", "Karoline", "Åbn", "2 filer", "Logget ind som Carol");
            view.SourceTwoWay.Text.Should().Be("Åbn");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Localize_When_InStyleSetters_Then_EachStyledControlIsLive()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = TestCatalogs.Register();
            var model = new ViewModel { UserName = "Carol" };
            var view = AvaloniaUi.Show(new TemplatesView { DataContext = model });

            view.Styled1.Text.Should().Be("Save");
            view.Styled2.Text.Should().Be("Save");
            view.StyledSigned.Text.Should().Be("Signed in as Carol");
            LanguageScope.Set("da");
            model.UserName = "Dave";
            AvaloniaUi.Pump();

            view.Styled1.Text.Should().Be("Gem");
            view.Styled2.Text.Should().Be("Gem");
            view.StyledSigned.Text.Should().Be("Logget ind som Dave");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Localize_When_InADataTemplate_Then_EveryRowIsLive()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = TestCatalogs.Register();
            var view = AvaloniaUi.Show(new TemplatesView { DataContext = new ViewModel() });

            Classed(view.Rows, "row").Should().Equal("Row Alpha", "Row Beta");
            Classed(view.Rows, "unnamed").Should().Equal("Unnamed", "Unnamed");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();

            Classed(view.Rows, "row").Should().Equal("Række Alpha", "Række Beta");
            Classed(view.Rows, "unnamed").Should().Equal("Unavngivet", "Unavngivet");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Localize_When_InAControlTemplate_Then_ItIsLiveAndAStyleTriggerOverridesIt()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = TestCatalogs.Register();
            var view = AvaloniaUi.Show(new TemplatesView { DataContext = new ViewModel() });

            Parts(view.PlainCard).Should().Equal("Open", "4 files", "3 files");
            Parts(view.HotCard).Should().Equal("OVERRIDE", "OVERRIDE", "OVERRIDE");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();

            Parts(view.PlainCard).Should().Equal("Åbn", "4 filer", "3 filer");
            Parts(view.HotCard).Should().Equal("OVERRIDE", "OVERRIDE", "OVERRIDE");
            view.HotCard.Classes.Remove("hot");
            view.PlainCard.Tag = "5";
            AvaloniaUi.Pump();

            Parts(view.HotCard).Should().Equal("Åbn", "4 filer", "3 filer");
            Parts(view.PlainCard).Should().Equal("Åbn", "5 filer", "3 filer");
            for (var attempt = 0; attempt < 3; attempt++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            LanguageScope.Set("en");
            AvaloniaUi.Pump();

            Parts(view.PlainCard).Should().Equal("Open", "5 files", "3 files");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Plural_When_ATemplateBindingCounts_Then_TheFormFollowsTheTemplatedParent()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = TestCatalogs.Register();
            var view = AvaloniaUi.Show(new TemplatesView { DataContext = new ViewModel() });

            Parts(view.CountCard).Should().Equal("1 file", "1 file");
            view.CountCard.FileCount = 3;
            AvaloniaUi.Pump();
            Parts(view.CountCard).Should().Equal("3 files", "3 files");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();
            Parts(view.CountCard).Should().Equal("3 filer", "3 filer");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Plural_When_InAStyleSetter_Then_EachStyledControlShowsTheNullTextUntilItsCountIsSet()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = TestCatalogs.Register();
            var view = AvaloniaUi.Show(new TemplatesView { DataContext = new ViewModel() });
            var first = new ViewModel();
            var second = new ViewModel { Amount = 3 };
            view.StyledFiles1.DataContext = first;
            view.StyledFiles2.DataContext = second;
            AvaloniaUi.Pump();

            Classed(view, "files").Should().Equal("No files yet", "3 files");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();
            Classed(view, "files").Should().Equal("Ingen filer endnu", "3 filer");
            first.Amount = 1;
            second.Amount = null;
            AvaloniaUi.Pump();
            Classed(view, "files").Should().Equal("1 fil", "Ingen filer endnu");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Plural_When_InADataTemplate_Then_EachRowShowsTheNullTextOrItsCount()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = TestCatalogs.Register();
            var view = AvaloniaUi.Show(new TemplatesView { DataContext = new ViewModel() });

            Classed(view.Rows, "rowfiles").Should().Equal("No files yet", "2 files");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();

            Classed(view.Rows, "rowfiles").Should().Equal("Ingen filer endnu", "2 filer");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Plural_When_TheNullTextIsOnlyACarriageReturn_Then_ItIsKeptAsWritten()
    {
        // What sgx extracts for Avalonia (XamlExtractorTest): only WPF drops a carriage return of a property value.
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            var view = AvaloniaUi.Show(new TemplatesView { DataContext = new ViewModel() });

            view.CarriageReturnNullText.Text.Should().Be("\r");
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Localize_When_TheViewIsClosedAndDropped_Then_ItIsCollected()
    {
        return AvaloniaUi.Run(async () =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = TestCatalogs.Register();
            var views = CreateAndClose();
            LanguageScope.Set("da");
            AvaloniaUi.Pump();

            for (var attempt = 0; attempt < 10 && views.Any(x => x.IsAlive); attempt++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                await Task.Yield();
                AvaloniaUi.Pump();
            }

            views.Select(x => x.IsAlive).Should().AllBeEquivalentTo(false);
            LanguageScope.Set("en");
            AvaloniaUi.Pump();
        });
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] CreateAndClose()
    {
        var texts = AvaloniaUi.Show(new TextsView { DataContext = new ViewModel { UserName = "Carol", FileCount = 2 } });
        var templates = AvaloniaUi.Show(new TemplatesView { DataContext = new ViewModel { UserName = "Carol" } });
        var result = new[] { new WeakReference(texts), new WeakReference(templates), new WeakReference(templates.PlainCard) };
        AvaloniaUi.Close(texts);
        AvaloniaUi.Close(templates);
        return result;
    }

    private static string?[] Texts(TextsView view)
    {
        return
        [
            view.Plain.Text,
            view.Menu.Text,
            view.OtherDomain.Text,
            ((Run)view.RunHost.Inlines![0]).Text,
            ToolTip.GetTip(view.Tip) as string,
            AutomationProperties.GetName(view.Tip),
            view.Search.PlaceholderText,
            view.ElementFull.Text,
            view.ElementShort.Text,
        ];
    }

    private static string?[] Classed(Control root, string className)
    {
        return root.GetVisualDescendants().OfType<TextBlock>().Where(x => x.Classes.Contains(className)).Select(x => x.Text).ToArray();
    }

    private static string?[] Parts(Card card)
    {
        return card.GetVisualDescendants().OfType<TextBlock>().Select(x => x.Text).ToArray();
    }

    private static string?[] SourceTexts(TextsView view)
    {
        return new[] { view.SourceConstant, view.SourceArgument, view.SourceArg, view.SourcePlural, view.SourceValue, view.SourceDataType, view.SourcePluralDataType, view.SourceConstantDataType }
            .Select(x => x.Text)
            .ToArray();
    }
}
