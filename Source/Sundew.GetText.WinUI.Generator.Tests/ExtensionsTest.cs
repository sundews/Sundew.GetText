// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtensionsTest.cs" company="Sundews">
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
/// Decision 25: a library's own {l:Localize} and {l:Plural} in its catalog domain, and the application's domain.
/// </summary>
public class ExtensionsTest
{
    private const string LibraryPage = """
        <UserControl x:Class="Probe.Library.Views.Panel"
                     xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                     xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                     xmlns:l="using:Probe.Library"
                     xmlns:sgt="using:Sundew.GetText">
            <TextBlock Text="{l:Localize Text='Open'}" ToolTipService.ToolTip="{l:Plural Text='One', PluralText='{Count} items', Count=Count}" sgt:Localizations.Argument0="{x:Bind Items.Count}" />
        </UserControl>
        """;

    [Test]
    public void Run_When_ALibraryHasXaml_Then_ItsLocalizeAndPluralAreGeneratedInItsDomainAndCompile()
    {
        var project = new WinUITestProject("""[assembly: Sundew.GetText.LocalizationDomain("probe-ui")]""").AsLibrary();
        project.XamlFiles.Add(new XamlFile("C:/Probe/Views/Panel.xaml", LibraryPage, "ms-appx:///Probe.Library/Views/Panel.xaml"));

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
        result.Extensions.Should().Contain("namespace Probe.Library").And.Contain("public sealed partial class Localize : global::Sundew.GetText.LocalizeExtension")
            .And.Contain("public sealed partial class Plural : global::Sundew.GetText.PluralExtension").And.Contain("protected override string? AssemblyDomain => \"probe-ui\";");
        result.Extensions.Should().NotContain("SetApplicationDomain");
        result.Result.Usages.Should().Be(2);
        result.Result.Properties.Select(x => x.PropertyName).Should().BeEquivalentTo("Text", "ToolTip");
        result.OutputCompilation.GetTypeByMetadataName("Probe.Library.Localize")!.BaseType!.ToDisplayString().Should().Be("Sundew.GetText.LocalizeExtension");

        // CsWinRT's generator does not see generated types: without the exposed type WinUI never reaches ProvideValue (found by the WinUI tester).
        foreach (var name in new[] { "Probe.Library.Localize", "Probe.Library.Plural" })
        {
            result.OutputCompilation.GetTypeByMetadataName(name)!.GetAttributes().Select(x => x.AttributeClass!.ToDisplayString())
                .Should().Contain(["WinRT.WinRTExposedTypeAttribute", "WinRT.WinRTRuntimeClassNameAttribute"], name);
        }

        result.Extensions.Should().Contain("IID = global::ABI.Microsoft.UI.Xaml.Markup.IMarkupExtensionOverridesMethods.IID");
    }

    [Test]
    public void Run_When_LibraryXamlUsesTheApplicationExtension_Then_SGT3010Warns()
    {
        var project = new WinUITestProject().AsLibrary();
        project.XamlFiles.Add(new XamlFile("C:/Probe/Views/Panel.xaml", LibraryPage.Replace("{l:Localize Text='Open'}", "{sgt:Localize Text='Open'}"), "ms-appx:///Probe.Library/Views/Panel.xaml"));

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3010");
        result.GeneratorDiagnostics.Single().GetMessage().Should().Contain("use {l:Localize} with xmlns:l=\"using:Probe.Library\"");
    }

    [Test]
    public void Run_When_TheLibraryHasATypeNamedLocalize_Then_SGT3013WarnsAndOnlyPluralIsGenerated()
    {
        var project = new WinUITestProject("""
            namespace Probe.Library;

            public static class Localize
            {
            }
            """).AsLibrary();
        project.XamlFiles.Add(new XamlFile("C:/Probe/Views/Panel.xaml", LibraryPage.Replace("{l:Localize Text='Open'}", "'Open'"), "ms-appx:///Probe.Library/Views/Panel.xaml"));

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3013");
        result.Extensions.Should().NotContain("class Localize").And.Contain("public sealed partial class Plural");
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
    }

    [Test]
    public void Run_When_TheExtensionsAreTurnedOff_Then_NothingIsGenerated()
    {
        var project = new WinUITestProject().AsLibrary();
        project.Properties["SundewGetTextXamlExtensions"] = "false";
        project.XamlFiles.Add(new XamlFile("C:/Probe/Views/Panel.xaml", LibraryPage.Replace("{l:Localize Text='Open'}", "{sgt:Localize Text='Open'}").Replace("{l:Plural", "{sgt:Plural"), "ms-appx:///Probe.Library/Views/Panel.xaml"));

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.Extensions.Should().BeEmpty();
    }

    [Test]
    public void Run_When_TheProjectIsAnApp_Then_AModuleInitializerSetsTheApplicationDomain()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='Open'}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
        result.Extensions.Should().Contain("global::Sundew.GetText.LocalizeExtension.SetApplicationDomain(\"Probe\");").And.NotContain("class Localize");
    }

    [Test]
    public void Run_When_SundewGetTextWinUIIsNotReferenced_Then_NothingIsGeneratedOrReported()
    {
        var project = new WinUITestProject { WithoutRuntime = true }.AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Done}'}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty();
        result.Sources.Should().BeEmpty();
    }

    [Test]
    public void Run_When_TheXamlScanIsTurnedOff_Then_OnlyTheApplicationDomainIsGenerated()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Done}'}" />""");
        project.Properties["SundewGetTextXaml"] = "false";

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty();
        result.Sources.Keys.Should().BeEmpty();
    }
}
