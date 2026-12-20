// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgumentNamesTest.cs" company="Sundews">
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
/// The argument names of each XAML file (route 1): derived from binding paths, checked, and registered per file.
/// </summary>
public class ArgumentNamesTest
{
    [Test]
    [Arguments("{x:Bind ViewModel.Done, Mode=OneWay}", "Done")]
    [Arguments("{x:Bind Done}", "Done")]
    [Arguments("{x:Bind ((local:Model)ViewModel.Item).Done, Mode=OneWay}", "Done")]
    [Arguments("{x:Bind ViewModel.Items[0].Done}", "Done")]
    [Arguments("{Binding Done}", "Done")]
    [Arguments("{Binding Path=Progress.Done, Mode=OneWay}", "Done")]
    [Arguments("{Binding Text, ElementName=box}", "Text")]
    [Arguments("{TemplateBinding Done}", "Done")]
    [Arguments("{TemplateBinding Property=Done}", "Done")]
    public void Run_When_AnArgumentIsBound_Then_ItIsNamedAfterTheLastSegmentOfThePath(string binding, string expectedName)
    {
        var project = new WinUITestProject().AddPage("Main", $$"""<TextBlock Text="{sgt:Localize Text='{{{expectedName}}} items'}" sgt:Localizations.Argument0="{{binding}}" />""", "xmlns:local=\"using:Probe\"");

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
        var entry = result.Result.Roots.Single().Entries.Single();
        entry.Names.Should().Equal(expectedName);
        result.ArgumentNames.Should().Contain("global::Sundew.GetText.Xaml.ArgumentNames.Root(\"Probe\", \"ms-appx:///Views/Main.xaml\", null, \"Probe.Views.Main\", false, null, \"Views/Main.xaml\");");
        result.ArgumentNames.Should().Contain("global::Sundew.GetText.Xaml.ArgumentNames.Register(root, null, \"{" + expectedName + "} items\", null, null, new string?[] { \"" + expectedName + "\" }, null);");
    }

