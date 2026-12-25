// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProjectEvaluationTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Inputs;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Extraction;
using Sundew.GetText.Extractor.Gettext;
using Sundew.GetText.Extractor.Inputs;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// MSBuild evaluates each project (<c>dotnet msbuild -getProperty -getItem</c>), so values from Directory.Build.props, imports and properties
/// are seen; a project with <c>TargetFrameworks</c> is evaluated per target framework; when the evaluation fails the .csproj is read as XML
/// with SGX0023. The tests named Real run dotnet; the others answer for it.
/// </summary>
public class ProjectEvaluationTest
{
    private const string DirectoryBuildProps = """
        <Project>
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
            <RootNamespace>Acme.$(MSBuildProjectName)</RootNamespace>
            <NoWarn>$(NoWarn);SGX0013</NoWarn>
            <GenerateTr>true</GenerateTr>
          </PropertyGroup>
          <ItemGroup>
            <SundewGetTextAlias Include="Tr" As="L" Generate="$(GenerateTr)" />
          </ItemGroup>
        </Project>
        """;

    [Test]
    public void Real_Resolve_When_DirectoryBuildPropsSetsValuesWithProperties_Then_MSBuildEvaluatesThem()
    {
        using var folder = new TempFolder();
        var props = folder.Write("Directory.Build.props", DirectoryBuildProps);
        var path = folder.Write("Core.Ui/Core.Ui.csproj", """<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup></Project>""");

        var inputs = InputResolver.Resolve(new[] { "." }, Array.Empty<string>(), Evaluating(folder, new ProcessRunner()));
        var xml = ProjectFile.Read(path);

        inputs.Diagnostics.Should().BeEmpty();
        var project = inputs.Projects.Single();
        project.IsEvaluated.Should().BeTrue();
        project.RootNamespace.Should().Be("Acme.Core.Ui");
        project.AssemblyName.Should().Be("Core.Ui");
        project.NoWarn.Should().Contain("SGX0013");
        project.Aliases.Should().Equal(new ProjectAlias("Tr", "L", "true", props, 1, 1));
        xml.RootNamespace.Should().Be("Core.Ui", "the .csproj alone does not set it");
        xml.Aliases.Should().BeEmpty();
    }

    [Test]
    public void Real_Resolve_When_TargetFrameworksAndAReferenceUnderATargetFrameworkCondition_Then_EachTargetFrameworkIsEvaluated()
    {
        using var folder = new TempFolder();
        folder.Write("Lib/Lib.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFrameworks>net10.0;net9.0</TargetFrameworks></PropertyGroup>
              <PropertyGroup Condition="'$(TargetFramework)' == 'net9.0'"><RootNamespace>Only.Net9</RootNamespace></PropertyGroup>
              <ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup>
              <ItemGroup Condition="'$(TargetFramework)' == 'net9.0'"><PackageReference Include="Sundew.GetText.Avalonia" /><PackageReference Include="Avalonia" /></ItemGroup>
              <ItemGroup Condition="'$(TargetFramework)' == 'net8.0'"><PackageReference Include="Microsoft.WindowsAppSDK" /></ItemGroup>
            </Project>
            """);

        var inputs = InputResolver.Resolve(new[] { "Lib/Lib.csproj" }, Array.Empty<string>(), Evaluating(folder, new ProcessRunner()));

        var project = inputs.Projects.Single();
        project.IsEvaluated.Should().BeTrue();
        project.UseAvalonia.Should().BeTrue("a reference of any target framework counts");
        project.ReferencesXamlRuntime.Should().BeTrue();
        project.UseWinUI.Should().BeFalse("no target framework is net8.0");
        project.RootNamespace.Should().Be("Lib", "a property comes from the first target framework");
    }

    [Test]
    public async Task Real_Run_When_TheRootNamespaceComesFromDirectoryBuildProps_Then_TheAppsXamlTextsGoToTheLibrarysDomain()
    {
        using var folder = new TempFolder();
        folder.Write("Directory.Build.props", DirectoryBuildProps);
        folder.Write("Ui/Ui.csproj", """<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><PackageReference Include="Avalonia" /><PackageReference Include="Sundew.GetText.Avalonia" /></ItemGroup></Project>""");
        folder.Write("Ui/Card.axaml", """<UserControl xmlns="https://github.com/avaloniaui" xmlns:l="using:Acme.Ui"><TextBlock Text="{l:Localize 'Card title'}" /></UserControl>""");
        folder.Write("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><OutputType>WinExe</OutputType></PropertyGroup>
              <ItemGroup><PackageReference Include="Avalonia" /><PackageReference Include="Sundew.GetText.Avalonia" /><ProjectReference Include="..\Ui\Ui.csproj" /></ItemGroup>
            </Project>
            """);
        folder.Write("App/MainWindow.axaml", """
            <Window xmlns="https://github.com/avaloniaui" xmlns:sgt="http://sundew.dev/gettext" xmlns:l="using:Acme.Ui">
              <StackPanel><TextBlock Text="{sgt:Localize 'App title'}" /><TextBlock Text="{l:Localize 'Open card'}" /></StackPanel>
            </Window>
            """);

        var xml = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", ".", "--check");
        var result = await SgxRun.WithEvaluationAsync(folder.Path, new ProcessRunner(), "extract", ".");

        xml.Error.Should().Contain(SgxDiagnostics.UnknownLibrary, "the .csproj alone gives the root namespace Ui");
        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Error.Should().BeEmpty();
        File.ReadAllText(folder.GetPath("Ui/Catalogs/Ui.pot")).Should().Contain("msgid \"Card title\"").And.Contain("msgid \"Open card\"");
        File.ReadAllText(folder.GetPath("App/Catalogs/App.pot")).Should().Contain("msgid \"App title\"").And.NotContain("Open card");
    }

