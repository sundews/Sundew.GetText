// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProvideValueTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using global::Avalonia.Styling;
using Sundew.GetText.Avalonia.Tests.Infrastructure;
using Sundew.GetText.Internal;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// What ProvideValue returns for each kind of target, and the rules a XAML file cannot show (Avalonia has no AOT-safe run time XAML loader).
/// </summary>
[NotInParallel]
public class ProvideValueTest
{
    [Test]
    public Task ProvideValue_When_ThereIsNoTarget_Then_TheCurrentTextIsReturned()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = LocalizationManager.RegisterCatalogs("AvCode", new DictionaryCatalogSource().Add("da", "Open", "Åbn"));

            new LocalizeExtension("Open") { Domain = "AvCode" }.ProvideValue(new TestServiceProvider(null, null)).Should().Be("Åbn");
        });
    }

    [Test]
    public Task ProvideValue_When_TheTargetIsAnAvaloniaProperty_Then_APlainTextIsBoundToItsLiveText()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = LocalizationManager.RegisterCatalogs("AvCode", new DictionaryCatalogSource().Add("da", "Open", "Åbn"));
            var block = new TextBlock();

            var value = new LocalizeExtension("Open") { Domain = "AvCode" }.ProvideValue(new TestServiceProvider(block, TextBlock.TextProperty));
            block.Bind(TextBlock.TextProperty, (BindingBase)value);
            AvaloniaUi.Pump();

            value.Should().BeAssignableTo<BindingBase>().And.NotBeOfType<MultiBinding>();
            block.Text.Should().Be("Open");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();
            block.Text.Should().Be("Åbn");
        });
    }

    [Test]
    public Task ProvideValue_When_ItRunsInsideAScope_Then_TheTextFollowsTheManagerOfTheScope()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = LocalizationManager.RegisterCatalogs("AvScope", new DictionaryCatalogSource().Add("da", "Open", "Åbn").Add("de", "Open", "Öffnen"));
            var danish = new LocalizationManager(CultureInfo.GetCultureInfo("da"));
            var scoped = new TextBlock();
            var outside = new TextBlock();
            using (danish.Use())
            {
                scoped.Bind(TextBlock.TextProperty, (BindingBase)new LocalizeExtension("Open") { Domain = "AvScope" }.ProvideValue(new TestServiceProvider(scoped, TextBlock.TextProperty)));
            }

            outside.Bind(TextBlock.TextProperty, (BindingBase)new LocalizeExtension("Open") { Domain = "AvScope" }.ProvideValue(new TestServiceProvider(outside, TextBlock.TextProperty)));
            AvaloniaUi.Pump();

            scoped.Text.Should().Be("Åbn");
            outside.Text.Should().Be("Open");
            danish.Culture = CultureInfo.GetCultureInfo("de");
            AvaloniaUi.Pump();
            scoped.Text.Should().Be("Öffnen");
            outside.Text.Should().Be("Open");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();
            scoped.Text.Should().Be("Öffnen");
            outside.Text.Should().Be("Åbn");
        });
    }

    [Test]
    public Task ProvideValue_When_TheTargetIsASetter_Then_TheBindingIsReturnedForEachStyledControl()
    {
        return AvaloniaUi.Run(() =>
        {
            var setter = new Setter();

            new LocalizeExtension("Open").ProvideValue(new TestServiceProvider(setter, null)).Should().BeAssignableTo<BindingBase>();
            new LocalizeExtension("{0} files", "3").ProvideValue(new TestServiceProvider(setter, null)).Should().BeOfType<MultiBinding>();
        });
    }

    [Test]
    public Task ProvideValue_When_TheTargetIsAClrProperty_Then_TheTextIsTranslatedOnceAndTraced()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = LocalizationManager.RegisterCatalogs("AvCode", new DictionaryCatalogSource().Add("da", "Open", "Åbn"));
            using var trace = new TraceRecorder("cannot be bound");

            new LocalizeExtension("Open") { Domain = "AvCode" }.ProvideValue(new TestServiceProvider(new object(), "Header")).Should().Be("Åbn");
            trace.Messages.Should().ContainSingle();
        });
    }

    [Test]
    public Task ProvideValue_When_NestedInAnotherExtension_Then_TheLiveBindingIsReturned()
    {
        return AvaloniaUi.Run(() =>
        {
            var outer = new LocalizeExtension("{0} files");

            new LocalizeExtension("Open").ProvideValue(new TestServiceProvider(outer, null)).Should().BeAssignableTo<BindingBase>();
            new LocalizeExtension("Open").ProvideValue(new TestServiceProvider(new List<object?>(), null)).Should().BeAssignableTo<BindingBase>();
        });
    }

    [Test]
    public Task Localize_When_ReflectionBindingsAreArguments_Then_TheyAreNamedByTheirPathAndFollowTheirValues()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = LocalizationManager.RegisterCatalogs("AvCode", new DictionaryCatalogSource().Add("da", "{Done} of {Total} files", "{Total} filer, {Done} færdige"));
            var model = new ViewModel { Done = 2, Total = 7 };
            var block = new TextBlock { DataContext = model };

            Bind(block, new LocalizeExtension("{Done} of {Total} files", new ReflectionBinding("Sub.Total"), new ReflectionBinding("Done")) { Domain = "AvCode" });

            block.Text.Should().Be("2 of 7 files");
            LanguageScope.Set("da");
            model.Total = 8;
            AvaloniaUi.Pump();
            block.Text.Should().Be("8 filer, 2 færdige");
        });
    }

    [Test]
    public Task LocalizeAndPlural_When_TheTranslationWritesAFormat_Then_ItWins()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = LocalizationManager.RegisterCatalogs("AvFormats", new DictionaryCatalogSource()
                .Add("da", "{Total} pages", "{Total:N3} sider")
                .Add("da", "{0:N1} pages", "{0} sider")
                .Add("da", "{FileCount} file", "{FileCount} fil", "{FileCount:N2} filer")
                .Add("da", "{0:N1} file", "{0:N0} fil", "{0:Q} filer"));
            var model = new ViewModel { Total = 7, FileCount = 1 };
            var named = new TextBlock { DataContext = model };
            var numbered = new TextBlock { DataContext = model };
            var namedPlural = new TextBlock { DataContext = model };
            var numberedPlural = new TextBlock { DataContext = model };

            Bind(named, new LocalizeExtension("{Total:N1} pages", new ReflectionBinding("Total")) { Domain = "AvFormats" });
            Bind(numbered, new LocalizeExtension("{0:N1} pages", new ReflectionBinding("Total")) { Domain = "AvFormats" });
            Bind(namedPlural, new PluralExtension("{FileCount:N1} file", "{FileCount:N1} files") { Count = new ReflectionBinding("FileCount"), Domain = "AvFormats" });
            Bind(numberedPlural, new PluralExtension("{0:N1} file", "{0:N1} files") { Count = new ReflectionBinding("FileCount"), Domain = "AvFormats" });

            Texts(named, numbered, namedPlural, numberedPlural).Should().Equal("7.0 pages", "7.0 pages", "1.0 file", "1.0 file");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();
            Texts(named, numbered, namedPlural, numberedPlural).Should().Equal("7,000 sider", "7,0 sider", "1,0 fil", "1 fil");
            model.Total = 8;
            model.FileCount = 1200;
            AvaloniaUi.Pump();
            Texts(named, numbered, namedPlural, numberedPlural).Should().Equal("8,000 sider", "8,0 sider", "1.200,00 filer", "1.200,0 filer");
        });
    }

    [Test]
    public Task Localize_When_ANameHasNoArgument_Then_TheHoleShowsRaw()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            var block = new TextBlock { DataContext = new ViewModel { Done = 2, Total = 7 } };

            Bind(block, new LocalizeExtension("{Done} of {Total} files", new ReflectionBinding("Done"), new ArgExtension("Other", new ReflectionBinding("Total"))) { Domain = "AvCode" });

            block.Text.Should().Be("2 of {Total} files");
        });
    }

    [Test]
    public Task Localize_When_AnArgumentHasNoName_Then_ItFillsOnlyTheHoleWithItsNumber()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            var translation = LocalizationManager.Default.Text("AvUnnamed", "Carol");

            Show(new LocalizeExtension("{Who} signed in", "Carol")).Should().Be("{Who} signed in");
            Show(new LocalizeExtension("{Who} signed in") { Argument0 = "Carol" }).Should().Be("{Who} signed in");
            Show(new LocalizeExtension("{Who} signed in", new ReflectionBinding())).Should().Be("{Who} signed in");
            Show(new LocalizeExtension("{Who} signed in", new ReflectionBinding("[0]"))).Should().Be("{Who} signed in");
            Show(new LocalizeExtension("{Text} signed in", new ReflectionBinding { Source = translation })).Should().Be("{Text} signed in");
            Show(new LocalizeExtension("{Text} signed in", new ReflectionBinding("Text") { Source = translation })).Should().Be("Carol signed in");
            Show(new LocalizeExtension("{0} and {Who}", new ReflectionBinding())).Should().Be("Carol and {Who}");
            Show(new LocalizeExtension("{Who} and {0}", new ReflectionBinding())).Should().Be("{Who} and {0}");
            Show(new LocalizeExtension("{0} and {1}", new ReflectionBinding(), "Dave")).Should().Be("Carol and Dave");
            Show(new LocalizeExtension("{Length} of {Who}", new ReflectionBinding("Length"), new ReflectionBinding())).Should().Be("5 of {Who}");
        });

        static string? Show(LocalizeExtension extension)
        {
            extension.Domain = "AvUnnamed";
            var block = new TextBlock { DataContext = "Carol" };
            Bind(block, extension);
            return block.Text;
        }
    }

    [Test]
    public Task Plural_When_TheBoundCountHasNoName_Then_ItCountsButFillsOnlyTheNumberedHole()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");

            Show(new PluralExtension("{Count} file", "{Count} files") { Count = new ReflectionBinding() }, 1).Should().Be("{Count} file");
            Show(new PluralExtension("{Count} file", "{Count} files") { Count = new ReflectionBinding() }, 5).Should().Be("{Count} files");
            Show(new PluralExtension("{0} file", "{0} files") { Count = new ReflectionBinding() }, 5).Should().Be("5 files");
            Show(new PluralExtension("One file", "Many files") { Count = new ReflectionBinding() }, 5).Should().Be("Many files");
        });

        static string? Show(PluralExtension extension, int count)
        {
            extension.Domain = "AvUnnamedCount";
            var block = new TextBlock { DataContext = count };
            Bind(block, extension);
            return block.Text;
        }
    }

    [Test]
    public Task Localize_When_TheMsgstrHasOtherNames_Then_TheMsgidIsShown()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = LocalizationManager.RegisterCatalogs("AvMismatch", new DictionaryCatalogSource().Add("da", "{Done} files", "{Gjort} filer"));
            var block = new TextBlock { DataContext = new ViewModel { Done = 2 } };

            Bind(block, new LocalizeExtension("{Done} files", new ReflectionBinding("Done")) { Domain = "AvMismatch" });

            block.Text.Should().Be("2 files");
        });
    }

    [Test]
    public Task Localize_When_ThereIsNoTextAndNoValue_Then_ItShowsNothingAndTraces()
    {
        return AvaloniaUi.Run(() =>
        {
            using var trace = new TraceRecorder("has no text");
            var block = new TextBlock();

            new LocalizeExtension().ProvideValue(new TestServiceProvider(block, TextBlock.TextProperty)).Should().Be(string.Empty);
            trace.Messages.Should().ContainSingle();
        });
    }

    [Test]
    public Task Localize_When_AnArgumentIsSetTwice_Then_TheTextIsShownAndTraced()
    {
        return AvaloniaUi.Run(() =>
        {
            using var trace = new TraceRecorder("twice");
            var block = new TextBlock();

            new LocalizeExtension("{0} files", "3") { Argument0 = "4" }.ProvideValue(new TestServiceProvider(block, TextBlock.TextProperty)).Should().Be("{0} files");
            trace.Messages.Should().ContainSingle();
        });
    }

    [Test]
    public Task Plural_When_ThereIsNoCount_Then_TheTextIsShownAsWrittenAndTraced()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = LocalizationManager.RegisterCatalogs("AvNoCount", new DictionaryCatalogSource().Add("da", "{FileCount} file", "{FileCount} fil", "{FileCount} filer"));
            using var trace = new TraceRecorder("SGT3011");
            var block = new TextBlock { DataContext = new ViewModel { FileCount = 5 } };

            Provide(new PluralExtension("{FileCount} file", "{FileCount} files", new ReflectionBinding("FileCount"))).Should().Be("{FileCount} file");
            Provide(new PluralExtension("{FileCount} file", "{FileCount} files") { Argument0 = 5 }).Should().Be("{FileCount} file");
            Provide(new PluralExtension("{FileCount} file", "{FileCount} files") { Arguments = { new ReflectionBinding("FileCount") } }).Should().Be("{FileCount} file");
            Provide(new PluralExtension("One file", "Many files") { NullText = "No count" }).Should().Be("One file");
            Provide(new PluralExtension("{0} of {1} file", "{0} of {1} files", 1, 2)).Should().Be("{0} of {1} file");
            new PluralExtension("One file", "Many files", 3).ProvideValue(new TestServiceProvider(null, null)).Should().Be("One file");
            trace.Messages.Should().HaveCount(6);
            trace.Messages[0].Should().Be("Sundew.GetText: {sgt:Plural '{FileCount} file', '{FileCount} files'} has no Count, so it shows its text untranslated; set Count={Binding ...}, Count=<argument name> or a number such as Count=2 (SGT3011).");

            object Provide(PluralExtension extension)
            {
                extension.Domain = "AvNoCount";
                return extension.ProvideValue(new TestServiceProvider(block, TextBlock.TextProperty));
            }
        });
    }

    [Test]
    public Task Plural_When_TheCountIsAConstantNull_Then_TheNullTextShowsAndNothingIsTraced()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var trace = new TraceRecorder("{sgt:Plural 'One constant null'");
            var withNullText = new TextBlock();
            var withArgument = new TextBlock();

            Bind(withNullText, new PluralExtension("One constant null", "Many") { Count = null, NullText = "No count", Domain = "AvConstantNull" });
            Bind(withArgument, new PluralExtension("One constant null", "Many", 5) { Count = null, Domain = "AvConstantNull" });

            Texts(withNullText, withArgument).Should().Equal("No count", string.Empty);
            trace.Messages.Should().BeEmpty();
        });
    }

    [Test]
    public Task Plural_When_TheCountIsNotBoundYet_Then_ItIsEmpty()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            var block = new TextBlock();

            Bind(block, new PluralExtension("{0} file", "{0} files") { Count = new ReflectionBinding("FileCount"), Domain = "AvCode" });

            block.Text.Should().BeEmpty();
        });
    }

    [Test]
    public Task Plural_When_TheCountIsNull_Then_NumberedAndNamedAreEmptyUntilItIsANumber()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            var model = new ViewModel { Done = 1 };
            var numbered = new TextBlock { DataContext = model };
            var named = new TextBlock { DataContext = model };
            var countedByName = new TextBlock { DataContext = model };

            Bind(numbered, new PluralExtension("{0} file", "{0} files") { Count = new ReflectionBinding("Amount"), Domain = "AvNullCount" });
            Bind(named, new PluralExtension("{Amount} file", "{Amount} files") { Count = new ReflectionBinding("Amount"), Domain = "AvNullCount" });
            Bind(countedByName, new PluralExtension("{Done} of {Amount} file", "{Done} of {Amount} files", new ReflectionBinding("Done"), new ReflectionBinding("Amount")) { Count = "Amount", Domain = "AvNullCount" });

            Texts(numbered, named, countedByName).Should().Equal(string.Empty, string.Empty, string.Empty);
            model.Amount = 4;
            AvaloniaUi.Pump();
            Texts(numbered, named, countedByName).Should().Equal("4 files", "4 files", "1 of 4 files");
            model.Amount = null;
            AvaloniaUi.Pump();
            Texts(numbered, named, countedByName).Should().Equal(string.Empty, string.Empty, string.Empty);
        });
    }

    [Test]
    public Task Plural_When_TheCountIsNullAndNullTextIsSet_Then_TheTranslatedNullTextFollowsTheLanguage()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = LocalizationManager.RegisterCatalogs(
                "AvNullText",
                new DictionaryCatalogSource().Add("da", "No files yet", "Ingen filer endnu").Add("da", "{0} file", "{0} fil", "{0} filer").AddParticular("da", "Disk", "No files yet", "Ingen filer på disken"));
            var model = new ViewModel();
            var plain = new TextBlock { DataContext = model };
            var withContext = new TextBlock { DataContext = model };

            Bind(plain, new PluralExtension("{0} file", "{0} files") { Count = new ReflectionBinding("Amount"), NullText = "No files yet", Domain = "AvNullText" });
            Bind(withContext, new PluralExtension("{0} file", "{0} files") { Count = new ReflectionBinding("Amount"), NullText = "No files yet", Context = "Disk", Domain = "AvNullText" });

            Texts(plain, withContext).Should().Equal("No files yet", "No files yet");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();
            Texts(plain, withContext).Should().Equal("Ingen filer endnu", "Ingen filer på disken");
            model.Amount = 3;
            AvaloniaUi.Pump();
            Texts(plain, withContext).Should().Equal("3 filer", "3 files");
            model.Amount = null;
            AvaloniaUi.Pump();
            Texts(plain, withContext).Should().Equal("Ingen filer endnu", "Ingen filer på disken");
        });
    }

    [Test]
    public Task Plural_When_TheCountIsNotAWholeNumber_Then_TheNullTextShowsAndItIsTraced()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var trace = new TraceRecorder("not a whole number");
            var model = new ViewModel { Amount = 2.5 };
            var block = new TextBlock { DataContext = model };

            Bind(block, new PluralExtension("{0} file", "{0} files") { Count = new ReflectionBinding("Amount"), NullText = "Unknown", Domain = "AvNotWhole" });

            block.Text.Should().Be("Unknown");
            trace.Messages.Should().NotBeEmpty().And.OnlyContain(x => x.Contains("which is not a whole number in the range of a long; it shows its NullText until the count is such a number."));
            model.Amount = 2.0;
            AvaloniaUi.Pump();
            block.Text.Should().Be("2 files");
        });
    }

    [Test]
    public Task Plural_When_TheCountIsNotAWholeNumberAndThereIsNoNullText_Then_NothingShowsAndItIsTraced()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var trace = new TraceRecorder("not a whole number");
            var model = new ViewModel { Amount = "many" };
            var block = new TextBlock { DataContext = model };

            Bind(block, new PluralExtension("{0} file", "{0} files") { Count = new ReflectionBinding("Amount"), Domain = "AvNotWholeNoNullText" });

            block.Text.Should().BeEmpty();
            trace.Messages.Should().NotBeEmpty().And.OnlyContain(x => x.Contains("which is not a whole number in the range of a long; it shows nothing until the count is such a number."));
            model.Amount = 1;
            AvaloniaUi.Pump();
            block.Text.Should().Be("1 file");
        });
    }

    [Test]
    public Task Localize_When_TheTextHasHolesButNoArguments_Then_ANumberedHoleIsEmptyAndANamedOneRaw()
    {
        // What sgx's SGX0018 says the run time shows.
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            var numbered = new TextBlock();
            var named = new TextBlock();

            Bind(numbered, new LocalizeExtension("Plain {0} no args") { Domain = "AvHoles" });
            Bind(named, new LocalizeExtension("{Done} of {Total} files") { Domain = "AvHoles" });

            Texts(numbered, named).Should().Equal("Plain  no args", "{Done} of {Total} files");
        });
    }

    [Test]
    public Task Plural_When_TheCountIsNotANameOrANumber_Then_ItIsTraced()
    {
        return AvaloniaUi.Run(() =>
        {
            using var trace = new TraceRecorder("neither an argument name nor a whole number");
            var block = new TextBlock();

            Bind(block, new PluralExtension("{0} file", "{0} files") { Count = "two words", Domain = "AvCode" });

            trace.Messages.Should().ContainSingle();
        });
    }

    [Test]
    public Task Localize_When_TheLanguageChangesOnAnotherThread_Then_TheTextsUpdateOnTheUIThread()
    {
        return AvaloniaUi.Run(async () =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = LocalizationManager.RegisterCatalogs("AvThread", new DictionaryCatalogSource().Add("da", "Open", "Åbn").Add("da", "{0} files", "{0} filer"));
            var plain = new TextBlock();
            var formatted = new TextBlock();
            Bind(plain, new LocalizeExtension("Open") { Domain = "AvThread" });
            Bind(formatted, new LocalizeExtension("{0} files", "3") { Domain = "AvThread" });

            await Task.Run(() => LanguageScope.Set("da"));
            AvaloniaUi.Pump();

            plain.Text.Should().Be("Åbn");
            formatted.Text.Should().Be("3 filer");
        });
    }

    [Test]
    public Task Localize_When_TheCatalogsChangeOnAnotherThread_Then_TheTextsUpdateOnTheUIThread()
    {
        return AvaloniaUi.Run(async () =>
        {
            using var language = new LanguageScope("da");
            var plain = new TextBlock();
            var formatted = new TextBlock();
            Bind(plain, new LocalizeExtension("Open") { Domain = "AvReload" });
            Bind(formatted, new LocalizeExtension("{0} files", "3") { Domain = "AvReload" });
            plain.Text.Should().Be("Open");

            // As a .po file that was saved does, from a thread of the thread pool.
            using var catalogs = await Task.Run(() => LocalizationManager.RegisterCatalogs("AvReload", new DictionaryCatalogSource().Add("da", "Open", "Åbn").Add("da", "{0} files", "{0} filer")));
            AvaloniaUi.Pump();

            plain.Text.Should().Be("Åbn");
            formatted.Text.Should().Be("3 filer");
        });
    }

    [Test]
    public Task Localize_When_ATextBlockWithBindingsIsDropped_Then_ItIsCollected()
    {
        return AvaloniaUi.Run(async () =>
        {
            using var language = new LanguageScope("en");
            var blocks = CreateBound();
            LanguageScope.Set("da");
            AvaloniaUi.Pump();
            for (var attempt = 0; attempt < 5 && (blocks.Plain.IsAlive || blocks.Formatted.IsAlive); attempt++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                await Task.Yield();
            }

            blocks.Plain.IsAlive.Should().BeFalse();
            blocks.Formatted.IsAlive.Should().BeFalse();
        });
    }

    [Test]
    public void BindingPathName_When_TheAvaloniaPathStreams_Then_TheStreamOperatorIsNotPartOfTheName()
    {
        BindingPathName.DeriveAvalonia("Done^", out _).Should().Be("Done");
        BindingPathName.DeriveAvalonia("Task^.Done", out _).Should().Be("Done");
        BindingPathName.DeriveAvalonia("!IsOn", out _).Should().BeNull();
        BindingPathName.DeriveAvalonia("$parent[Window].Title", out _).Should().Be("Title");
        BindingPathName.DeriveAvalonia("#box.Text", out _).Should().Be("Text");
        BindingPathName.DeriveAvalonia(string.Empty, out _).Should().BeNull();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Plain, WeakReference Formatted) CreateBound()
    {
        var plain = new TextBlock();
        var formatted = new TextBlock { DataContext = new ViewModel { Done = 3 } };
        Bind(plain, new LocalizeExtension("Open") { Domain = "AvLifetime" });
        Bind(formatted, new LocalizeExtension("{0} files", new ReflectionBinding("Done")) { Domain = "AvLifetime" });
        return (new WeakReference(plain), new WeakReference(formatted));
    }

    private static string?[] Texts(params TextBlock[] blocks)
    {
        return Array.ConvertAll(blocks, x => x.Text);
    }

    private static void Bind(TextBlock block, global::Avalonia.Markup.Xaml.MarkupExtension extension)
    {
        var value = extension.ProvideValue(new TestServiceProvider(block, TextBlock.TextProperty));
        if (value is BindingBase binding)
        {
            block.Bind(TextBlock.TextProperty, binding);
        }
        else
        {
            block.Text = (string)value;
        }

        AvaloniaUi.Pump();
    }
}
