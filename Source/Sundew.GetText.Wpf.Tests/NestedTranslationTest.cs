// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NestedTranslationTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using Sundew.GetText.Wpf.Tests.Infrastructure;
using Sundew.GetText.Wpf.Tests.Views;
using TUnit.Core;
using TUnit.Core.Executors;

/// <summary>
/// A {sgt:Localize} or {sgt:Plural} that is an argument of another one: with bindings, constants or no arguments of its own, in every
/// form an argument can be written in, it follows its bindings and the language.
/// </summary>
[NotInParallel]
[TestExecutor<STAThreadExecutor>]
public class NestedTranslationTest
{
    private const string Files = "{sgt:Plural '{}{FileCount} file', '{}{FileCount} files', {Binding FileCount}, Count=FileCount, Domain=WpfNest}";
    private const string FilesByCount = "{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, Domain=WpfNest}";
    private const string FilesElement = """<sgt:Plural Text="{}{FileCount} file" PluralText="{}{FileCount} files" Count="FileCount" Domain="WpfNest"><Binding Path="FileCount" /></sgt:Plural>""";

    [Test]
    [Arguments("{sgt:Localize 'In {0}', Argument0=" + Files + ", Domain=WpfNest}")]
    [Arguments("{sgt:Localize 'In {0}', Argument0=" + FilesByCount + ", Domain=WpfNest}")]
    [Arguments("{sgt:Localize 'In {0}', " + Files + ", Domain=WpfNest}")]
    [Arguments("{sgt:Localize 'In {0}', " + FilesByCount + ", Domain=WpfNest}")]
    [Arguments("{sgt:Localize 'In {What}', {sgt:Arg What, " + Files + "}, Domain=WpfNest}")]
    [Arguments("{sgt:Localize 'In {What}', {sgt:Arg What, " + FilesByCount + "}, Domain=WpfNest}")]
    [Arguments("{sgt:Localize 'In {What}', {sgt:Arg Placeholder=What, Value=" + Files + "}, Domain=WpfNest}")]
    [Arguments("{sgt:Localize 'In {What}', Argument0={sgt:Arg What, " + Files + "}, Domain=WpfNest}")]
    [Arguments("{sgt:Localize 'In {What}', Argument0={sgt:Arg Placeholder=What, Value=" + Files + "}, Domain=WpfNest}")]
    [Arguments("{sgt:Localize 'In {0}', Value=" + Files + ", Domain=WpfNest}")]
    public async Task Localize_When_ANestedPluralIsWrittenInAnAttribute_Then_ItFollowsItsBindingAndTheLanguage(string usage)
    {
        await AssertFollows("<TextBlock Text=\"" + usage + "\" />");
    }

    [Test]
    [Arguments("<sgt:Localize Text=\"In {0}\" Domain=\"WpfNest\">" + FilesElement + "</sgt:Localize>")]
    [Arguments("<sgt:Localize Text=\"In {0}\" Domain=\"WpfNest\"><sgt:Localize.Arguments>" + FilesElement + "</sgt:Localize.Arguments></sgt:Localize>")]
    [Arguments("<sgt:Localize Text=\"In {0}\" Domain=\"WpfNest\"><sgt:Localize.Argument0>" + FilesElement + "</sgt:Localize.Argument0></sgt:Localize>")]
    [Arguments("<sgt:Localize Text=\"In {0}\" Domain=\"WpfNest\" Argument0=\"" + Files + "\" />")]
    [Arguments("<sgt:Localize Text=\"In {What}\" Domain=\"WpfNest\"><sgt:Arg Placeholder=\"What\" Value=\"" + Files + "\" /></sgt:Localize>")]
    [Arguments("<sgt:Localize Text=\"In {What}\" Domain=\"WpfNest\"><sgt:Arg Placeholder=\"What\"><sgt:Arg.Value>" + FilesElement + "</sgt:Arg.Value></sgt:Arg></sgt:Localize>")]
    public async Task Localize_When_ANestedPluralIsWrittenAsAnElement_Then_ItFollowsItsBindingAndTheLanguage(string usage)
    {
        await AssertFollows("<TextBlock><TextBlock.Text>" + usage + "</TextBlock.Text></TextBlock>");
    }