    [Test]
    public void Resolve_When_TheEvaluationFails_Then_TheCsprojIsReadAsXmlWithAWarningUnlessItsNoWarnHasIt()
    {
        using var folder = new TempFolder();
        var app = folder.Write("App/App.csproj", """<Project Sdk="Missing.Sdk"><PropertyGroup><RootNamespace>My.App</RootNamespace></PropertyGroup><ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup></Project>""");
        folder.Write("Quiet/Quiet.csproj", """<Project Sdk="Missing.Sdk"><PropertyGroup><NoWarn>$(NoWarn);SGX0023</NoWarn></PropertyGroup><ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup></Project>""");
        folder.Write("Unrelated/Unrelated.csproj", """<Project Sdk="Missing.Sdk"><ItemGroup><PackageReference Include="Other.Package" /></ItemGroup></Project>""");
        var msbuild = new FakeMsBuild((path, _) => new ProcessResult(1, path + " : error MSB4236: The SDK 'Missing.Sdk' specified could not be found.\n", string.Empty, false));

        var inputs = InputResolver.Resolve(Array.Empty<string>(), Array.Empty<string>(), Evaluating(folder, msbuild));

        inputs.Projects.Select(x => x.Name).Should().Equal("App", "Quiet");
        inputs.Projects.Should().OnlyContain(x => !x.IsEvaluated);
        inputs.Projects[0].RootNamespace.Should().Be("My.App");
        inputs.Diagnostics.Select(x => (x.Id, x.Path, x.Level)).Should().Equal(new[] { (SgxDiagnostics.NotEvaluated, app, SgxDiagnosticLevel.Warning) }, "a project sgx does not use is not reported");
        inputs.Diagnostics[0].Message.Should().Contain("error MSB4236").And.Contain("sgx read the .csproj alone");
    }

    [Test]
    public async Task Run_When_DotnetCannotBeStarted_Then_EveryVerbSaysSoAndReadsTheXml()
    {
        using var folder = new TempFolder();
        var app = folder.Write("App/App.csproj", """<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup></Project>""");
        folder.Write("App/Main.cs", "class Main { void M() { _ = Sundew.GetText.Texts.L(\"Open\"); } }");

        var extract = await SgxRun.WithEvaluationAsync(folder.Path, NoProcessRunner.Instance, "extract", ".");
        var stats = await SgxRun.WithEvaluationAsync(folder.Path, NoProcessRunner.Instance, "stats", ".");
        var noMsBuild = await SgxRun.WithEvaluationAsync(folder.Path, NoProcessRunner.Instance, "extract", ".", "--no-msbuild");

        extract.ExitCode.Should().Be(ExitCodes.Success, extract.All);
        extract.Error.Should().Contain(app + "(1,1): warning SGX0023: MSBuild could not evaluate the project (dotnet could not be started: ");
        stats.Error.Should().Contain("warning SGX0023");
        noMsBuild.ExitCode.Should().Be(ExitCodes.Success, noMsBuild.All);
        noMsBuild.Error.Should().BeEmpty();
    }

