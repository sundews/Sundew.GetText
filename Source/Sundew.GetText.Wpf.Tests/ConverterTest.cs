// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConverterTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using Sundew.GetText.Wpf.Tests.Infrastructure;
using TUnit.Core;
using TUnit.Core.Executors;

/// <summary>
/// {sgt:Localize Converter=...}: the converter maps the Value to the text to translate, and runs again after a language change.
/// </summary>
[NotInParallel]
[TestExecutor<STAThreadExecutor>]
public class ConverterTest
{
    private const string Resources = """<StackPanel.Resources><local:StateToTextConverter x:Key="StateToText" /><local:CultureNumberConverter x:Key="CultureNumber" /></StackPanel.Resources>""";

    [Test]
    public async Task Converter_When_TheValueAndTheLanguageChange_Then_TheConvertedTextFollowsBoth()
    {
        using var language = new LanguageScope("en");
        using var catalogs = RegisterCatalogs();
        var panel = WpfXaml.Parse<StackPanel>($$$$"""
            <StackPanel>
                {{{{Resources}}}}
                <TextBlock Text="{sgt:Localize Value={Binding State}, Converter={StaticResource StateToText}}" />
                <TextBlock Text="{sgt:Localize Value={Binding State}, Converter={StaticResource StateToText}, ConverterParameter=Short}" />
                <TextBlock Text="{sgt:Localize 'Status: {0}', Value={Binding State}, Converter={StaticResource StateToText}, Domain=WpfConverter}" />
            </StackPanel>
            """);
        var model = new ViewModel { State = JobState.InProgress };
        panel.DataContext = model;
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("Working…", "Busy", "Status: Working…");
        LanguageScope.Set("da");
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("Arbejder…", "Optaget", "Tilstand: Arbejder…");
        model.State = JobState.Idle;
        await WpfXaml.Pump();
        Texts(panel).Should().Equal("Venter", "Venter", "Tilstand: Venter");
        var converter = (StateToTextConverter)panel.Resources["StateToText"];
        converter.Calls.Should().Contain((JobState.InProgress, "da", "Short")).And.Contain((JobState.Idle, "da", null));
    }

