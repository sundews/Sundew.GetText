// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtensionsTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Generator.Tests;

using System.Linq;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Sundew.GetText.Wpf.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// A library's own {l:Localize} and {l:Plural} in its catalog domain, and the application's domain.
/// </summary>
public class ExtensionsTest
{
    private const string LibraryBody = """
            <StackPanel>
                <TextBlock Text="{l:Localize Open}" />
                <TextBlock Text="{l:Plural '{}{Count} file', '{}{Count} files', Count={Binding Count}}" />
            </StackPanel>
        """;

    [Test]
    public void Run_When_ALibraryHasXaml_Then_ItsLocalizeAndPluralAreGeneratedInItsDomainAndCompile()
    {
        var project = new WpfTestProject("""[assembly: Sundew.GetText.LocalizationDomain("probe-ui")]""").AsLibrary()
            .AddControl("Panel", LibraryBody, "xmlns:l=\"clr-namespace:Probe.Library\"");

        var result = WpfGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WpfHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(WpfHarnessResult.Describe(result.CompileDiagnostics));
        result.Extensions.Should().Contain("namespace Probe.Library")
            .And.Contain("public sealed partial class Localize : global::Sundew.GetText.LocalizeExtension")
            .And.Contain("public sealed partial class Plural : global::Sundew.GetText.PluralExtension")
            .And.Contain("protected override string? AssemblyDomain => \"probe-ui\";");
        result.Extensions.Should().NotContain("SetApplicationDomain").And.NotContain("MarkupExtensionReturnType");
        result.Result.Usages.Should().Be(2);
        var localize = result.OutputCompilation.GetTypeByMetadataName("Probe.Library.Localize")!;
        localize.BaseType!.ToDisplayString().Should().Be("Sundew.GetText.LocalizeExtension");
        localize.InstanceConstructors.Select(x => x.Parameters.Length).Should().BeEquivalentTo(new[] { 0, 1, 2, 3, 4, 5 });
        result.OutputCompilation.GetTypeByMetadataName("Probe.Library.Plural")!.InstanceConstructors.Select(x => x.Parameters.Length).Should().BeEquivalentTo(new[] { 0, 2, 3, 4, 5 });
    }

    [Test]
    public void Run_When_AnApplicationHasXaml_Then_OnlyItsDomainInitializerIsGenerated()
    {
        var project = new WpfTestProject().AddControl("Main", """<TextBlock Text="{sgt:Localize Open}" />""");

        var result = WpfGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WpfHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(WpfHarnessResult.Describe(result.CompileDiagnostics));
        result.Extensions.Should().NotContain("class Localize").And.Contain("internal static class ApplicationDomain_Probe")
            .And.Contain("[global::System.Runtime.CompilerServices.ModuleInitializer]")
            .And.Contain("global::Sundew.GetText.LocalizeExtension.SetApplicationDomain(\"Probe\");");
    }

