// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtensionsTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Generator.Tests;

using System.Linq;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Sundew.GetText.Avalonia.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Decision 25: a library's own {l:Localize} and {l:Plural} in its catalog domain, and the application's domain.
/// </summary>
public class ExtensionsTest
{
    private const string LibraryBody = """
            <StackPanel>
                <TextBlock Text="{l:Localize Open}" />
                <TextBlock Text="{l:Plural '{}{Count} file', '{}{Count} files', {Binding Count}}" />
            </StackPanel>
        """;

    [Test]
    public void Run_When_ALibraryHasXaml_Then_ItsLocalizeAndPluralAreGeneratedInItsDomainAndCompile()
    {
        var project = new AvaloniaTestProject("""[assembly: Sundew.GetText.LocalizationDomain("probe-ui")]""").AsLibrary()
            .AddControl("Panel", LibraryBody, "xmlns:l=\"using:Probe.Library\"");

        var result = AvaloniaGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(AvaloniaHarnessResult.Describe(result.CompileDiagnostics));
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
        var project = new AvaloniaTestProject().AddControl("Main", """<TextBlock Text="{sgt:Localize Open}" />""");

        var result = AvaloniaGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(AvaloniaHarnessResult.Describe(result.CompileDiagnostics));
        result.Extensions.Should().NotContain("class Localize").And.Contain("internal static class ApplicationDomain_Probe")
            .And.Contain("[global::System.Runtime.CompilerServices.ModuleInitializer]")
            .And.Contain("global::Sundew.GetText.LocalizeExtension.SetApplicationDomain(\"Probe\");");
    }

    [Test]
    public void Run_When_ExtensionsAreTurnedOff_Then_NothingIsGenerated()
    {
        var project = new AvaloniaTestProject().AsLibrary().AddControl("Panel", LibraryBody.Replace("l:", "sgt:"));
        project.Properties["SundewGetTextXamlExtensions"] = "false";

        var result = AvaloniaGeneratorHarness.Run(project);

        result.Extensions.Should().BeEmpty();
        result.GeneratorDiagnostics.Should().BeEmpty(AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    public void Run_When_TheXamlScanIsTurnedOff_Then_NothingIsGeneratedOrReported()
    {
        var project = new AvaloniaTestProject().AsLibrary().AddControl("Panel", """<TextBlock Text="{sgt:Localize '{}{Nope}'}" />""");
        project.Properties["SundewGetTextXaml"] = "false";

        var result = AvaloniaGeneratorHarness.Run(project);

        result.Extensions.Should().BeEmpty();
        result.GeneratorDiagnostics.Should().BeEmpty();
    }

    [Test]
    public void Run_When_TheRuntimeIsNotReferenced_Then_NothingIsGeneratedOrReported()
    {
        var project = new AvaloniaTestProject().AsLibrary().AddControl("Panel", """<TextBlock Text="{sgt:Localize '{}{Nope}'}" />""");
        project.WithoutRuntime = true;

        var result = AvaloniaGeneratorHarness.Run(project);

        result.Sources.Should().BeEmpty();
        result.GeneratorDiagnostics.Should().BeEmpty();
    }

    [Test]
    public void Run_When_AXamlFileIsNotAvaloniaXaml_Then_ItIsNotRead()
    {
        var project = new AvaloniaTestProject().AsLibrary();
        project.XamlFiles.Add(new XamlFile("C:/Probe/Views/Panel.axaml", AvaloniaTestProject.CreateControl("Panel", """<TextBlock Text="{sgt:Localize Open}" />"""), "None"));

        var result = AvaloniaGeneratorHarness.Run(project);

        result.Sources.Should().BeEmpty();
        result.GeneratorDiagnostics.Should().BeEmpty();
    }

    [Test]
    public void Run_When_ALibraryHasNoXaml_Then_NothingIsGenerated()
    {
        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AsLibrary());

        result.Sources.Should().BeEmpty();
    }

    [Test]
    public void Run_When_LibraryXamlUsesTheApplicationExtension_Then_SGT3010WarnsAtTheUsage()
    {
        var project = new AvaloniaTestProject().AsLibrary().AddControl("Panel", """<TextBlock Text="{sgt:Localize Open}" />""");

        var result = AvaloniaGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3010");
        var diagnostic = result.GeneratorDiagnostics.Single();
        diagnostic.GetMessage().Should().Contain("{l:Localize}").And.Contain("using:Probe.Library");
        Position(diagnostic).Should().Be(("C:/Probe/Views/Panel.axaml", 5, 12));
    }

    [Test]
    public void Run_When_TheLibraryHasATypeNamedLocalize_Then_SGT3013WarnsAndOnlyPluralIsGenerated()
    {
        var project = new AvaloniaTestProject("""
            namespace Probe.Library;

            public static class Localize
            {
            }
            """).AsLibrary().AddControl("Panel", """<TextBlock Text="{l:Plural One, Many, Count=3}" />""", "xmlns:l=\"using:Probe.Library\"");

        var result = AvaloniaGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3013");
        result.Extensions.Should().Contain("class Plural").And.NotContain("class Localize");
        result.CompileDiagnostics.Should().BeEmpty(AvaloniaHarnessResult.Describe(result.CompileDiagnostics));
    }

    [Test]
    [Arguments("", "Probe.Library", "namespace Probe.Library")]
    [Arguments("My.Lib", "Probe", "namespace My.Lib")]
    [Arguments("class.Lib", "Probe", "namespace @class.Lib")]
    public void Run_When_TheRootNamespaceVaries_Then_TheExtensionsAreInIt(string rootNamespace, string assemblyName, string expected)
    {
        var project = new AvaloniaTestProject().AsLibrary().AddControl("Panel", """<TextBlock Text="{l:Localize Open}" />""", "xmlns:l=\"using:" + (rootNamespace.Length == 0 ? assemblyName : rootNamespace) + "\"");
        project.Properties["RootNamespace"] = rootNamespace;
        project.AssemblyName = assemblyName;

        var result = AvaloniaGeneratorHarness.Run(project);

        result.Extensions.Should().Contain(expected);
        result.CompileDiagnostics.Should().BeEmpty(AvaloniaHarnessResult.Describe(result.CompileDiagnostics));
        result.GeneratorDiagnostics.Should().BeEmpty(AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    public void Run_When_AUsageHasTwoProblems_Then_EachIsReportedOnce()
    {
        var project = new AvaloniaTestProject().AsLibrary().AddControl("Panel", """<TextBlock Text="{sgt:Localize '{}{Nope}'}" />""");

        var result = AvaloniaGeneratorHarness.Run(project);

        result.Ids.Should().BeEquivalentTo("SGT3010", "SGT3002");
    }

    internal static (string Path, int Line, int Column) Position(Diagnostic diagnostic)
    {
        var span = diagnostic.Location.GetLineSpan();
        return (span.Path, span.StartLinePosition.Line + 1, span.StartLinePosition.Character + 1);
    }
}