    [Test]
    public async Task Converter_When_TheLanguageChanges_Then_ItRunsAgainWithTheNewCulture()
    {
        using var language = new LanguageScope("en");
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize 'Total: {0}', Value={Binding Balance}, Converter={x:Static local:CultureNumberConverter.Instance}, Domain=WpfConverterCulture}" />""");
        block.DataContext = new ViewModel { Balance = 1234.5m };
        await WpfXaml.Pump();

        block.Text.Should().Be("Total: 1,234.50");
        LanguageScope.Set("de");
        await WpfXaml.Pump();
        block.Text.Should().Be("Total: 1.234,50");
    }

    [Test]
    public async Task Converter_When_InAStyleSetterADataTemplateAndTheSourceOfABinding_Then_EachFollowsTheLanguage()
    {
        using var language = new LanguageScope("en");
        using var catalogs = RegisterCatalogs();
        var panel = WpfXaml.Parse<StackPanel>($$$$"""
            <StackPanel>
                {{{{Resources}}}}
                <TextBlock>
                    <TextBlock.Style>
                        <Style TargetType="TextBlock">
                            <Setter Property="Text" Value="{sgt:Localize Value={Binding State}, Converter={StaticResource StateToText}}" />
                        </Style>
                    </TextBlock.Style>
                </TextBlock>
                <ContentControl Content="{Binding}">
                    <ContentControl.ContentTemplate>
                        <DataTemplate>
                            <TextBlock Text="{sgt:Localize Value={Binding State}, Converter={StaticResource StateToText}}" />
                        </DataTemplate>
                    </ContentControl.ContentTemplate>
                </ContentControl>
                <TextBlock Text="{Binding Source={sgt:Localize Value=Idle, Converter={StaticResource StateToText}}}" />
            </StackPanel>
            """);
        panel.DataContext = new ViewModel { State = JobState.InProgress };
        var window = new System.Windows.Window { Content = panel };
        try
        {
            window.Show();
            await WpfXaml.Pump();

            Shown(panel).Should().Equal("Working…", "Working…", "Waiting");
            LanguageScope.Set("da");
            await WpfXaml.Pump();
            Shown(panel).Should().Equal("Arbejder…", "Arbejder…", "Venter");
        }
        finally
        {
            window.Close();
        }
    }

    [Test]
    public async Task Converter_When_ThereIsNoValue_Then_TheTextIsShownAndItIsTraced()
    {
        using var language = new LanguageScope("da");
        using var catalogs = RegisterCatalogs();
        using var trace = new TraceRecorder("SGT302");
        var panel = WpfXaml.Parse<StackPanel>($$$$"""
            <StackPanel>
                {{{{Resources}}}}
                <TextBlock Text="{sgt:Localize Open, Converter={StaticResource StateToText}, Domain=WpfConverter}" />
                <TextBlock Text="{sgt:Localize Open, ConverterParameter=Short, Domain=WpfConverter}" />
            </StackPanel>
            """);
        await WpfXaml.Pump();

        Texts(panel).Should().Equal("Åbn", "Åbn");
        trace.Messages.Should().HaveCount(2);
        trace.Messages[0].Should().Contain("has a Converter but no Value").And.Contain("SGT3020");
        trace.Messages[1].Should().Contain("has a ConverterParameter but no Converter").And.Contain("SGT3021");
        ((StateToTextConverter)panel.Resources["StateToText"]).Calls.Should().BeEmpty();
    }

    [Test]
    public async Task Converter_When_TheValueIsNotResolvedOrTheConverterDoesNothing_Then_NothingIsShown()
    {
        using var language = new LanguageScope("en");
        using var catalogs = RegisterCatalogs();
        var panel = WpfXaml.Parse<StackPanel>($$$$"""
            <StackPanel>
                {{{{Resources}}}}
                <TextBlock Text="{sgt:Localize Value={Binding UserName}, Converter={StaticResource StateToText}}" />
            </StackPanel>
            """);
        await WpfXaml.Pump();
        var converter = (StateToTextConverter)panel.Resources["StateToText"];

        converter.Calls.Should().BeEmpty();
        Texts(panel).Should().Equal(string.Empty);
        panel.DataContext = new ViewModel { UserName = "Nothing" };
        await WpfXaml.Pump();
        Texts(panel).Should().Equal(string.Empty);
        converter.Calls.Should().ContainSingle();
    }

    [Test]
    public async Task Converter_When_ItThrowsForManyValues_Then_ItIsTracedOnce()
    {
        using var language = new LanguageScope("en");
        using var trace = new TraceRecorder("WpfConverterError");
        var converter = new DelegateConverter(x => throw new InvalidCastException("WpfConverterError " + x));
        var model = new ViewModel();
        var block = new TextBlock { DataContext = model };
        var binding = new LocalizeExtension("Files: {0}") { Value = new Binding(nameof(ViewModel.FileCount)), Converter = converter, Domain = "WpfConverterErrors" }.ProvideValue(new SetterProvider());
        block.SetBinding(TextBlock.TextProperty, (BindingBase)binding!);
        for (var count = 1; count <= 20; count++)
        {
            model.FileCount = count;
            await WpfXaml.Pump();
        }

        LanguageScope.Set("da");
        await WpfXaml.Pump();

        block.Text.Should().Be("Files: ");
        trace.Messages.Should().Equal("Sundew.GetText: the Converter DelegateConverter of {Localize Text='Files: {0}', Domain=WpfConverterErrors, Converter=DelegateConverter} threw InvalidCastException: WpfConverterError 0; the value shows as nothing. The same kind of error of this converter and text is not traced again.");
    }

    [Test]
    public async Task Converter_When_TheElementIsDropped_Then_ItIsCollectedAlthoughTheConverterLives()
    {
        using var language = new LanguageScope("en");
        var element = Create();
        await WpfXaml.Pump();
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        for (var attempt = 0; attempt < 5 && element.IsAlive; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            await WpfXaml.Pump();
        }

        element.IsAlive.Should().BeFalse();
    }

    private static IDisposable RegisterCatalogs()
    {
        return LocalizationManager.RegisterCatalogs(
            StateToTextConverter.Domain,
            new DictionaryCatalogSource()
                .AddParticular("da", "Status", "Working…", "Arbejder…")
                .AddParticular("da", "Short", "Busy", "Optaget")
                .Add("da", "Waiting", "Venter")
                .Add("da", "Open", "Åbn")
                .Add("da", "Status: {0}", "Tilstand: {0}"));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference Create()
    {
        // The converter is a static object, which lives on: it must not keep the element alive.
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Text="{sgt:Localize Value={Binding Balance}, Converter={x:Static local:CultureNumberConverter.Instance}, Domain=WpfConverterLifetime}" />""");
        block.DataContext = new ViewModel { Balance = 2.5m };
        return new WeakReference(block);
    }

    private static string[] Texts(StackPanel panel)
    {
        return panel.Children.OfType<TextBlock>().Select(x => x.Text).ToArray();
    }

    private static string[] Shown(StackPanel panel)
    {
        var template = (ContentControl)panel.Children[1];
        var presenter = (ContentPresenter)System.Windows.Media.VisualTreeHelper.GetChild(template, 0);
        var templated = (TextBlock)System.Windows.Media.VisualTreeHelper.GetChild(presenter, 0);
        return new[] { ((TextBlock)panel.Children[0]).Text, templated.Text, ((TextBlock)panel.Children[2]).Text };
    }

    /// <summary>
    /// A setter as the target, for which the extension returns its binding.
    /// </summary>
    private sealed class SetterProvider : IServiceProvider, IProvideValueTarget
    {
        private readonly System.Windows.Setter setter = new();

        public object TargetObject => this.setter;

        public object TargetProperty => typeof(System.Windows.Setter).GetProperty(nameof(System.Windows.Setter.Value))!;

        public object? GetService(Type serviceType)
        {
            return serviceType == typeof(IProvideValueTarget) ? this : null;
        }
    }
}