    [Test]
    [Arguments("{x:Bind ViewModel.Items[0]}", "ends in an indexer")]
    [Arguments("{Binding}", "has no path")]
    [Arguments("{Binding ElementName=box}", "has no path")]
    [Arguments("{TemplateBinding}", "has no path")]
    [Arguments("{StaticResource Done}", "is not {x:Bind}, {Binding} or {TemplateBinding}")]
    [Arguments("{x:Bind ViewModel.Format(ViewModel.Done)}", "ends in a function call")]
    [Arguments("{x:Bind !ViewModel.IsDone}", "is a negation")]
    [Arguments("12", "a literal value has no name")]
    public void Run_When_NoNameCanBeDerived_Then_SGT3006WarnsWithTheReason(string binding, string reason)
    {
        var project = new WinUITestProject().AddPage("Main", $$"""<TextBlock Text="{sgt:Localize Text='{Done} items'}" sgt:Localizations.Argument0="{{binding}}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3006");
        var diagnostic = result.GeneratorDiagnostics.Single();
        diagnostic.Severity.Should().Be(Microsoft.CodeAnalysis.DiagnosticSeverity.Warning);
        diagnostic.GetMessage().Should().Contain(reason);
    }

    [Test]
    public void Run_When_TheElementFormNamesTheArguments_Then_NoDiagnosticAndNoEntryIsNeeded()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <TextBlock Text="{sgt:Localize Text='{Done} of {Total} files'}">
                <sgt:Localizations.Arguments>
                    <sgt:Arg Name="Done" Value="{x:Bind ViewModel.Done, Mode=OneWay}" />
                    <sgt:Arg Name="Total" Value="{x:Bind ViewModel.Count, Mode=OneWay}" />
                </sgt:Localizations.Arguments>
            </TextBlock>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.Result.Roots.Should().BeEmpty();
    }

    [Test]
    public void Run_When_ANameOfTheTextHasNoArgument_Then_SGT3002IsReported()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Done} of {Total} files'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3002");
        result.GeneratorDiagnostics.Single().GetMessage().Should().StartWith("{Total} in '{Done} of {Total} files' has no argument on <TextBlock>");
        result.Result.Roots.Should().BeEmpty();
    }

    [Test]
    public void Run_When_AnArgumentNameIsInNoTextOfTheElement_Then_SGT3003IsReportedButANameOfTheOtherTextIsAccepted()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <TextBlock Text="{sgt:Localize Text='{Done} files'}"
                       ToolTipService.ToolTip="{sgt:Localize Text='{Total} in all'}"
                       sgt:Localizations.Argument0="{x:Bind ViewModel.Done}"
                       sgt:Localizations.Argument1="{x:Bind ViewModel.Total}"
                       sgt:Localizations.Argument2="{x:Bind ViewModel.Typo}" />
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3003");
        result.GeneratorDiagnostics.Single().GetMessage().Should().Contain("is named 'Typo'").And.Contain("{Done}, {Total}");
    }

    [Test]
    public void Run_When_TwoArgumentsDeriveOrHaveTheSameName_Then_SGT3004AndSGT3005AreReported()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <StackPanel>
                <TextBlock Text="{sgt:Localize Text='{Name} to {Name}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Source.Name}" sgt:Localizations.Argument1="{x:Bind ViewModel.Target.Name}" />
                <TextBlock Text="{sgt:Localize Text='{Name}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Name}">
                    <sgt:Localizations.Arguments>
                        <sgt:Arg Name="Name" Value="{x:Bind ViewModel.Other}" />
                    </sgt:Localizations.Arguments>
                </TextBlock>
            </StackPanel>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().BeEquivalentTo("SGT3004", "SGT3005");
    }

    [Test]
    public void Run_When_OneFileUsesATextWithDifferentNames_Then_EntriesAreSplitByXNameOrSGT3007IsReported()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <StackPanel>
                <TextBlock x:Name="first" Text="{sgt:Localize Text='{Done} of {Total}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" sgt:Localizations.Argument1="{x:Bind ViewModel.Total}" />
                <TextBlock x:Name="second" Text="{sgt:Localize Text='{Done} of {Total}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Total}" sgt:Localizations.Argument1="{x:Bind ViewModel.Done}" />
            </StackPanel>
            """).AddPage("Other", """
            <StackPanel>
                <TextBlock Text="{sgt:Localize Text='{Done} of {Total}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" sgt:Localizations.Argument1="{x:Bind ViewModel.Total}" />
                <TextBlock Text="{sgt:Localize Text='{Done} of {Total}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Total}" sgt:Localizations.Argument1="{x:Bind ViewModel.Done}" />
            </StackPanel>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3007", "SGT3007");
        result.GeneratorDiagnostics.Should().OnlyContain(x => x.Location.GetLineSpan().Path == "C:/Probe/Views/Other.xaml");
        var main = result.Result.Roots.Single();
        main.Uri.Should().Be("ms-appx:///Views/Main.xaml");
        main.Entries.Select(x => x.ElementName + ":" + string.Join(",", x.Names)).Should().BeEquivalentTo("first:Done,Total", "second:Total,Done");
    }

    [Test]
    public void Run_When_TwoFilesUseATextWithDifferentNames_Then_EachFileGetsItsOwnRootAndNoDiagnostic()
    {
        var project = new WinUITestProject()
            .AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Done} of {Total}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" sgt:Localizations.Argument1="{x:Bind ViewModel.Total}" />""")
            .AddPage("Other", """<TextBlock Text="{sgt:Localize Text='{Done} of {Total}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Total}" sgt:Localizations.Argument1="{x:Bind ViewModel.Done}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
        result.Result.Roots.Select(x => x.Uri + ":" + string.Join(",", x.Entries.Single().Names)).Should().BeEquivalentTo("ms-appx:///Views/Main.xaml:Done,Total", "ms-appx:///Views/Other.xaml:Total,Done");
    }

    [Test]
    public void Run_When_TheExtensionCannotBeParsedOrHasABinding_Then_SGT3008AndSGT3009AreReported()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <StackPanel>
                <TextBlock Text="{sgt:Localize Text='Open}" />
                <TextBlock Text="{sgt:Localize Text={x:Bind ViewModel.Title}}" />
            </StackPanel>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().BeEquivalentTo("SGT3008", "SGT3009");
        result.GeneratorDiagnostics.Single(x => x.Id == "SGT3009").GetMessage().Should().StartWith("{x:Bind} on {Localize}.Text compiles but fails at startup");
    }

    [Test]
    public void Run_When_TwoFilesHaveTheSameUri_Then_SGT3012Warns()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='Open'}" />""");
        project.XamlFiles.Add(project.XamlFiles[0] with { Path = "C:/Probe/Copy/Main.xaml" });

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3012");
        result.GeneratorDiagnostics.Single().Severity.Should().Be(Microsoft.CodeAnalysis.DiagnosticSeverity.Warning);
    }