    [Test]
    [Arguments("{sgt:Localize '{}{0} {1} {2} {3}', a, b, c, " + Files + ", Domain=WpfNest}", "a b c 1 file", "a b c 2 files", "a b c 2 filer")]
    [Arguments("{sgt:Localize '{}{0} {1} {2} {3}', " + Files + ", {Binding UserName}, " + Files + ", {Binding UserName}, Domain=WpfNest}", "1 file Eve 1 file Eve", "2 files Eve 2 files Eve", "2 filer Eve 2 filer Eve")]
    [Arguments("{sgt:Localize '{}{0} {1}', {Binding UserName}, Argument1=" + Files + ", Domain=WpfNest}", "Eve 1 file", "Eve 2 files", "Eve 2 filer")]
    [Arguments("{sgt:Localize '{}{UserName} {A} {B}', {Binding UserName}, {sgt:Arg A, " + Files + "}, {sgt:Arg B, " + FilesByCount + "}, Domain=WpfNest}", "Eve 1 file 1 file", "Eve 2 files 2 files", "Eve 2 filer 2 filer")]
    [Arguments("{sgt:Localize '{}{0} {1} {2} {3} {4} {5} {6} {7} {8} {9}', 0, 1, 2, 3, Argument4=4, Argument5=5, Argument6=6, Argument7=7, Argument8=8, Argument9=" + Files + ", Domain=WpfNest}", "0 1 2 3 4 5 6 7 8 1 file", "0 1 2 3 4 5 6 7 8 2 files", "0 1 2 3 4 5 6 7 8 2 filer")]
    [Arguments("{sgt:Plural '{}{1} by {0}', '{}{1} by {0}', {Binding UserName}, " + Files + ", Count={Binding FileCount}, Domain=WpfNest}", "1 file by Eve", "2 files by Eve", "2 filer by Eve")]
    public async Task Localize_When_NestedAmongOtherArguments_Then_EachArgumentKeepsItsPlace(string usage, string one, string two, string danish)
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        var model = new ViewModel { FileCount = 1, UserName = "Eve" };
        var block = WpfXaml.Parse<TextBlock>("<TextBlock Text=\"" + usage + "\" />");
        block.DataContext = model;
        await WpfXaml.Pump();

