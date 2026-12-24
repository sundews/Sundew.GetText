// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OnceTargetsTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Generator.Tests;

using System.Globalization;
using System.Linq;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.Avalonia.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// SGT3023: a text on a target that Avalonia cannot bind is translated once. What the run time does with these targets is in the
/// OnceTargetsTest of Sundew.GetText.Avalonia.Tests.
/// </summary>
public class OnceTargetsTest
{
    private const string File = "C:/Probe/Views/Main.axaml";
    private const string Namespaces = "xmlns:p=\"using:Probe\"";

    private const string Source = """
        namespace Probe;

        using System;
        using System.Collections.Generic;
        using Avalonia;
        using Avalonia.Controls;
        using Avalonia.Data;
        using Avalonia.Metadata;

        public class Info { public string? Title { get; set; } public object? Any { get; set; } public int Number { get; set; } public BindingBase? Slot { get; set; } public List<object> Items { get; } = new(); }

        public class InfoContent { [Content] public string? Title { get; set; } }

        public class Card : Border
        {
            public static readonly StyledProperty<string?> HeaderProperty = AvaloniaProperty.Register<Card, string?>(nameof(Header));
            public static readonly DirectProperty<Card, string?> NoteProperty = AvaloniaProperty.RegisterDirect<Card, string?>(nameof(Note), x => x.Note, (x, value) => x.Note = value);
            private string? note;
            public string? Header { get => this.GetValue(HeaderProperty); set => this.SetValue(HeaderProperty, value); }
            public string? Note { get => this.note; set => this.SetAndRaise(NoteProperty, ref this.note, value); }
            public string? Caption { get; set; }
            public Info? Info { get; set; }
            public BindingBase? Slot { get; set; }
        }

        public class DerivedCard : Card { }

        public class StyledPropertyAttribute : Attribute { }
        public partial class GeneratedCard : Border { public partial string? Caption { get; set; } }
        public class WovenCard : Border { [StyledProperty] public string? Caption { get; set; } }
        public partial class OpenCard { public string? Caption { get; set; } }
        public class BrokenCard : Missing { public string? Caption { get; set; } }

        public class Extra { public static string? GetTag(AvaloniaObject element) => null; public static void SetTag(AvaloniaObject element, string? value) { } }

        public class WrapExtension { public string? Title { get; set; } public object ProvideValue(IServiceProvider serviceProvider) => this; }
        """;

