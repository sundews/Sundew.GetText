// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PropertyTableTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Tests;

using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.WinUI.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The property table (decision 18): which property each usage sets, resolved against the compilation.
/// </summary>
public class PropertyTableTest
{
    [Test]
    public void Run_When_UsagesAreAttributesAttachedPropertyElementsAndContent_Then_EachDependencyPropertyIsRegisteredOnce()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <StackPanel>
                <TextBlock Text="{sgt:Localize Text='Open'}" ToolTipService.ToolTip="{sgt:Localize Text='Opens a file'}" AutomationProperties.Name="{sgt:Localize Text='Open file'}" />
                <TextBlock Text="{sgt:Localize Text='Close'}" />
                <TextBox>
                    <TextBox.Header>
                        <sgt:LocalizeExtension Text="Name" />
                    </TextBox.Header>
                </TextBox>
                <Button>
                    <sgt:LocalizeExtension Text="Cancel" />
                </Button>
            </StackPanel>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
        result.Result.Properties.Select(x => x.KeyType + "." + x.PropertyName).Should().BeEquivalentTo(
            "global::Microsoft.UI.Xaml.Controls.TextBlock.Text",
            "global::Microsoft.UI.Xaml.Controls.ToolTipService.ToolTip",
            "global::Microsoft.UI.Xaml.Automation.AutomationProperties.Name",
            "global::Microsoft.UI.Xaml.Controls.TextBox.Header",
            "global::Microsoft.UI.Xaml.Controls.ContentControl.Content");
        result.Properties.Should().Contain("global::Sundew.GetText.Xaml.LocalizableProperties.Register(\"Probe\", typeof(global::Microsoft.UI.Xaml.Controls.TextBlock), \"Text\", static () => global::Microsoft.UI.Xaml.Controls.TextBlock.TextProperty);");
    }

    [Test]
    public void Run_When_RunTextIsLocalized_Then_ASetterThatRewrapsThroughFromAbiIsRegistered()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <TextBlock>
                <Run Text="{sgt:Localize Text='Hello'}" />
            </TextBlock>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
        result.Properties.Should().Contain("global::Sundew.GetText.Xaml.LocalizableProperties.RegisterSetter(\"Probe\", typeof(global::Microsoft.UI.Xaml.Documents.Run), \"Text\", static (target, value) => (target as global::Microsoft.UI.Xaml.Documents.Run ?? global::Microsoft.UI.Xaml.Documents.Run.FromAbi(((global::WinRT.IWinRTObject)target).NativeObject.ThisPtr)).Text = value as string ?? string.Empty);");
    }

    [Test]
    public void Run_When_AControlOfTheProjectIsLocalized_Then_ItsDependencyPropertyIsRegistered()
    {
        var project = new WinUITestProject("""
            namespace Probe.Controls;

            using Microsoft.UI.Xaml;
            using Microsoft.UI.Xaml.Controls;

            public partial class Card : Control
            {
                public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(string), typeof(Card), new PropertyMetadata(null));

                public string Title { get => (string)this.GetValue(TitleProperty); set => this.SetValue(TitleProperty, value); }
            }
            """).AddPage("Main", """<controls:Card Title="{sgt:Localize Text='Totals'}" />""", "xmlns:controls=\"using:Probe.Controls\"");

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
        result.Properties.Should().Contain("static () => global::Probe.Controls.Card.TitleProperty);");
    }

    [Test]
    public void Run_When_AnAssemblyAttributeNamesAProperty_Then_ItIsRegisteredAndABadOneGivesSGT3106()
    {
        var project = new WinUITestProject("""
            [assembly: Sundew.GetText.LocalizableProperty(typeof(Microsoft.UI.Xaml.Controls.TextBox), nameof(Microsoft.UI.Xaml.Controls.TextBox.PlaceholderText))]
            [assembly: Sundew.GetText.LocalizableProperty(typeof(Microsoft.UI.Xaml.Controls.TextBox), "Nonexistent")]
            """).AddPage("Main", """<TextBlock Text="{sgt:Localize Text='Open'}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3106");
        result.GeneratorDiagnostics.Single().GetMessage().Should().Contain("'Microsoft.UI.Xaml.Controls.TextBox'").And.Contain("'Nonexistent'");
        result.Properties.Should().Contain("static () => global::Microsoft.UI.Xaml.Controls.TextBox.PlaceholderTextProperty);");
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
    }

    [Test]
    public void Run_When_TypesOrPropertiesCannotBeResolved_Then_SGT3101SGT3102AndSGT3104AreReportedInTheXamlFile()
    {
        var project = new WinUITestProject("""
            namespace Probe.Controls;

            public partial class Bag : Microsoft.UI.Xaml.DependencyObject
            {
            }
            """);
        const string Body = """
            <StackPanel>
                <missing:Widget Title="{sgt:Localize Text='A'}" />
                <TextBlock Foo="{sgt:Localize Text='B'}" />
                <controls:Bag>
                    <sgt:LocalizeExtension Text="C" />
                </controls:Bag>
            </StackPanel>
            """;
        project.AddPage("Main", Body, "xmlns:missing=\"using:Probe.Missing\" xmlns:controls=\"using:Probe.Controls\"");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().BeEquivalentTo("SGT3101", "SGT3102", "SGT3104");
        var unresolved = result.GeneratorDiagnostics.Single(x => x.Id == "SGT3101");
        unresolved.Location.GetLineSpan().Path.Should().Be("C:/Probe/Views/Main.xaml");
        unresolved.Location.GetLineSpan().StartLinePosition.Line.Should().Be(5);
    }

    [Test]
    public void Run_When_AnExtensionIsNestedInAnotherOne_Then_SGT3103IsReportedExceptForBindingSource()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <StackPanel>
                <TextBlock Text="{Binding Source={sgt:Localize Text='Bound'}}" />
                <TextBlock Text="{Binding Path=Name, FallbackValue={sgt:Localize Text='Nobody'}}" />
            </StackPanel>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3103");
        result.GeneratorDiagnostics.Single().GetMessage().Should().Contain("{Localize} inside {Binding}");
        result.Result.Properties.Should().BeEmpty();
    }

    [Test]
    public void Run_When_AStyleSetterIsLocalized_Then_NoEntryAndNoWarningButABindingSourceInASetterGivesSGT3105()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <Page.Resources>
                <Style TargetType="Button">
                    <Setter Property="Content" Value="{sgt:Localize Text='OK'}" />
                    <Setter Property="Tag" Value="{Binding Source={sgt:Localize Text='Tag'}}" />
                </Style>
            </Page.Resources>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3105");
        result.Result.Properties.Should().BeEmpty();
        result.Properties.Should().BeEmpty();
    }
}