    [Test]
    public void Resolve_When_TargetFrameworksAndItemsOfOtherFiles_Then_EachTargetFrameworkIsEvaluatedInTheProjectsFolderAndItemsKeepTheirFiles()
    {
        using var folder = new TempFolder();
        var path = folder.Write("P/P.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFrameworks>net10.0;net10.0-windows</TargetFrameworks></PropertyGroup>
              <ItemGroup>
                <SundewGetTextAlias Include="Tr" As="L" />
              </ItemGroup>
            </Project>
            """);
        var props = folder.GetPath("Directory.Build.props");
        var targets = folder.GetPath("packages/sundew.gettext/build/Sundew.GetText.targets");
        var alias = new[] { Item("Tr", path, ("As", "L")), Item("Translate", props, ("As", "LC")) };
        var catalogs = new[] { Item(@"Locales\da\P.mo", props, ("FullPath", folder.GetPath("P/Locales/da/P.mo")), ("RecursiveDir", @"da\")) };
        var defaultPo = new[] { Item(@"Catalogs\da.po", targets, ("FullPath", folder.GetPath("P/Catalogs/da.po"))) };
        var msbuild = new FakeMsBuild((_, targetFramework) => targetFramework switch
        {
            null => Evaluation(
                new() { ["TargetFrameworks"] = "net10.0;net10.0-windows", ["RootNamespace"] = "Acme.P", ["AssemblyName"] = "P" },
                new() { ["PackageReference"] = new[] { Item("Sundew.GetText", path) }, ["SundewGetTextAlias"] = alias }),
            "net10.0" => Evaluation(
                new() { ["TargetFramework"] = "net10.0", ["RootNamespace"] = "Acme.P", ["AssemblyName"] = "P" },
                new() { ["PackageReference"] = new[] { Item("Sundew.GetText", path) }, ["SundewGetTextAlias"] = alias, ["SundewGetTextCatalog"] = catalogs, ["SundewGetTextPo"] = defaultPo }),
            _ => Evaluation(
                new() { ["TargetFramework"] = targetFramework, ["RootNamespace"] = "Acme.P.Windows", ["AssemblyName"] = "P", ["UseWPF"] = "true" },
                new() { ["PackageReference"] = new[] { Item("Sundew.GetText", path), Item("Sundew.GetText.Wpf", path) }, ["SundewGetTextAlias"] = alias }),
        });

        var inputs = InputResolver.Resolve(new[] { "P/P.csproj" }, Array.Empty<string>(), Evaluating(folder, msbuild));

        var project = inputs.Projects.Single();
        project.RootNamespace.Should().Be("Acme.P");
        project.UseWpf.Should().BeTrue();
        project.ReferencesXamlRuntime.Should().BeTrue();
        project.Aliases.Should().Equal(new ProjectAlias("Tr", "L", null, path, 4, 5), new ProjectAlias("Translate", "LC", null, props, 1, 1));
        project.CatalogIncludes.Should().Equal(folder.GetPath("P/Locales/P.mo"));
        CatalogFolders.GetPotPath(project, "P", null).Should().Be(folder.GetPath("P/Locales/P.pot"));
        msbuild.Calls.Select(x => x.TargetFramework).Should().BeEquivalentTo(new[] { null, "net10.0", "net10.0-windows" });
        msbuild.Calls.Should().OnlyContain(x => Path.GetFileNameWithoutExtension(x.FileName) == "dotnet" && x.Arguments.Contains("-noAutoResponse") && x.WorkingDirectory == folder.GetPath("P") && x.Arguments.Contains("-getProperty:RootNamespace") && x.Arguments.Contains("-getItem:SundewGetTextAlias"));
    }

    [Test]
    public void Real_Resolve_When_SeveralAliasItemsHaveOneInclude_Then_AllCountWithTheirLines()
    {
        // Also one that only another target framework has: its Include is that of an item every target framework has.
        using var folder = new TempFolder();
        var props = folder.Write("Directory.Build.props", """<Project><ItemGroup><SundewGetTextAlias Include="L" As="Shared" /><SundewGetTextAlias Include="L" As="Common" /></ItemGroup></Project>""");
        var path = folder.Write("Lib/Lib.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFrameworks>net10.0;net9.0</TargetFrameworks></PropertyGroup>
              <ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup>
              <ItemGroup>
                <SundewGetTextAlias Include="L" As="Never" Condition="'$(TargetFramework)' == 'net8.0'" />
                <SundewGetTextAlias Include="L" As="Tr" />
                <SundewGetTextAlias Include="L" As="Translate" />
                <SundewGetTextAlias Include="L" As="Translate" Generate="true" Condition="'$(TargetFramework)' == 'net9.0'" />
                <SundewGetTextAlias Include="L" As="Tr9" Condition="'$(TargetFramework)' == 'net9.0'" />
              </ItemGroup>
            </Project>
            """);

        var inputs = InputResolver.Resolve(new[] { "Lib/Lib.csproj" }, Array.Empty<string>(), Evaluating(folder, new ProcessRunner()));

        inputs.Projects.Single().Aliases.Should().Equal(
            new ProjectAlias("L", "Shared", null, props, 1, 1),
            new ProjectAlias("L", "Common", null, props, 1, 1),
            new ProjectAlias("L", "Tr", null, path, 6, 5),
            new ProjectAlias("L", "Translate", null, path, 7, 5),
            new ProjectAlias("L", "Translate", "true", path, 8, 5),
            new ProjectAlias("L", "Tr9", null, path, 9, 5));
    }