    [Test]
    [Arguments("""<p:Card Caption="{sgt:Localize Open}" />""", "Card.Caption", "not an Avalonia property")]
    [Arguments("""<p:Card p:Card.Caption="{sgt:Localize Open}" />""", "Card.Caption", "not an Avalonia property")]
    [Arguments("""<p:Card><p:Card.Caption><sgt:Localize Text="Open" /></p:Card.Caption></p:Card>""", "Card.Caption", "not an Avalonia property")]
    [Arguments("""<p:DerivedCard Caption="{sgt:Localize Value={Binding State}}" />""", "DerivedCard.Caption", "not an Avalonia property")]
    [Arguments("""<p:DerivedCard><p:Card.Caption><sgt:Localize Text="Open" /></p:Card.Caption></p:DerivedCard>""", "DerivedCard.Caption", "not an Avalonia property")]
    [Arguments("""<p:Card><p:Card.Info><p:Info Title="{sgt:Plural One, Many, Count=2}" /></p:Card.Info></p:Card>""", "Info.Title", "not an Avalonia property")]
    [Arguments("""<p:Card><p:Card.Info><p:Info Any="{sgt:Localize Open}" /></p:Card.Info></p:Card>""", "Info.Any", "not an Avalonia property")]
    [Arguments("""<p:InfoContent><sgt:Localize Text="Open" /></p:InfoContent>""", "InfoContent.Title", "not an Avalonia property")]
    [Arguments("""<TextBlock Text="{Binding State, FallbackValue={sgt:Localize Open}}" />""", "Binding.FallbackValue", "not an Avalonia property")]
    [Arguments("""<TextBlock Text="{Binding State, TargetNullValue={sgt:Localize Open}}" />""", "Binding.TargetNullValue", "not an Avalonia property")]
    [Arguments("""<TextBlock Text="{Binding State, StringFormat={sgt:Localize Open}}" />""", "Binding.StringFormat", "not an Avalonia property")]
    [Arguments("""<TextBlock Text="{Binding State, ConverterParameter={sgt:Localize Open}}" />""", "Binding.ConverterParameter", "not an Avalonia property")]
    [Arguments("""<TextBlock Text="{CompiledBinding State, TargetNullValue={sgt:Localize Open}}" />""", "CompiledBindingExtension.TargetNullValue", "not an Avalonia property")]
    [Arguments("""<TextBlock Text="{ReflectionBinding State, TargetNullValue={sgt:Localize Open}}" />""", "ReflectionBindingExtension.TargetNullValue", "not an Avalonia property")]
    [Arguments("""<TextBlock><TextBlock.Text><Binding Path="State" TargetNullValue="{sgt:Localize Open}" /></TextBlock.Text></TextBlock>""", "Binding.TargetNullValue", "not an Avalonia property")]
    [Arguments("""<TextBlock><TextBlock.Text><Binding Path="State"><Binding.FallbackValue><sgt:Localize Text="Open" /></Binding.FallbackValue></Binding></TextBlock.Text></TextBlock>""", "Binding.FallbackValue", "not an Avalonia property")]
    [Arguments("""<TextBlock><TextBlock.Text><MultiBinding StringFormat="{sgt:Localize Open}"><Binding Path="State" /></MultiBinding></TextBlock.Text></TextBlock>""", "MultiBinding.StringFormat", "not an Avalonia property")]
    [Arguments("""<Style Selector="TextBlock"><Setter Property="Text" Value="{Binding State, TargetNullValue={sgt:Localize Open}}" /></Style>""", "Binding.TargetNullValue", "not an Avalonia property")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{State}', {Binding State, TargetNullValue={sgt:Localize Open}}}" />""", "Binding.TargetNullValue", "not an Avalonia property")]
    [Arguments("""<TextBlock Text="{p:Wrap Title={sgt:Localize Open}}" />""", "WrapExtension.Title", "not an Avalonia property")]
    [Arguments("""<p:Card Caption="{OnPlatform Default={sgt:Localize Open}}" />""", "Card.Caption", "not an Avalonia property")]
    [Arguments("""<p:Card Caption="{OnPlatform {sgt:Localize Open}}" />""", "Card.Caption", "not an Avalonia property")]
    [Arguments("""<p:Card Caption="{OnFormFactor Default={OnPlatform Windows={sgt:Localize Open}}}" />""", "Card.Caption", "not an Avalonia property")]
    [Arguments("""<TextBlock Text="{OnPlatform Default={Binding State, TargetNullValue={sgt:Localize Open}}}" />""", "Binding.TargetNullValue", "not an Avalonia property")]
    [Arguments("""<p:Card><p:Card.Caption><OnPlatform Default="{sgt:Localize Open}" /></p:Card.Caption></p:Card>""", "Card.Caption", "not an Avalonia property")]
    [Arguments("""<p:Card><p:Card.Caption><OnPlatform><On Options="Windows"><sgt:Localize Text="Open" /></On></OnPlatform></p:Card.Caption></p:Card>""", "Card.Caption", "not an Avalonia property")]
    [Arguments("""<ContentControl><ContentControl.ContentTemplate><DataTemplate><p:Card Caption="{sgt:Localize Open}" /></DataTemplate></ContentControl.ContentTemplate></ContentControl>""", "Card.Caption", "not an Avalonia property")]
    public void Run_When_TheTargetCannotBeBound_Then_SGT3023WarnsThatTheTextIsTranslatedOnce(string body, string target, string reason)
    {
        var result = Run(body);

        result.Ids.Should().Equal(new[] { "SGT3023" }, AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
        var diagnostic = result.GeneratorDiagnostics.Single();
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Warning);
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Contain(" on " + target + " is translated once").And.Contain(target + " is " + reason + ",");
        ExtensionsTest.Position(diagnostic).Path.Should().Be(File);
        ExtensionsTest.Position(diagnostic).Line.Should().Be(5);
    }

    [Test]
    [Arguments("""<TextBlock Text="{sgt:Localize Open}" />""")]
    [Arguments("""<TextBlock TextBlock.Text="{sgt:Localize Open}" ToolTip.Tip="{sgt:Localize Open}" AutomationProperties.Name="{sgt:Localize Open}" />""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Text="Open" /></TextBlock.Text></TextBlock>""")]
    [Arguments("""<Button><sgt:Localize Text="Open" /></Button>""")]
    [Arguments("""<TextBlock><Run Text="{sgt:Localize Open}" /></TextBlock>""")]
    [Arguments("""<TextBox PlaceholderText="{sgt:Localize Open}" />""")]
    [Arguments("""<TextBlock Text="{OnPlatform Default={sgt:Localize Open}, Windows={sgt:Localize Open}}" />""")]
    [Arguments("""<TextBlock Text="{OnPlatform {sgt:Localize Open}}" />""")]
    [Arguments("""<TextBlock Text="{OnFormFactor Default={sgt:Localize Open}, Mobile={OnPlatform Android={sgt:Localize Open}}}" />""")]
    [Arguments("""<TextBlock><TextBlock.Text><OnPlatform Default="{sgt:Localize Open}" /></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock><TextBlock.Text><OnPlatform><OnPlatform.Windows><sgt:Localize Text="Open" /></OnPlatform.Windows></OnPlatform></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock><TextBlock.Text><OnPlatform><On Options="Windows"><sgt:Localize Text="Open" /></On><On Options="Default" Content="{sgt:Localize Open}" /></OnPlatform></TextBlock.Text></TextBlock>""")]
    [Arguments("""<Style Selector="TextBlock"><Setter Property="Text" Value="{OnPlatform Default={sgt:Localize Open}}" /></Style>""")]
    [Arguments("""<TextBlock Text="{a:OnPlatform Default={sgt:Localize Open}}" xmlns:a="using:Avalonia.Markup.Xaml.MarkupExtensions" />""")]
    [Arguments("""<NativeMenuItem Header="{sgt:Localize Open}" />""")]
    [Arguments("""<p:Card Header="{sgt:Localize Open}" Note="{sgt:Localize Open}" />""")]
    [Arguments("""<p:DerivedCard Header="{sgt:Localize Open}" />""")]
    [Arguments("""<p:Card><p:Card.Header><sgt:Localize Text="Open" /></p:Card.Header></p:Card>""")]
    [Arguments("""<Style Selector="TextBlock"><Setter Property="Text" Value="{sgt:Localize Open}" /></Style>""")]
    [Arguments("""<Style Selector="TextBlock"><Setter Property="Text"><Setter.Value><sgt:Localize Text="Open" /></Setter.Value></Setter></Style>""")]
    [Arguments("""<ControlTheme x:Key="Theme" TargetType="Button"><Setter Property="Content" Value="{sgt:Localize Open}" /></ControlTheme>""")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize Open}}" />""")]
    [Arguments("""<TextBlock Text="{ReflectionBinding Source={sgt:Localize Open}}" />""")]
    [Arguments("""<TextBlock><TextBlock.Text><Binding Source="{sgt:Localize Open}" /></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock><TextBlock.Text><Binding><Binding.Source><sgt:Localize Text="Open" /></Binding.Source></Binding></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock><TextBlock.Text><MultiBinding StringFormat="{}{0}"><sgt:Localize Text="Open" /></MultiBinding></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0}', Argument0={sgt:Localize Open}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0} {1}', {sgt:Localize Open}, {sgt:Arg Who, {sgt:Localize Open}}}" />""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Text="{}{0}"><sgt:Localize Text="Open" /></sgt:Localize></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Text="{}{Who}"><sgt:Arg Placeholder="Who" Value="{sgt:Localize Open}" /></sgt:Localize></TextBlock.Text></TextBlock>""")]
    [Arguments("""<UserControl.Resources><sgt:Localize x:Key="Open" Text="Open" /></UserControl.Resources>""")]
    [Arguments("""<UserControl.Resources><ResourceDictionary><sgt:Localize x:Key="Open" Text="Open" /></ResourceDictionary></UserControl.Resources>""")]
    [Arguments("""<ContentControl><ContentControl.ContentTemplate><DataTemplate><TextBlock Text="{sgt:Localize Open}" /></DataTemplate></ContentControl.ContentTemplate></ContentControl>""")]
    [Arguments("""<ContentControl><ContentControl.Template><ControlTemplate><ContentPresenter Content="{sgt:Localize Open}" /></ControlTemplate></ContentControl.Template></ContentControl>""")]
    public void Run_When_TheTargetIsLive_Then_NothingIsReported(string body)
    {
        var result = Run(body);

        result.GeneratorDiagnostics.Should().BeEmpty(AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    [Arguments("""<p:Card p:Extra.Tag="{sgt:Localize Open}" />""")]
    [Arguments("""<p:Card Slot="{sgt:Localize Open}" />""")]
    [Arguments("""<p:Card Nope="{sgt:Localize Open}" />""")]
    [Arguments("""<p:Nope Caption="{sgt:Localize Open}" />""")]
    [Arguments("""<o:Card Caption="{sgt:Localize Open}" xmlns:o="http://example.com/other" />""")]
    [Arguments("""<p:GeneratedCard Caption="{sgt:Localize Open}" />""")]
    [Arguments("""<p:WovenCard Caption="{sgt:Localize Open}" />""")]
    [Arguments("""<p:OpenCard Caption="{sgt:Localize Open}" />""")]
    [Arguments("""<p:BrokenCard Caption="{sgt:Localize Open}" />""")]
    [Arguments("""<p:Info><p:Info.Items><sgt:Localize Text="Open" /></p:Info.Items></p:Info>""")]
    [Arguments("""<ComboBox><sgt:Localize Text="Open" /></ComboBox>""")]
    [Arguments("""<TextBlock Text="{p:Wrap {sgt:Localize Open}}" />""")]
    [Arguments("""<TextBlock Text="{p:Nope Title={sgt:Localize Open}}" />""")]
    public void Run_When_ItIsNotCertainThatTheTargetCannotBeBound_Then_NothingIsReported(string body)
    {
        var result = Run(body);

        result.GeneratorDiagnostics.Should().BeEmpty(AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    public void Run_When_TheTargetBecomesAnAvaloniaProperty_Then_TheWarningGoes()
    {
        var project = CreateProject("""<p:Card Caption="{sgt:Localize Open}" />""");
        var result = AvaloniaGeneratorHarness.Run(project);
        result.Ids.Should().Equal("SGT3023");
        var tree = result.InputCompilation.SyntaxTrees.Single();
        var bindable = Source.Replace("public Info? Info", "public static readonly StyledProperty<string?> CaptionProperty = HeaderProperty; public Info? Info");
        bindable.Should().NotBe(Source);

        var driver = result.Driver.RunGenerators(result.InputCompilation.ReplaceSyntaxTree(tree, CSharpSyntaxTree.ParseText(bindable, AvaloniaGeneratorHarness.ParseOptions)));

        driver.GetRunResult().Diagnostics.Should().BeEmpty();
    }

    private static AvaloniaHarnessResult Run(string body)
    {
        return AvaloniaGeneratorHarness.Run(CreateProject(body));
    }

    private static AvaloniaTestProject CreateProject(string body)
    {
        return new AvaloniaTestProject(Source).AddControl("Main", body, Namespaces);
    }
}
