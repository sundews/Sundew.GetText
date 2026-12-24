// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OnceTargetsTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Generator.Tests;

using System.Globalization;
using System.Linq;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.Wpf.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// SGT3023: a text on a target that WPF cannot bind is translated once. What the run time does with these targets is in the
/// OnceTargetsTest of Sundew.GetText.Wpf.Tests.
/// </summary>
public class OnceTargetsTest
{
    private const string File = "C:/Probe/Views/Main.xaml";
    private const string Namespaces = "xmlns:p=\"clr-namespace:Probe\"";

    private const string Source = """
        namespace Probe;

        using System;
        using System.Collections.Generic;
        using System.Windows;
        using System.Windows.Controls;
        using System.Windows.Data;
        using System.Windows.Markup;

        public class Info { public string? Title { get; set; } public object? Any { get; set; } public int Number { get; set; } public BindingBase? Slot { get; set; } public List<object> Items { get; } = new(); }

        [ContentProperty("Title")]
        public class InfoContent { public string? Title { get; set; } }

        public class Card : Border
        {
            public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(string), typeof(Card));
            private static readonly DependencyPropertyKey StateKey = DependencyProperty.RegisterReadOnly("State", typeof(string), typeof(Card), new PropertyMetadata(null));
            public string? Header { get => (string?)this.GetValue(HeaderProperty); set => this.SetValue(HeaderProperty, value); }
            public string? Caption { get; set; }
            public Info? Info { get; set; }
            public BindingBase? Slot { get; set; }
        }

        public class DerivedCard : Card { }

        public class OddCard : Border
        {
            private static readonly DependencyProperty Hidden = DependencyProperty.Register("Caption", typeof(string), typeof(OddCard));
            public string? Caption { get => (string?)this.GetValue(Hidden); set => this.SetValue(Hidden, value); }
        }

        public class PrivateCard : Border
        {
            private static readonly DependencyProperty CaptionProperty = DependencyProperty.Register("Caption", typeof(string), typeof(PrivateCard));
            public string? Caption { get => (string?)this.GetValue(CaptionProperty); set => this.SetValue(CaptionProperty, value); }
        }

        public static class Shared { internal static readonly DependencyProperty Caption = DependencyProperty.Register("Caption", typeof(string), typeof(SharedCard)); }
        public class SharedCard : Border { public string? Caption { get => (string?)this.GetValue(Shared.Caption); set => this.SetValue(Shared.Caption, value); } }

        public class DependencyPropertyAttribute : Attribute { }
        public partial class GeneratedCard : Border { public partial string? Caption { get; set; } }
        public class WovenCard : Border { [DependencyProperty] public string? Caption { get; set; } }
        public partial class OpenCard { public string? Caption { get; set; } }
        public class BrokenCard : Missing { public string? Caption { get; set; } }

        public static class Extra { public static string? GetNote(DependencyObject element) => null; public static void SetNote(DependencyObject element, string? value) { } }

        public class WrapExtension : MarkupExtension { public string? Title { get; set; } public override object ProvideValue(IServiceProvider serviceProvider) => this; }
        """;