    [Test]
    public async Task Run_When_NoMsBuildIsGiven_Then_WhatDirectoryBuildPropsSetsIsMissedWithoutAWarningAndTheOldNameIsUnknown()
    {
        using var folder = new TempFolder();
        folder.Write("Directory.Build.props", DirectoryBuildProps.Replace("</PropertyGroup>", "<AssemblyName>Acme.App</AssemblyName></PropertyGroup>"));
        folder.Write("App/App.csproj", """<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup></Project>""");
        folder.Write("App/Main.cs", "class Main { void M(Strings s) { _ = Sundew.GetText.Texts.L(\"Open\"); s.Tr(\"Save\"); } }");

        var alone = await SgxRun.WithEvaluationAsync(folder.Path, NoProcessRunner.Instance, "extract", ".", "--no-msbuild");
        var evaluated = await SgxRun.WithEvaluationAsync(folder.Path, new ProcessRunner(), "extract", ".");
        var oldName = await SgxRun.WithEvaluationAsync(folder.Path, NoProcessRunner.Instance, "extract", ".", "--no-evaluate");

        alone.ExitCode.Should().Be(ExitCodes.Success, alone.All);
        alone.Error.Should().BeEmpty();
        File.ReadAllText(folder.GetPath("App/Catalogs/App.pot")).Should().Contain("msgid \"Open\"").And.NotContain("Save");
        evaluated.ExitCode.Should().Be(ExitCodes.Success, evaluated.All);
        File.ReadAllText(folder.GetPath("App/Catalogs/Acme.App.pot")).Should().Contain("msgid \"Open\"").And.Contain("msgid \"Save\"");
        oldName.ExitCode.Should().Be(ExitCodes.Usage);
        oldName.All.Should().Contain("The option does not exist: --no-evaluate");
    }