    [Test]
    public void Run_When_ExtensionsAreTurnedOff_Then_NothingIsGenerated()
    {
        var project = new WpfTestProject().AsLibrary().AddControl("Panel", LibraryBody.Replace("l:", "sgt:"));
        project.Properties["SundewGetTextXamlExtensions"] = "false";

        var result = WpfGeneratorHarness.Run(project);

        result.Extensions.Should().BeEmpty();
        result.GeneratorDiagnostics.Should().BeEmpty(WpfHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    public void Run_When_TheXamlScanIsTurnedOff_Then_NothingIsGeneratedOrReported()
    {
        var project = new WpfTestProject().AsLibrary().AddControl("Panel", """<TextBlock Text="{sgt:Localize '{}{Nope}'}" />""");
        project.Properties["SundewGetTextXaml"] = "false";

        var result = WpfGeneratorHarness.Run(project);

        result.Extensions.Should().BeEmpty();
        result.GeneratorDiagnostics.Should().BeEmpty();
    }

    [Test]
    public void Run_When_TheRuntimeIsNotReferenced_Then_NothingIsGeneratedOrReported()
    {
        var project = new WpfTestProject().AsLibrary().AddControl("Panel", """<TextBlock Text="{sgt:Localize '{}{Nope}'}" />""");
        project.WithoutRuntime = true;

        var result = WpfGeneratorHarness.Run(project);

        result.Sources.Should().BeEmpty();
        result.GeneratorDiagnostics.Should().BeEmpty();
    }

    [Test]
    public void Run_When_ALibraryHasNoXaml_Then_NothingIsGenerated()
    {
        var result = WpfGeneratorHarness.Run(new WpfTestProject().AsLibrary());

        result.Sources.Should().BeEmpty();
    }

    [Test]
    public void Run_When_LibraryXamlUsesTheApplicationExtension_Then_SGT3010WarnsAtTheUsage()
    {
        var project = new WpfTestProject().AsLibrary().AddControl("Panel", """<TextBlock Text="{sgt:Localize Open}" />""");

        var result = WpfGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3010");
        var diagnostic = result.GeneratorDiagnostics.Single();
        diagnostic.GetMessage().Should().Contain("{l:Localize}").And.Contain("clr-namespace:Probe.Library");
        Position(diagnostic).Should().Be(("C:/Probe/Views/Panel.xaml", 5, 12));
    }

    [Test]
    public void Run_When_TheLibraryHasATypeNamedLocalize_Then_SGT3013WarnsAndOnlyPluralIsGenerated()
    {
        var project = new WpfTestProject("""
            namespace Probe.Library;

            public static class Localize
            {
            }
            """).AsLibrary().AddControl("Panel", """<TextBlock Text="{l:Plural One, Many, Count=3}" />""", "xmlns:l=\"clr-namespace:Probe.Library\"");

        var result = WpfGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3013");
        result.Extensions.Should().Contain("class Plural").And.NotContain("class Localize");
        result.CompileDiagnostics.Should().BeEmpty(WpfHarnessResult.Describe(result.CompileDiagnostics));
    }

    [Test]
    [Arguments("", "Probe.Library", "namespace Probe.Library")]
    [Arguments("My.Lib", "Probe", "namespace My.Lib")]
    [Arguments("class.Lib", "Probe", "namespace @class.Lib")]
    public void Run_When_TheRootNamespaceVaries_Then_TheExtensionsAreInIt(string rootNamespace, string assemblyName, string expected)
    {
        var project = new WpfTestProject().AsLibrary().AddControl("Panel", """<TextBlock Text="{l:Localize Open}" />""", "xmlns:l=\"clr-namespace:" + (rootNamespace.Length == 0 ? assemblyName : rootNamespace) + "\"");
        project.Properties["RootNamespace"] = rootNamespace;
        project.AssemblyName = assemblyName;

        var result = WpfGeneratorHarness.Run(project);

        result.Extensions.Should().Contain(expected);
        result.CompileDiagnostics.Should().BeEmpty(WpfHarnessResult.Describe(result.CompileDiagnostics));
        result.GeneratorDiagnostics.Should().BeEmpty(WpfHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    public void Run_When_ItIsWpfsTemporaryPass_Then_TheExtensionsAreGeneratedButNothingIsReported()
    {
        var project = new WpfTestProject().AsLibrary().AsTemporaryPass().AddControl("Panel", LibraryBody + """<TextBlock Text="{sgt:Localize '{}{Nope}'}" />""", "xmlns:l=\"clr-namespace:Probe.Library\"");

        var result = WpfGeneratorHarness.Run(project);

        result.Extensions.Should().Contain("class Localize").And.Contain("class Plural");
        result.GeneratorDiagnostics.Should().BeEmpty();
        result.Result.Diagnostics.Select(x => x.Id).Should().Contain(["SGT3010", "SGT3002"]);
    }

    [Test]
    [Arguments("Core.Ui.Wpf")]
    [Arguments("")]
    public void Run_When_TheTemporaryPassGetsARootNamespaceWithTheTemporaryName_Then_TheExtensionsAreInTheRealNamespace(string targetAssemblyProjectName)
    {
        // WPF's temporary project sets RootNamespace before the SDK's props, so a Directory.Build.props with
        // <RootNamespace>$(MSBuildProjectName.Replace('.Wpf',''))</RootNamespace> gives it the temporary name; markup pass 2 then failed with MC3048.
        var project = new WpfTestProject().AsLibrary("Core.Ui").AddControl("Panel", LibraryBody, "xmlns:l=\"clr-namespace:Core.Ui\"");
        project.AssemblyName = "Core.Ui.Wpf";
        project.Properties["RootNamespace"] = "Core.Ui_ab12cd34_wpftmp";
        project.Properties["MSBuildProjectName"] = "Core.Ui.Wpf_ab12cd34_wpftmp";
        project.Properties["_TargetAssemblyProjectName"] = targetAssemblyProjectName;

        var result = WpfGeneratorHarness.Run(project);

        result.Extensions.Should().Contain("namespace Core.Ui\r\n").And.Contain("class Localize").And.Contain("class Plural").And.NotContain("wpftmp");
        result.CompileDiagnostics.Should().BeEmpty(WpfHarnessResult.Describe(result.CompileDiagnostics));
        result.Result.Diagnostics.Should().BeEmpty();
    }

    [Test]
    public void Run_When_ItIsTheMainPass_Then_EachDiagnosticIsReportedOnce()
    {
        var project = new WpfTestProject().AsLibrary().AddControl("Panel", """<TextBlock Text="{sgt:Localize '{}{Nope}'}" />""");

        var result = WpfGeneratorHarness.Run(project);

        result.Ids.Should().BeEquivalentTo("SGT3010", "SGT3002");
    }

    internal static (string Path, int Line, int Column) Position(Diagnostic diagnostic)
    {
        var span = diagnostic.Location.GetLineSpan();
        return (span.Path, span.StartLinePosition.Line + 1, span.StartLinePosition.Character + 1);
    }
}
