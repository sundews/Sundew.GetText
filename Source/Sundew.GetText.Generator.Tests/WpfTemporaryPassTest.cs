// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WpfTemporaryPassTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests;

using AwesomeAssertions;
using Sundew.GetText.Generator.Naming;
using Sundew.GetText.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// WPF's temporary project (<c>&lt;Project&gt;_&lt;random&gt;_wpftmp</c>) sets RootNamespace before the SDK's props, so a Directory.Build.props
/// that sets it from MSBuildProjectName gives it the temporary name. Texts must land in the real namespace in both builds.
/// </summary>
public class WpfTemporaryPassTest
{
    private const string Usage = """
        namespace Core.Ui;

        public static class Usage
        {
            public static string Domain => Texts.Domain;
        }
        """;

    [Test]
    [Arguments("Core.Ui.Wpf")]
    [Arguments("")]
    public void Generate_When_TheTemporaryPassGetsARootNamespaceWithTheTemporaryName_Then_TextsIsInTheRealNamespace(string targetAssemblyProjectName)
    {
        var project = new TestProject(Usage) { AssemblyName = "Core.Ui.Wpf" };
        project.Properties["RootNamespace"] = "Core.Ui_ab12cd34_wpftmp";
        project.Properties["MSBuildProjectName"] = "Core.Ui.Wpf_ab12cd34_wpftmp";
        project.Properties["_TargetAssemblyProjectName"] = targetAssemblyProjectName;

        var result = GeneratorHarness.Run(project);

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources["Texts.g.cs"].Should().Contain("namespace Core.Ui\r\n").And.Contain("public const string Domain = \"Core.Ui.Wpf\";");
        result.Sources["Texts.GlobalUsing.g.cs"].Should().Contain("global using static global::Core.Ui.Texts;");
    }

    [Test]
    public void Generate_When_TheTemporaryPassGetsTheSdkDefaultRootNamespace_Then_TextsIsInTheProjectsNamespace()
    {
        // An SDK whose WPF does not pass RootNamespace leaves the SDK's default, the temporary project name.
        var project = new TestProject("namespace Probe; public static class Usage { public static string Domain => Texts.Domain; }") { AssemblyName = "Probe" };
        project.Properties["RootNamespace"] = "Probe_ab12cd34_wpftmp";
        project.Properties["MSBuildProjectName"] = "Probe_ab12cd34_wpftmp";

        var result = GeneratorHarness.Run(project);

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources["Texts.g.cs"].Should().Contain("namespace Probe\r\n");
    }

    [Test]
    public void Generate_When_TheTemporaryNameIsInsideTheRootNamespace_Then_ItIsRemovedThere()
    {
        var project = new TestProject { AssemblyName = "Views" };
        project.Properties["RootNamespace"] = "Company.Views_ab12cd34_wpftmp.Ui";
        project.Properties["MSBuildProjectName"] = "Views_ab12cd34_wpftmp";
        project.Properties["_TargetAssemblyProjectName"] = "Views";

        var result = GeneratorHarness.Run(project);

        result.Sources["Texts.g.cs"].Should().Contain("namespace Company.Views.Ui\r\n");
    }

    [Test]
    public void Generate_When_ItIsTheRealBuild_Then_TheRootNamespaceIsKept()
    {
        var project = new TestProject();
        project.Properties["RootNamespace"] = "Probe_ab12cd34_wpftmp";
        project.Properties["MSBuildProjectName"] = "Probe";

        var result = GeneratorHarness.Run(project);

        result.Sources["Texts.g.cs"].Should().Contain("namespace Probe_ab12cd34_wpftmp\r\n");
    }

    [Test]
    [Arguments("Core.Ui.Wpf_ab12cd34_wpftmp", "Core.Ui.Wpf", "_ab12cd34_wpftmp")]
    [Arguments("Core.Ui.Wpf_ab12cd34_wpftmp", "", "_ab12cd34_wpftmp")]
    [Arguments("My_App_ab12cd34_wpftmp", "My_App", "_ab12cd34_wpftmp")]
    [Arguments("My_App_ab12cd34_wpftmp", "", "_ab12cd34_wpftmp")]
    [Arguments("Other_ab12cd34_wpftmp", "Core.Ui.Wpf", "_ab12cd34_wpftmp")]
    [Arguments("_wpftmp", "", "_wpftmp")]
    [Arguments("Core.Ui.Wpf", "", "")]
    [Arguments("", "", "")]
    public void GetWpfTemporarySuffix_Then_ItIsWhatWpfAppendedToTheProjectName(string projectName, string targetAssemblyProjectName, string expected)
    {
        ProjectNamespace.GetWpfTemporarySuffix(projectName, targetAssemblyProjectName).Should().Be(expected);
    }
}