    [Test]
    public void Resolve_When_TheSundewGetTextReferenceIsUnderATargetFrameworkCondition_Then_EachTargetFrameworkIsEvaluatedAndTheProjectIsInScope()
    {
        using var folder = new TempFolder();
        var path = folder.Write("Lib/Lib.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFrameworks>net10.0;net8.0</TargetFrameworks></PropertyGroup>
              <ItemGroup Condition="'$(TargetFramework)' == 'net10.0'"><PackageReference Include="Sundew.GetText" /></ItemGroup>
            </Project>
            """);
        var msbuild = new FakeMsBuild((_, targetFramework) => targetFramework switch
        {
            null => Evaluation(new() { ["TargetFrameworks"] = "net10.0;net8.0" }, new()),
            "net10.0" => Evaluation(new() { ["TargetFramework"] = "net10.0" }, new() { ["PackageReference"] = new[] { Item("Sundew.GetText", path) } }),
            _ => Evaluation(new() { ["TargetFramework"] = targetFramework }, new()),
        });

        var inputs = InputResolver.Resolve(new[] { "." }, Array.Empty<string>(), Evaluating(folder, msbuild));

        inputs.Projects.Select(x => x.Name).Should().Equal("Lib");
        inputs.Projects[0].IsEvaluated.Should().BeTrue();
        msbuild.Calls.Select(x => x.TargetFramework).Should().BeEquivalentTo(new[] { null, "net10.0", "net8.0" });
    }

    [Test]
    public void Resolve_When_AProjectFilterIsGiven_Then_OnlyTheSelectedProjectsAndTheProjectsTheyReferenceAreEvaluatedWithTheSolutionsProperties()
    {
        using var folder = new TempFolder();
        var solution = folder.Write("All.slnx", """<Solution><Project Path="App/App.csproj" /><Project Path="Lib/Lib.csproj" /><Project Path="Core/Core.csproj" /><Project Path="Other/Other.csproj" /></Solution>""");
        var app = folder.Write("App/App.csproj", """<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><PackageReference Include="Sundew.GetText" /><ProjectReference Include="..\Lib\Lib.csproj" /></ItemGroup></Project>""");
        var lib = folder.Write("Lib/Lib.csproj", """<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><PackageReference Include="Sundew.GetText" /><ProjectReference Include="..\Core\Core.csproj" /></ItemGroup></Project>""");
        var core = folder.Write("Core/Core.csproj", """<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup></Project>""");
        folder.Write("Other/Other.csproj", """<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup></Project>""");
        var references = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase) { [app] = lib, [lib] = core, [core] = null };
        var msbuild = new FakeMsBuild((path, _) =>
        {
            var items = new Dictionary<string, Dictionary<string, string>[]> { ["PackageReference"] = new[] { Item("Sundew.GetText", path) } };
            if (references.TryGetValue(path, out var reference) && reference != null)
            {
                items["ProjectReference"] = new[] { Item(Path.GetRelativePath(Path.GetDirectoryName(path)!, reference), path, ("FullPath", reference)) };
            }

            return Evaluation(new() { ["RootNamespace"] = "Acme." + Path.GetFileNameWithoutExtension(path) }, items);
        });

        var inputs = InputResolver.Resolve(new[] { "All.slnx" }, new[] { "App" }, Evaluating(folder, msbuild));

        inputs.Projects.Select(x => x.Name).Should().Equal("App");
        inputs.AllProjects.Select(x => (x.Name, x.IsEvaluated)).Should().Equal(("App", true), ("Lib", true), ("Core", true), ("Other", false));
        msbuild.Calls.Select(x => x.Arguments[1]).Should().Equal(app, lib, core);
        msbuild.Calls.Should().OnlyContain(x =>
            x.Arguments.Contains("-property:SolutionDir=" + folder.Path + Path.DirectorySeparatorChar)
            && x.Arguments.Contains("-property:SolutionPath=" + solution)
            && x.Arguments.Contains("-property:SolutionName=All")
            && x.Arguments.Contains("-property:SolutionFileName=All.slnx")
            && x.Arguments.Contains("-property:SolutionExt=.slnx"));
    }

    [Test]
    public void Real_Resolve_When_ProjectsOfASolutionUseSolutionDir_Then_TheyAreEvaluatedAsTheSolutionBuildsThemAndOnlyTheProjectsInScopeAreReported()
    {
        using var folder = new TempFolder();
        folder.Write("build/common.props", """<Project><PropertyGroup><RootNamespace>Acme.$(MSBuildProjectName)</RootNamespace></PropertyGroup></Project>""");
        folder.Write("R.slnx", """<Solution><Project Path="A/A.csproj" /><Project Path="Tests/Tests.csproj" /></Solution>""");
        folder.Write("A/A.csproj", """<Project Sdk="Microsoft.NET.Sdk"><Import Project="$(SolutionDir)build\common.props" /><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup></Project>""");
        folder.Write("Tests/Tests.csproj", """<Project Sdk="Microsoft.NET.Sdk"><Import Project="$(SolutionDir)build\missing.props" /><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>""");

        var inputs = InputResolver.Resolve(new[] { "R.slnx" }, Array.Empty<string>(), Evaluating(folder, new ProcessRunner()));

        inputs.Diagnostics.Should().BeEmpty("Tests does not use Sundew.GetText");
        var project = inputs.Projects.Single();
        project.IsEvaluated.Should().BeTrue();
        project.RootNamespace.Should().Be("Acme.A");
    }

    [Test]
    public void Real_Resolve_When_ADirectoryBuildRspAddsSwitches_Then_MSBuildDoesNotReadIt()
    {
        using var folder = new TempFolder();
        folder.Write("Directory.Build.rsp", "-bl:rsp.binlog");
        folder.Write("Lib/Lib.csproj", """<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup></Project>""");

        var inputs = InputResolver.Resolve(new[] { "." }, Array.Empty<string>(), Evaluating(folder, new ProcessRunner()));

        inputs.Diagnostics.Should().BeEmpty();
        inputs.Projects.Single().IsEvaluated.Should().BeTrue();
        Directory.GetFiles(folder.Path, "*.binlog", SearchOption.AllDirectories).Should().BeEmpty();
    }

    [Test]
    [Arguments(155, "5.0.301 [C:\\Program Files\\dotnet\\sdk]\n", "The command could not be loaded, possibly because:\n  * You intended to execute a .NET SDK command:\n      A compatible .NET SDK was not found.\n\nRequested SDK version: 9.0.100\nglobal.json file: C:\\r\\global.json\n", "(A compatible .NET SDK was not found. Requested SDK version: 9.0.100)")]
    [Arguments(1, "MSBUILD : error MSB1001: Unknown switch.\n", "", "(MSBUILD : error MSB1001: Unknown switch; sgx needs the .NET 8 SDK or later)")]
    public void Resolve_When_DotnetCannotRunTheSdk_Then_TheWarningSaysWhy(int exitCode, string output, string error, string expected)
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", """<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup></Project>""");
        var msbuild = new FakeMsBuild((_, _) => new ProcessResult(exitCode, output, error, false));

        var inputs = InputResolver.Resolve(new[] { "." }, Array.Empty<string>(), Evaluating(folder, msbuild));

        inputs.Diagnostics.Single().Message.Should().Contain(expected);
    }

    [Test]
    public void GetDotnet_When_DotnetHostPathIsNotSet_Then_PathWinsThenDotnetRootThenTheRuntimesOwn()
    {
        using var folder = new TempFolder();
        var onPath = folder.Write("path/dotnet.exe", string.Empty);
        var inRoot = folder.Write("root/dotnet.exe", string.Empty);
        var variables = new Dictionary<string, string?> { ["PATH"] = folder.GetPath("empty") + Path.PathSeparator + folder.GetPath("path"), ["DOTNET_ROOT"] = folder.GetPath("root") };

        var withPath = ProjectEvaluator.GetDotnet(new SgxEnvironment { IsWindows = true, GetVariable = x => variables.GetValueOrDefault(x) });
        variables.Remove("PATH");
        var withRoot = ProjectEvaluator.GetDotnet(new SgxEnvironment { IsWindows = true, GetVariable = x => variables.GetValueOrDefault(x) });
        variables.Remove("DOTNET_ROOT");
        var withRuntime = ProjectEvaluator.GetDotnet(new SgxEnvironment { IsWindows = OperatingSystem.IsWindows(), GetVariable = x => variables.GetValueOrDefault(x) });

        withPath.Should().Be(onPath);
        withRoot.Should().Be(inRoot);
        File.Exists(withRuntime).Should().BeTrue(withRuntime + " is the dotnet of the runtime the tests run on");
    }

    private static SgxEnvironment Evaluating(TempFolder folder, IProcessRunner processRunner)
    {
        return new SgxEnvironment { CurrentDirectory = folder.Path, ProcessRunner = processRunner, EvaluateProjects = true };
    }

    private static Dictionary<string, string> Item(string identity, string definingFile, params (string Name, string Value)[] metadata)
    {
        var item = new Dictionary<string, string> { ["Identity"] = identity, ["DefiningProjectFullPath"] = definingFile };
        foreach (var (name, value) in metadata)
        {
            item[name] = value;
        }

        return item;
    }

    private static ProcessResult Evaluation(Dictionary<string, string> properties, Dictionary<string, Dictionary<string, string>[]> items)
    {
        return new ProcessResult(0, JsonSerializer.Serialize(new { Properties = properties, Items = items }), string.Empty, false);
    }

    /// <summary>
    /// Answers for dotnet msbuild.
    /// </summary>
    private sealed class FakeMsBuild : IProcessRunner
    {
        private readonly Func<string, string?, ProcessResult> answer;

        public FakeMsBuild(Func<string, string?, ProcessResult> answer)
        {
            this.answer = answer;
        }

        public List<(string FileName, string WorkingDirectory, string? TargetFramework, IReadOnlyList<string> Arguments)> Calls { get; } = new List<(string FileName, string WorkingDirectory, string? TargetFramework, IReadOnlyList<string> Arguments)>();

        public Task<ProcessResult> RunAsync(string fileName, IReadOnlyList<string> arguments, string workingDirectory, IReadOnlyDictionary<string, string?> environment, TimeSpan timeout)
        {
            var targetFramework = arguments.FirstOrDefault(x => x.StartsWith("-property:TargetFramework=", StringComparison.Ordinal))?.Substring(26);
            lock (this.Calls)
            {
                this.Calls.Add((fileName, workingDirectory, targetFramework, arguments));
            }

            return Task.FromResult(this.answer(arguments[1], targetFramework));
        }
    }
}