        block.Text.Should().Be(one);
        model.FileCount = 2;
        await WpfXaml.Pump();
        block.Text.Should().Be(two);
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        block.Text.Should().Be(danish);
    }

    [Test]
    [Arguments("{sgt:Localize Name, Domain=WpfNest}", "Name", "Navn")]
    [Arguments("{sgt:Localize 'Hi {0}', Carol, Domain=WpfNest}", "Hi Carol", "Hej Carol")]
    [Arguments("{sgt:Localize 'Hi {0}', Argument0=Carol, Domain=WpfNest}", "Hi Carol", "Hej Carol")]
    [Arguments("{sgt:Plural '{}{0} file', '{}{0} files', Count=2, Domain=WpfNest}", "2 files", "2 filer")]
    [Arguments("{sgt:Localize Value=Name, Domain=WpfNest}", "Name", "Navn")]
    [Arguments("{sgt:Localize 'Hi {0}', {sgt:Localize 'Hi {0}', {sgt:Localize Name, Domain=WpfNest}, Domain=WpfNest}, Domain=WpfNest}", "Hi Hi Name", "Hej Hej Navn")]
    public async Task Localize_When_TheNestedTranslationHasNoBindings_Then_EveryFormFollowsTheLanguage(string nested, string english, string danish)
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        var panel = WpfXaml.Parse<StackPanel>(
            "<StackPanel>"
            + "<TextBlock Text=\"{sgt:Localize 'In {0}', " + nested + ", Domain=WpfNest}\" />"
            + "<TextBlock Text=\"{sgt:Localize 'In {0}', Argument0=" + nested + ", Domain=WpfNest}\" />"
            + "<TextBlock Text=\"{sgt:Localize 'In {What}', {sgt:Arg What, " + nested + "}, Domain=WpfNest}\" />"
            + "<TextBlock Text=\"{sgt:Localize 'In {What}', Argument0={sgt:Arg Placeholder=What, Value=" + nested + "}, Domain=WpfNest}\" />"
            + "</StackPanel>");
        await WpfXaml.Pump();

        Texts(panel).Should().Equal(Enumerable.Repeat("In " + english, 4));
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        Texts(panel).Should().Equal(Enumerable.Repeat("I " + danish, 4));
    }

    [Test]
    public async Task Localize_When_NestedSeveralLevelsDeep_Then_TheInnermostBindingIsFollowed()
    {
        await AssertFollows("<TextBlock Text=\"{sgt:Localize '{}{0}', {sgt:Localize '{}{0}', Argument0={sgt:Localize 'In {What}', {sgt:Arg What, " + Files + "}, Domain=WpfNest}, Domain=WpfNest}, Domain=WpfNest}\" />");
    }

    [Test]
    public async Task Localize_When_ANestedPluralHasNoCountYet_Then_ItIsEmptyUntilItIsBound()
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        var panel = WpfXaml.Parse<StackPanel>(
            "<StackPanel>"
            + "<TextBlock Text=\"{sgt:Localize 'In {0}', " + FilesByCount + ", Domain=WpfNest}\" />"
            + "<TextBlock Text=\"{sgt:Localize 'In {0}', Argument0=" + FilesByCount + ", Domain=WpfNest}\" />"
            + "</StackPanel>");
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("In ", "In ");
        panel.DataContext = new ViewModel { FileCount = 2 };
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("In 2 files", "In 2 files");
    }

    [Test]
    public async Task Localize_When_ANestedTranslationShowsALiveText_Then_ItIsFollowed()
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBlock Text="{sgt:Localize 'In {0}', {sgt:Localize 'Hi {0}', {Binding Amount}, Domain=WpfNest}, Domain=WpfNest}" />
                <TextBlock Text="{sgt:Localize 'In {0}', Argument0={sgt:Localize 'Hi {0}', {Binding Amount}, Domain=WpfNest}, Domain=WpfNest}" />
            </StackPanel>
            """);
        var live = LiveViewModel.CreateSignedIn("alice");
        panel.DataContext = new ViewModel { Amount = live };
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("In Hi Signed in as alice", "In Hi Signed in as alice");
        live[0] = "bob";
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("In Hi Signed in as bob", "In Hi Signed in as bob");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("I Hej Signed in as bob", "I Hej Signed in as bob");
    }

    [Test]
    public async Task Localize_When_ANestedValueHasAConverterAndIsNotBoundYet_Then_TheConverterIsNotCalled()
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <StackPanel.Resources><local:CountingConverter x:Key="Counting" /></StackPanel.Resources>
                <TextBlock Text="{sgt:Localize 'In {0}', Argument0={sgt:Localize Value={Binding UserName}, Converter={StaticResource Counting}, Domain=WpfNest}, Domain=WpfNest}" />
            </StackPanel>
            """);
        var converter = (CountingConverter)panel.Resources["Counting"];
        await WpfXaml.Pump();

        converter.Calls.Should().Be(0);
        panel.DataContext = new ViewModel { UserName = "Name" };
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("In Name");
        LanguageScope.Set("da");
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("I Navn");
    }

    [Test]
    public async Task Localize_When_NestedInAStyleSetter_Then_EachElementShowsItsOwnValue()
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        var panel = WpfXaml.Parse<StackPanel>(
            "<StackPanel><StackPanel.Resources><Style TargetType=\"TextBlock\">"
            + "<Setter Property=\"Text\" Value=\"{sgt:Localize 'In {0}', " + Files + ", Domain=WpfNest}\" />"
            + "<Setter Property=\"ToolTip\" Value=\"{sgt:Localize 'In {0}', Argument0=" + Files + ", Domain=WpfNest}\" />"
            + "</Style></StackPanel.Resources><TextBlock /><TextBlock /></StackPanel>");
        ((TextBlock)panel.Children[0]).DataContext = new ViewModel { FileCount = 1 };
        ((TextBlock)panel.Children[1]).DataContext = new ViewModel { FileCount = 2 };
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("In 1 file", "In 2 files");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("I 1 fil", "I 2 filer");
        panel.Children.Cast<TextBlock>().Select(x => x.ToolTip).Should().Equal("I 1 fil", "I 2 filer");
    }

    [Test]
    [Arguments("{sgt:Localize 'In {0}', " + Files + ", Domain=WpfNest}")]
    [Arguments("{sgt:Localize 'In {0}', Argument0=" + Files + ", Domain=WpfNest}")]
    [Arguments("{sgt:Localize 'In {What}', {sgt:Arg What, " + Files + "}, Domain=WpfNest}")]
    public async Task Localize_When_NestedInADataTemplate_Then_EveryRowIsLive(string usage)
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        var items = WpfXaml.Parse<ItemsControl>("<ItemsControl><ItemsControl.ItemTemplate><DataTemplate><TextBlock Text=\"" + usage + "\" /></DataTemplate></ItemsControl.ItemTemplate></ItemsControl>");
        var models = new[] { new ViewModel { FileCount = 1 }, new ViewModel { FileCount = 2 } };
        items.ItemsSource = models;
        Realize(items);
        await WpfXaml.Pump();

        Rows(items).Should().Equal("In 1 file", "In 2 files");
        LanguageScope.Set("da");
        models[0].FileCount = 3;
        await WpfXaml.Pump();

        Rows(items).Should().Equal("I 3 filer", "I 2 filer");
    }

    [Test]
    public async Task Localize_When_NestedWithATemplateBinding_Then_ItShowsTheTemplatedParentsValue()
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        var control = WpfXaml.Parse<ContentControl>("""
            <ContentControl Tag="7">
                <ContentControl.Template>
                    <ControlTemplate TargetType="ContentControl">
                        <StackPanel>
                            <TextBlock Text="{sgt:Localize 'In {0}', {sgt:Localize 'Hi {0}', {TemplateBinding Tag}, Domain=WpfNest}, Domain=WpfNest}" />
                            <TextBlock Text="{sgt:Localize 'In {0}', Argument0={sgt:Localize 'Hi {0}', {TemplateBinding Tag}, Domain=WpfNest}, Domain=WpfNest}" />
                        </StackPanel>
                    </ControlTemplate>
                </ContentControl.Template>
            </ContentControl>
            """);
        Realize(control);
        await WpfXaml.Pump();
        var panel = (StackPanel)VisualTreeHelper.GetChild(control, 0);

        Texts(panel).Should().Equal("In Hi 7", "In Hi 7");
        LanguageScope.Set("da");
        control.Tag = "8";
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("I Hej 8", "I Hej 8");
    }

    [Test]
    public async Task Localize_When_NestedInCompiledXaml_Then_EveryFormFollowsItsBindingAndTheLanguage()
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        var model = new ViewModel { FileCount = 1 };
        var control = new NestedControl { DataContext = model };
        Realize(control);
        await WpfXaml.Pump();

        var panel = (StackPanel)control.Content;
        Texts(panel).Should().Equal(Enumerable.Repeat("In 1 file", 5));
        model.FileCount = 2;
        await WpfXaml.Pump();
        Texts(panel).Should().Equal(Enumerable.Repeat("In 2 files", 5));
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        Texts(panel).Should().Equal(Enumerable.Repeat("I 2 filer", 5));
    }

    [Test]
    [Arguments("{sgt:Localize Name, Domain=WpfNest}", "Name", "Navn")]
    [Arguments("{sgt:Localize 'Hi {0}', Carol, Domain=WpfNest}", "Hi Carol", "Hej Carol")]
    [Arguments("{sgt:Plural '{}{0} file', '{}{0} files', Count=2, Domain=WpfNest}", "2 files", "2 filer")]
    [Arguments("{sgt:Localize 'Hi {0}', {sgt:Plural '{}{0} file', '{}{0} files', Count=2, Domain=WpfNest}, Domain=WpfNest}", "Hi 2 files", "Hej 2 filer")]
    public async Task Localize_When_NestedWithoutBindingsInTheSourceOfABinding_Then_ItFollowsTheLanguage(string nested, string english, string danish)
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        using var trace = new TraceRecorder("SGT3016");
        var panel = WpfXaml.Parse<StackPanel>(
            "<StackPanel>"
            + "<TextBlock Text=\"{Binding Source={sgt:Localize 'In {0}', " + nested + ", Domain=WpfNest}}\" />"
            + "<TextBlock Text=\"{Binding Source={sgt:Localize 'In {0}', Argument0=" + nested + ", Domain=WpfNest}}\" />"
            + "<TextBlock Text=\"{Binding Source={sgt:Localize 'In {0}', Value=" + nested + ", Domain=WpfNest}}\" />"
            + "</StackPanel>");
        await WpfXaml.Pump();

        Texts(panel).Should().Equal(Enumerable.Repeat("In " + english, 3));
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        Texts(panel).Should().Equal(Enumerable.Repeat("I " + danish, 3));
        trace.Messages.Should().BeEmpty();
    }

    [Test]
    public async Task Localize_When_NestedWithABindingInTheSourceOfABinding_Then_ItShowsWithoutTheValueAndIsTraced()
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        using var trace = new TraceRecorder("SGT3016");
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{Binding Source={sgt:Localize 'In {0}', {sgt:Localize 'Hi {0}', {Binding UserName}, Domain=WpfNest}, Domain=WpfNest}}" />""");
        await WpfXaml.Pump();

        block.Text.Should().Be("In Hi ");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        block.Text.Should().Be("I Hej ");
        trace.Messages.Should().ContainSingle();
    }

    [Test]
    [Arguments("{sgt:Localize 'In {0}', {sgt:Localize 'Hi {0}', Carol, Domain=WpfNest}, Domain=WpfNest}")]
    [Arguments("{sgt:Localize 'In {0}', Argument0={sgt:Localize 'Hi {0}', Carol, Domain=WpfNest}, Domain=WpfNest}")]
    public async Task Localize_When_NestedInAPlainProperty_Then_BothAreTranslatedOnce(string usage)
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        var card = WpfXaml.Parse<PlainCard>("<local:PlainCard Caption=\"" + usage + "\" />");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        card.Caption.Should().Be("In Hi Carol");
    }

    [Test]
    public async Task Arg_When_SetOnAnElementWithANestedTranslation_Then_TheTranslationShowsAndIsLive()
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        var panel = WpfXaml.Parse<StackPanel>(
            "<StackPanel><StackPanel.Resources><Style x:Key=\"Styled\" TargetType=\"TextBlock\"><Setter Property=\"Text\" Value=\"{sgt:Arg What, " + Files + "}\" /></Style></StackPanel.Resources>"
            + "<TextBlock Text=\"{sgt:Arg What, " + Files + "}\" /><TextBlock Style=\"{StaticResource Styled}\" /></StackPanel>");
        panel.DataContext = new ViewModel { FileCount = 2 };
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("2 files", "2 files");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("2 filer", "2 filer");
    }

    [Test]
    [Arguments("{sgt:Localize Name, Domain=WpfNest}", "'Name'")]
    [Arguments("{sgt:Localize 'Hi {0}', Carol, Domain=WpfNest}", "'Hi Carol'")]
    [Arguments("{sgt:Localize 'Hi {0}', {Binding UserName}, Domain=WpfNest}", "'Hi '")]
    public async Task Localize_When_ThePositionalArgumentOfAnotherPackagesExtension_Then_ItGetsTheTextTranslatedOnce(string nested, string text)
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        var block = WpfXaml.Parse<TextBlock>("<TextBlock Text=\"{local:Quote " + nested + "}\" />");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        block.Text.Should().Be(text);
    }

    [Test]
    public async Task Localize_When_ANestedTranslationIsAConvertedValue_Then_TheConverterGetsAString()
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        var panel = WpfXaml.Parse<StackPanel>("""
            <StackPanel>
                <TextBlock Text="{sgt:Localize '{}{0}', Value={sgt:Localize Name, Domain=WpfNest}, Converter={x:Static local:TypeNameConverter.Instance}, Domain=WpfNest}" />
                <TextBlock Text="{sgt:Localize '{}{0}', Value={sgt:Localize 'Hi {0}', Carol, Domain=WpfNest}, Converter={x:Static local:TypeNameConverter.Instance}, Domain=WpfNest}" />
            </StackPanel>
            """);
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("String", "String");
    }

    [Test]
    [Arguments("MultiBinding")]
    [Arguments("PriorityBinding")]
    public void Localize_When_AChildOfAMultiBindingHasArguments_Then_TheExceptionNamesItAndTheFormThatWorks(string parent)
    {
        using var language = new LanguageScope("en");
        var load = () => WpfXaml.Parse<TextBlock>("<TextBlock><TextBlock.Text><" + parent + ">" + FilesElement + "</" + parent + "></TextBlock.Text></TextBlock>");

        var exception = load.Should().Throw<Exception>().Which.GetBaseException();
        exception.Should().BeOfType<NotSupportedException>();
        exception.Message.Should().Contain("{sgt:Plural '{FileCount} file', '{FileCount} files'}").And.Contain(parent).And.Contain("Argument0=");
    }

    [Test]
    [Arguments("{sgt:Localize}", "In ")]
    [Arguments("{sgt:Localize 'Hi {0}', Carol, Argument0=Dave}", "In Hi {0}")]
    [Arguments("{sgt:Plural '{}{FileCount} file', '{}{FileCount} files', {Binding FileCount}}", "In {FileCount} file")]
    public async Task Localize_When_ANestedTranslationIsWrittenWrongly_Then_EveryFormShowsTheRestOfTheText(string nested, string text)
    {
        using var language = new LanguageScope("en");
        var panel = WpfXaml.Parse<StackPanel>(
            "<StackPanel>"
            + "<TextBlock Text=\"{sgt:Localize 'In {0}', " + nested + "}\" />"
            + "<TextBlock Text=\"{sgt:Localize 'In {0}', Argument0=" + nested + "}\" />"
            + "<TextBlock Text=\"{sgt:Localize 'In {What}', {sgt:Arg Placeholder=What, Value=" + nested + "}}\" />"
            + "</StackPanel>");
        await WpfXaml.Pump();

        Texts(panel).Should().Equal(Enumerable.Repeat(text, 3));
    }

    private static async Task AssertFollows(string xaml)
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        var block = WpfXaml.Parse<TextBlock>(xaml);
        var model = new ViewModel { FileCount = 1 };
        block.DataContext = model;
        await WpfXaml.Pump();

        block.Text.Should().Be("In 1 file");
        model.FileCount = 2;
        await WpfXaml.Pump();
        block.Text.Should().Be("In 2 files");
        LanguageScope.Set("da");
        await WpfXaml.Pump();
        block.Text.Should().Be("I 2 filer");
        model.FileCount = 1;
        await WpfXaml.Pump();

        block.Text.Should().Be("I 1 fil");
    }

    private static IDisposable Register()
    {
        return LocalizationManager.RegisterCatalogs("WpfNest", new DictionaryCatalogSource()
            .Add("da", "In {0}", "I {0}")
            .Add("da", "In {What}", "I {What}")
            .Add("da", "Hi {0}", "Hej {0}")
            .Add("da", "Name", "Navn")
            .Add("da", "{0} file", "{0} fil", "{0} filer")
            .Add("da", "{FileCount} file", "{FileCount} fil", "{FileCount} filer"));
    }

    private static void Realize(FrameworkElement element)
    {
        element.Measure(new Size(400, 400));
        element.Arrange(new Rect(0, 0, 400, 400));
        element.UpdateLayout();
    }

    private static string[] Rows(ItemsControl items)
    {
        return Enumerable.Range(0, items.Items.Count)
            .Select(x => (ContentPresenter)items.ItemContainerGenerator.ContainerFromIndex(x))
            .Select(x => (TextBlock)VisualTreeHelper.GetChild(x, 0))
            .Select(x => x.Text)
            .ToArray();
    }

    private static string[] Texts(Panel panel)
    {
        return panel.Children.OfType<TextBlock>().Select(x => x.Text).ToArray();
    }
}