    [Test]
    [Arguments("""<Style TargetType="TextBlock"><Style.Triggers><DataTrigger Binding="{Binding State}" Value="{sgt:Localize Open}" /></Style.Triggers></Style>""", "DataTrigger.Value", "the value of a trigger or a Condition")]
    [Arguments("""<Style TargetType="TextBlock"><Style.Triggers><DataTrigger Binding="{Binding State}"><DataTrigger.Value><sgt:Localize Text="Open" /></DataTrigger.Value></DataTrigger></Style.Triggers></Style>""", "DataTrigger.Value", "the value of a trigger or a Condition")]
    [Arguments("""<Style TargetType="TextBlock"><Style.Triggers><Trigger Property="Text" Value="{sgt:Localize Open}" /></Style.Triggers></Style>""", "Trigger.Value", "the value of a trigger or a Condition")]
    [Arguments("""<Style TargetType="TextBlock"><Style.Triggers><MultiTrigger><MultiTrigger.Conditions><Condition Property="Text" Value="{sgt:Localize Open}" /></MultiTrigger.Conditions></MultiTrigger></Style.Triggers></Style>""", "Condition.Value", "the value of a trigger or a Condition")]
    [Arguments("""<Style TargetType="TextBlock"><Style.Triggers><MultiDataTrigger><MultiDataTrigger.Conditions><Condition Binding="{Binding State}" Value="{sgt:Plural One, Many, Count=2}" /></MultiDataTrigger.Conditions></MultiDataTrigger></Style.Triggers></Style>""", "Condition.Value", "the value of a trigger or a Condition")]
    [Arguments("""<p:Card Caption="{sgt:Localize Open}" />""", "Card.Caption", "not a dependency property")]
    [Arguments("""<p:Card p:Card.Caption="{sgt:Localize Open}" />""", "Card.Caption", "not a dependency property")]
    [Arguments("""<p:Card><p:Card.Caption><sgt:Localize Text="Open" /></p:Card.Caption></p:Card>""", "Card.Caption", "not a dependency property")]
    [Arguments("""<p:DerivedCard Caption="{sgt:Localize Value={Binding State}}" />""", "DerivedCard.Caption", "not a dependency property")]
    [Arguments("""<p:DerivedCard><p:Card.Caption><sgt:Localize Text="Open" /></p:Card.Caption></p:DerivedCard>""", "DerivedCard.Caption", "not a dependency property")]
    [Arguments("""<p:Card><p:Card.Info><p:Info Title="{sgt:Localize Open}" /></p:Card.Info></p:Card>""", "Info.Title", "not a dependency property")]
    [Arguments("""<p:Card><p:Card.Info><p:Info Any="{sgt:Localize Open}" /></p:Card.Info></p:Card>""", "Info.Any", "not a dependency property")]
    [Arguments("""<p:InfoContent><sgt:Localize Text="Open" /></p:InfoContent>""", "InfoContent.Title", "not a dependency property")]
    [Arguments("""<UserControl.CommandBindings><CommandBinding><CommandBinding.Command><RoutedUICommand Text="{sgt:Localize Open}" /></CommandBinding.Command></CommandBinding></UserControl.CommandBindings>""", "RoutedUICommand.Text", "not a dependency property")]
    [Arguments("""<TextBlock Text="{Binding State, FallbackValue={sgt:Localize Open}}" />""", "Binding.FallbackValue", "not a dependency property")]
    [Arguments("""<TextBlock Text="{Binding State, TargetNullValue={sgt:Localize Open}}" />""", "Binding.TargetNullValue", "not a dependency property")]
    [Arguments("""<TextBlock Text="{Binding State, StringFormat={sgt:Localize Open}}" />""", "Binding.StringFormat", "not a dependency property")]
    [Arguments("""<TextBlock Text="{Binding State, ConverterParameter={sgt:Localize Open}}" />""", "Binding.ConverterParameter", "not a dependency property")]
    [Arguments("""<TextBlock><TextBlock.Text><Binding Path="State" TargetNullValue="{sgt:Localize Open}" /></TextBlock.Text></TextBlock>""", "Binding.TargetNullValue", "not a dependency property")]
    [Arguments("""<TextBlock><TextBlock.Text><Binding Path="State"><Binding.FallbackValue><sgt:Localize Text="Open" /></Binding.FallbackValue></Binding></TextBlock.Text></TextBlock>""", "Binding.FallbackValue", "not a dependency property")]
    [Arguments("""<TextBlock><TextBlock.Text><MultiBinding StringFormat="{sgt:Localize Open}"><Binding Path="State" /></MultiBinding></TextBlock.Text></TextBlock>""", "MultiBinding.StringFormat", "not a dependency property")]
    [Arguments("""<Style TargetType="TextBlock"><Setter Property="Text" Value="{Binding State, TargetNullValue={sgt:Localize Open}}" /></Style>""", "Binding.TargetNullValue", "not a dependency property")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{State}', {Binding State, TargetNullValue={sgt:Localize Open}}}" />""", "Binding.TargetNullValue", "not a dependency property")]
    [Arguments("""<TextBlock Text="{p:Wrap Title={sgt:Localize Open}}" />""", "WrapExtension.Title", "not a dependency property")]
    [Arguments("""<UserControl.Resources><DataTemplate x:Key="Template"><p:Card Caption="{sgt:Localize Open}" /></DataTemplate></UserControl.Resources>""", "Card.Caption", "not a dependency property")]
    public void Run_When_TheTargetCannotBeBound_Then_SGT3023WarnsThatTheTextIsTranslatedOnce(string body, string target, string reason)
    {
        var result = Run(body);

        result.Ids.Should().Equal(new[] { "SGT3023" }, WpfHarnessResult.Describe(result.GeneratorDiagnostics));
        var diagnostic = result.GeneratorDiagnostics.Single();
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Warning);
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Contain(" on " + target + " is translated once").And.Contain(target + " is " + reason + ",");
        ExtensionsTest.Position(diagnostic).Path.Should().Be(File);
        ExtensionsTest.Position(diagnostic).Line.Should().Be(5);
    }

