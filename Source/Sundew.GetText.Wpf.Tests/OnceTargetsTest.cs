// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OnceTargetsTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using Sundew.GetText.Wpf.Tests.Infrastructure;
using TUnit.Core;
using TUnit.Core.Executors;

/// <summary>
/// The targets WPF cannot bind, whose text is translated once, as the build warning SGT3023 says, and those next to them that are live.
/// </summary>
[NotInParallel]
[TestExecutor<STAThreadExecutor>]
public class OnceTargetsTest
{
    [Test]
    public async Task Localize_When_ThePropertyIsAPlainOne_Then_ItIsTranslatedOnceAndTheDependencyPropertiesAreLive()
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        using var trace = new TraceRecorder("cannot be bound");
        var card = WpfXaml.Parse<PlainCard>("""<local:PlainCard Caption="{sgt:Localize Open, Domain=WpfOnce}" Header="{sgt:Localize Open, Domain=WpfOnce}" Hidden="{sgt:Localize Open, Domain=WpfOnce}" Slot="{sgt:Localize Open, Domain=WpfOnce}" />""");

        LanguageScope.Set("da");
        await WpfXaml.Pump();

        card.Caption.Should().Be("Open");
        card.Header.Should().Be("Åbn");
        card.Hidden.Should().Be("Åbn");
        card.Slot.Should().BeOfType<Binding>();
        trace.Messages.Should().ContainSingle().Which.Should().Contain("PlainCard");
    }

    [Test]
    [Arguments("""<TextBlock.Style><Style TargetType="TextBlock"><Setter Property="Text" Value="no" /><Style.Triggers><DataTrigger Binding="{Binding}" Value="{sgt:Localize Open, Domain=WpfOnce}"><Setter Property="Text" Value="yes" /></DataTrigger></Style.Triggers></Style></TextBlock.Style>""")]
    [Arguments("""<TextBlock.Style><Style TargetType="TextBlock"><Setter Property="Text" Value="no" /><Style.Triggers><Trigger Property="Tag" Value="{sgt:Localize Open, Domain=WpfOnce}"><Setter Property="Text" Value="yes" /></Trigger></Style.Triggers></Style></TextBlock.Style>""")]
    [Arguments("""<TextBlock.Style><Style TargetType="TextBlock"><Setter Property="Text" Value="no" /><Style.Triggers><MultiDataTrigger><MultiDataTrigger.Conditions><Condition Binding="{Binding}" Value="{sgt:Localize Open, Domain=WpfOnce}" /></MultiDataTrigger.Conditions><Setter Property="Text" Value="yes" /></MultiDataTrigger></Style.Triggers></Style></TextBlock.Style>""")]
    public async Task Localize_When_TheValueOfATrigger_Then_ItComparesWithTheLanguageOfTheLoad(string style)
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        using var trace = new TraceRecorder("trigger or condition value");
        var block = WpfXaml.Parse<TextBlock>("""<TextBlock Tag="{Binding}">""" + style + "</TextBlock>");
        block.DataContext = "Open";
        await WpfXaml.Pump();

        block.Text.Should().Be("yes");
        LanguageScope.Set("da");
        await WpfXaml.Pump();
        block.Text.Should().Be("yes");
        block.DataContext = "Åbn";
        await WpfXaml.Pump();

        block.Text.Should().Be("no");
        trace.Messages.Should().ContainSingle();
    }

    [Test]
    [Arguments("""<Binding Path="Name" FallbackValue="{sgt:Localize Open, Domain=WpfOnce}" />""", "Open")]
    [Arguments("""<Binding Path="UserName" TargetNullValue="{sgt:Localize Open, Domain=WpfOnce}" />""", "Open")]
    [Arguments("""<Binding Path="FileCount" StringFormat="{sgt:Localize Open, Domain=WpfOnce}" />""", "Open")]
    [Arguments("""<MultiBinding StringFormat="{}{0}" FallbackValue="{sgt:Localize Open, Domain=WpfOnce}"><Binding Path="Missing" /></MultiBinding>""", "Open")]
    [Arguments("""<MultiBinding StringFormat="{sgt:Localize Open, Domain=WpfOnce}"><Binding Path="FileCount" /></MultiBinding>""", "Open")]
    [Arguments("""<PriorityBinding FallbackValue="{sgt:Localize Open, Domain=WpfOnce}"><Binding Path="Missing" /></PriorityBinding>""", "Open")]
    public async Task Localize_When_APlainValueOfABinding_Then_ItIsTranslatedOnce(string binding, string text)
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        using var trace = new TraceRecorder("cannot be bound");
        var block = WpfXaml.Parse<TextBlock>("<TextBlock><TextBlock.Text>" + binding + "</TextBlock.Text></TextBlock>");
        block.DataContext = new ViewModel { FileCount = 3, UserName = null! };
        await WpfXaml.Pump();

        block.Text.Should().Be(text);
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        block.Text.Should().Be(text);
        trace.Messages.Should().ContainSingle();
    }

    [Test]
    [Arguments("""<MultiBinding StringFormat="{}{0}!"><sgt:Localize Text="Open" Domain="WpfOnce" /></MultiBinding>""", "Open!", "Åbn!")]
    [Arguments("""<PriorityBinding><sgt:Localize Text="Open" Domain="WpfOnce" /></PriorityBinding>""", "Open", "Åbn")]
    public async Task Localize_When_AChildOfAMultiBindingOrPriorityBinding_Then_ItIsLive(string binding, string text, string danish)
    {
        using var language = new LanguageScope("en");
        using var catalogs = Register();
        var block = WpfXaml.Parse<TextBlock>("<TextBlock><TextBlock.Text>" + binding + "</TextBlock.Text></TextBlock>");
        await WpfXaml.Pump();

        block.Text.Should().Be(text);
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        block.Text.Should().Be(danish);
    }

    private static System.IDisposable Register()
    {
        return LocalizationManager.RegisterCatalogs("WpfOnce", new DictionaryCatalogSource().Add("da", "Open", "Åbn"));
    }
}