    [Test]
    public void Run_When_AFileIsInAdditionalFilesTwice_Then_ItIsReadOnce()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Done}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" />""");
        project.XamlFiles.Add(project.XamlFiles[0] with { Path = "C:/Probe/Views/../Views/Main.xaml" });

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.Result.Files.Should().Be(1);
    }

    [Test]
    public void Run_When_ALibraryThemeDictionaryHasNames_Then_ItsFingerprintAndAlternateUriAreEmitted()
    {
        var project = new WinUITestProject("""
            namespace Probe.Library.Controls;

            public partial class Card : Microsoft.UI.Xaml.Controls.Control
            {
            }
            """).AsLibrary();
        const string Xaml = """
            <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                xmlns:l="using:Probe.Library"
                                xmlns:sgt="using:Sundew.GetText"
                                xmlns:controls="using:Probe.Library.Controls">
                <x:String x:Key="Greeting">Hi</x:String>
                <Style TargetType="controls:Card">
                    <Setter Property="Template">
                        <Setter.Value>
                            <ControlTemplate TargetType="controls:Card">
                                <TextBlock Text="{l:Localize Text='{Done} done'}" sgt:Localizations.Argument0="{Binding Done}" />
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>
            </ResourceDictionary>
            """;
        project.XamlFiles.Add(new XamlFile("C:/Probe/Themes/Generic.xaml", Xaml, "ms-appx:///Probe.Library/Themes/Generic.xaml"));

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
        result.ArgumentNames.Should().Contain("ArgumentNames.Root(\"Probe.Library\", \"ms-appx:///Probe.Library/Themes/Generic.xaml\", new string[] { \"ms-resource:///Files/probe.library/themes/generic.xaml\" }, null, false, new object[] { \"Greeting\", typeof(global::Probe.Library.Controls.Card) }, \"Themes/Generic.xaml\");");
    }

    [Test]
    public void Run_When_ADictionaryHasAnEntryWithoutALiteralKey_Then_NoFingerprintIsEmitted()
    {
        var project = new WinUITestProject();
        const string Xaml = """
            <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                xmlns:sgt="using:Sundew.GetText">
                <x:String x:Key="{StaticResource Other}">Hi</x:String>
                <DataTemplate x:Key="Row">
                    <TextBlock Text="{sgt:Localize Text='{Done} done'}" sgt:Localizations.Argument0="{Binding Done}" />
                </DataTemplate>
            </ResourceDictionary>
            """;
        project.XamlFiles.Add(new XamlFile("C:/Probe/Themes/Generic.xaml", Xaml, "ms-appx:///Themes/Generic.xaml"));

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.ArgumentNames.Should().Contain("ArgumentNames.Root(\"Probe\", \"ms-appx:///Themes/Generic.xaml\", new string[] { \"ms-resource:///Files/themes/generic.xaml\" }, null, false, null, \"Themes/Generic.xaml\");");
    }

    [Test]
    public void Run_When_TheFileIsAppXaml_Then_ItsRootIsFlaggedAsTheApplication()
    {
        var project = new WinUITestProject();
        const string Xaml = """
            <Application x:Class="Probe.App"
                         xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         xmlns:sgt="using:Sundew.GetText">
                <Application.Resources>
                    <DataTemplate x:Key="Row">
                        <TextBlock Text="{sgt:Localize Text='{Done} done'}" sgt:Localizations.Argument0="{Binding Done}" />
                    </DataTemplate>
                </Application.Resources>
            </Application>
            """;
        project.XamlFiles.Add(new XamlFile("C:/Probe/App.xaml", Xaml, "ms-appx:///App.xaml", true));

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.ArgumentNames.Should().Contain("ArgumentNames.Root(\"Probe\", \"ms-appx:///App.xaml\", null, \"Probe.App\", true, null, \"App.xaml\");");
    }

    [Test]
    public void Run_When_AFileHasNoUri_Then_ItIsIdentifiedByItsClass()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Done}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" />""");
        project.XamlFiles[0] = project.XamlFiles[0] with { Uri = null };

        var result = WinUIGeneratorHarness.Run(project);

        result.ArgumentNames.Should().Contain("ArgumentNames.Root(\"Probe\", null, null, \"Probe.Views.Main\", false, null, \"Views/Main.xaml\");");
    }

    [Test]
    public void Run_When_FilesHaveNeitherUriNorClass_Then_EachRootHasItsPathInTheProject()
    {
        const string Dictionary = """
            <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:sgt="using:Sundew.GetText">
                <DataTemplate x:Key="KEY">
                    <TextBlock Text="{sgt:Localize Text='{Done} of {Total}'}" sgt:Localizations.Argument0="{TemplateBinding ORDER0}" sgt:Localizations.Argument1="{TemplateBinding ORDER1}" />
                </DataTemplate>
            </ResourceDictionary>
            """;
        var project = new WinUITestProject();
        project.XamlFiles.Add(new XamlFile("C:/Probe/Themes/Light.xaml", Dictionary.Replace("KEY", "Light").Replace("ORDER0", "Done").Replace("ORDER1", "Total"), null));
        project.XamlFiles.Add(new XamlFile("C:/Probe/Themes/Dark.xaml", Dictionary.Replace("KEY", "Dark").Replace("ORDER0", "Total").Replace("ORDER1", "Done"), null));

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.Result.Roots.Select(x => x.File).Should().BeEquivalentTo("Themes/Light.xaml", "Themes/Dark.xaml");
    }

    [Test]
    public void Run_When_AXamlFileIsNotXml_Then_SGT3001WarnsAtTheError()
    {
        var project = new WinUITestProject();
        project.XamlFiles.Add(new XamlFile("C:/Probe/Broken.xaml", "<Page>\n  <TextBlock>\n</Page>", "ms-appx:///Broken.xaml"));

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3001");
        result.GeneratorDiagnostics.Single().Location.GetLineSpan().StartLinePosition.Line.Should().Be(2);
    }
}