    [Test]
    [Arguments("""<TextBlock Text="{sgt:Localize Open}" />""")]
    [Arguments("""<TextBlock TextBlock.Text="{sgt:Localize Open}" ToolTip="{sgt:Localize Open}" AutomationProperties.Name="{sgt:Localize Open}" ToolTipService.ToolTip="{sgt:Localize Open}" />""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Text="Open" /></TextBlock.Text></TextBlock>""")]
    [Arguments("""<Button><sgt:Localize Text="Open" /></Button>""")]
    [Arguments("""<TextBlock><Run Text="{sgt:Localize Open}" /></TextBlock>""")]
    [Arguments("""<DataGrid><DataGrid.Columns><DataGridTextColumn Header="{sgt:Localize Open}" /></DataGrid.Columns></DataGrid>""")]
    [Arguments("""<ListView><ListView.View><GridView><GridViewColumn Header="{sgt:Localize Open}" /></GridView></ListView.View></ListView>""")]
    [Arguments("""<p:Card Header="{sgt:Localize Open}" />""")]
    [Arguments("""<p:DerivedCard Header="{sgt:Localize Open}" />""")]
    [Arguments("""<p:Card><p:Card.Header><sgt:Localize Text="Open" /></p:Card.Header></p:Card>""")]
    [Arguments("""<p:Card Slot="{sgt:Localize Open}"><p:Card.Info><p:Info Slot="{sgt:Localize Open}" /></p:Card.Info></p:Card>""")]
    [Arguments("""<Style TargetType="TextBlock"><Setter Property="Text" Value="{sgt:Localize Open}" /></Style>""")]
    [Arguments("""<Style TargetType="TextBlock"><Setter Property="Text"><Setter.Value><sgt:Localize Text="Open" /></Setter.Value></Setter></Style>""")]
    [Arguments("""<Style TargetType="TextBlock"><Style.Triggers><DataTrigger Binding="{Binding State}" Value="Open"><Setter Property="Text" Value="{sgt:Localize Open}" /></DataTrigger></Style.Triggers></Style>""")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize Open}}" />""")]
    [Arguments("""<TextBlock><TextBlock.Text><Binding Source="{sgt:Localize Open}" /></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock><TextBlock.Text><Binding><Binding.Source><sgt:Localize Text="Open" /></Binding.Source></Binding></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock><TextBlock.Text><MultiBinding StringFormat="{}{0}"><sgt:Localize Text="Open" /></MultiBinding></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock><TextBlock.Text><PriorityBinding><sgt:Localize Text="Open" /></PriorityBinding></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0}', Argument0={sgt:Localize Open}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0} {1}', {sgt:Localize Open}, {sgt:Arg Who, {sgt:Localize Open}}}" />""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Text="{}{0}"><sgt:Localize Text="Open" /></sgt:Localize></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Text="{}{Who}"><sgt:Arg Placeholder="Who" Value="{sgt:Localize Open}" /></sgt:Localize></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Text="{}{Who}"><sgt:Arg Placeholder="Who"><sgt:Arg.Value><sgt:Localize Text="Open" /></sgt:Arg.Value></sgt:Arg></sgt:Localize></TextBlock.Text></TextBlock>""")]
    [Arguments("""<UserControl.Resources><sgt:Localize x:Key="Open" Text="Open" /></UserControl.Resources>""")]
    [Arguments("""<UserControl.Resources><ResourceDictionary><sgt:Localize x:Key="Open" Text="Open" /></ResourceDictionary></UserControl.Resources>""")]
    [Arguments("""<UserControl.Resources><DataTemplate x:Key="Template"><TextBlock Text="{sgt:Localize Open}" /></DataTemplate></UserControl.Resources>""")]
    [Arguments("""<UserControl.Resources><ControlTemplate x:Key="Template" TargetType="Button"><ContentPresenter Content="{sgt:Localize Open}" /></ControlTemplate></UserControl.Resources>""")]
    public void Run_When_TheTargetIsLive_Then_NothingIsReported(string body)
    {
        var result = Run(body);

        result.GeneratorDiagnostics.Should().BeEmpty(WpfHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    [Arguments("""<p:Card p:Extra.Note="{sgt:Localize Open}" />""")]
    [Arguments("""<p:Card Nope="{sgt:Localize Open}" />""")]
    [Arguments("""<p:Nope Caption="{sgt:Localize Open}" />""")]
    [Arguments("""<o:Nope Caption="{sgt:Localize Open}" xmlns:o="clr-namespace:Probe;assembly=Other" />""")]
    [Arguments("""<o:Card Caption="{sgt:Localize Open}" xmlns:o="http://example.com/other" />""")]
    [Arguments("""<p:OddCard Caption="{sgt:Localize Open}" />""")]
    [Arguments("""<p:PrivateCard Caption="{sgt:Localize Open}" />""")]
    [Arguments("""<p:SharedCard Caption="{sgt:Localize Open}" />""")]
    [Arguments("""<p:GeneratedCard Caption="{sgt:Localize Open}" />""")]
    [Arguments("""<p:WovenCard Caption="{sgt:Localize Open}" />""")]
    [Arguments("""<p:OpenCard Caption="{sgt:Localize Open}" />""")]
    [Arguments("""<p:BrokenCard Caption="{sgt:Localize Open}" />""")]
    [Arguments("""<p:Info><p:Info.Items><sgt:Localize Text="Open" /></p:Info.Items></p:Info>""")]
    [Arguments("""<ComboBox><sgt:Localize Text="Open" /></ComboBox>""")]
    [Arguments("""<x:Array Type="{x:Type p:Info}"><sgt:Localize Text="Open" /></x:Array>""")]
    [Arguments("""<TextBlock Text="{p:Wrap {sgt:Localize Open}}" />""")]
    [Arguments("""<TextBlock Text="{p:Nope Title={sgt:Localize Open}}" />""")]
    public void Run_When_ItIsNotCertainThatTheTargetCannotBeBound_Then_NothingIsReported(string body)
    {
        var result = Run(body);

        result.GeneratorDiagnostics.Should().BeEmpty(WpfHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    public void Run_When_TheControlIsInAReferencedAssembly_Then_NothingIsReportedAsItsPrivateFieldsAreNotVisible()
    {
        // WPF binds the Caption of Labeled, whose DependencyProperty is private, and the compiler does not read private fields of a reference.
        var project = new WpfTestProject().AddControl("Main", """<o:Labeled Caption="{sgt:Localize Open}" />""", "xmlns:o=\"clr-namespace:Sundew.GetText.Wpf.Generator.Tests.Infrastructure;assembly=Sundew.GetText.Wpf.Generator.Tests\"");

        WpfGeneratorHarness.Run(project).GeneratorDiagnostics.Should().BeEmpty();
    }

    [Test]
    public void Run_When_TheTargetBecomesADependencyProperty_Then_TheWarningGoes()
    {
        var project = CreateProject("""<p:Card Caption="{sgt:Localize Open}" />""");
        var result = WpfGeneratorHarness.Run(project);
        result.Ids.Should().Equal("SGT3023");
        var tree = result.InputCompilation.SyntaxTrees.Single();
        var bindable = Source.Replace("public Info? Info", "public static readonly DependencyProperty CaptionProperty = HeaderProperty; public Info? Info");
        bindable.Should().NotBe(Source);

        var driver = result.Driver.RunGenerators(result.InputCompilation.ReplaceSyntaxTree(tree, CSharpSyntaxTree.ParseText(bindable, WpfGeneratorHarness.ParseOptions)));

        driver.GetRunResult().Diagnostics.Should().BeEmpty();
    }

    private static WpfHarnessResult Run(string body)
    {
        return WpfGeneratorHarness.Run(CreateProject(body));
    }

    private static WpfTestProject CreateProject(string body)
    {
        return new WpfTestProject(Source).AddControl("Main", body, Namespaces);
    }
}
