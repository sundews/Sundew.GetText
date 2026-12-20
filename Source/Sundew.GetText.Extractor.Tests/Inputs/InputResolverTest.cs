// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InputResolverTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Inputs;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Extraction;
using Sundew.GetText.Extractor.Inputs;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Inputs resolve to projects (3.3): solutions, projects and folders; the projects in scope; where a domain's .pot goes (U7).
/// </summary>
public class InputResolverTest
{
    private const string App = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup><UseWPF>true</UseWPF></PropertyGroup>
          <ItemGroup><PackageReference Include="Sundew.GetText.Wpf" /></ItemGroup>
        </Project>
        """;

    private const string Library = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup><AssemblyName>My.Library</AssemblyName><RootNamespace>My.Lib</RootNamespace></PropertyGroup>
          <ItemGroup><ProjectReference Include="..\Sundew.GetText\Sundew.GetText.csproj" /></ItemGroup>
          <ItemGroup><SundewGetTextCatalog Include="Locales\*\*.mo" /></ItemGroup>
        </Project>
        """;

    private const string Tests = """
        <Project Sdk="Microsoft.NET.Sdk">
          <ItemGroup><PackageReference Include="Sundew.GetText" /><PackageReference Include="TUnit" /></ItemGroup>
        </Project>
        """;

    private const string Unrelated = """<Project Sdk="Microsoft.NET.Sdk" />""";

    [Test]
    public void Resolve_When_Slnx_Then_ProjectsInScopeAreItsProjectsThatUseSundewGetTextAndAreNotTests()
    {
        using var folder = CreateSolution();
        folder.Write("All.slnx", """
            <Solution>
              <Project Path="App/App.csproj" />
              <Folder Name="/lib/"><Project Path="Lib\Lib.csproj" /></Folder>
              <Project Path="App.Tests/App.Tests.csproj" />
              <Project Path="Other/Other.csproj" />
            </Solution>
            """);

        var inputs = InputResolver.Resolve(new[] { "All.slnx" }, Array.Empty<string>(), Environment(folder));

        inputs.Projects.Select(x => x.Name).Should().Equal("App", "Lib");
        inputs.AllProjects.Should().HaveCount(4);
        inputs.Projects[0].UseWpf.Should().BeTrue();
        inputs.Projects[1].AssemblyName.Should().Be("My.Library");
        inputs.Projects[1].RootNamespace.Should().Be("My.Lib");
    }

    [Test]
    public void Resolve_When_Sln_Then_ItsProjectsAreRead()
    {
        using var folder = CreateSolution();
        folder.Write("All.sln", """
            Microsoft Visual Studio Solution File, Format Version 12.00
            Project("{9A19103F-16F7-4668-BE54-9A1E7A4F7556}") = "App", "App\App.csproj", "{11111111-1111-1111-1111-111111111111}"
            EndProject
            Project("{9A19103F-16F7-4668-BE54-9A1E7A4F7556}") = "Lib", "Lib\Lib.csproj", "{22222222-2222-2222-2222-222222222222}"
            EndProject
            """);

        var inputs = InputResolver.Resolve(new[] { "All.sln" }, Array.Empty<string>(), Environment(folder));

        inputs.Projects.Select(x => x.Name).Should().Equal("App", "Lib");
    }

    [Test]
    public void Resolve_When_FolderWithoutSolution_Then_EveryProjectBelowIsFoundAndFilteredByProjectGlobs()
    {
        using var folder = CreateSolution();

        var all = InputResolver.Resolve(Array.Empty<string>(), Array.Empty<string>(), Environment(folder));
        var filtered = InputResolver.Resolve(new[] { "." }, new[] { "L*" }, Environment(folder));
        var named = InputResolver.Resolve(new[] { "Other/Other.csproj" }, Array.Empty<string>(), Environment(folder));

        all.Projects.Select(x => x.Name).Should().Equal("App", "Lib");
        filtered.Projects.Select(x => x.Name).Should().Equal("Lib");
        named.Projects.Select(x => x.Name).Should().Equal("Other");
    }

    [Test]
    public void Resolve_When_AProjectSetsSundewGetTextExtractToFalse_Then_ItIsSkippedUnlessNamedAsAnInput()
    {
        using var folder = CreateSolution();
        folder.Write("Core/Core.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><SundewGetTextExtract>false</SundewGetTextExtract></PropertyGroup>
              <ItemGroup><ProjectReference Include="..\Sundew.GetText\Sundew.GetText.csproj" /></ItemGroup>
            </Project>
            """);

        var all = InputResolver.Resolve(Array.Empty<string>(), Array.Empty<string>(), Environment(folder));
        var filtered = InputResolver.Resolve(new[] { "." }, new[] { "C*" }, Environment(folder));
        var named = InputResolver.Resolve(new[] { "Core/Core.csproj" }, Array.Empty<string>(), Environment(folder));

        all.Projects.Select(x => x.Name).Should().Equal("App", "Lib");
        all.AllProjects.Select(x => x.Name).Should().Contain("Core", "an opted-out project still owns its domain");
        all.Notes.Should().Equal(new InputNote("Skipped: " + folder.GetPath("Core/Core.csproj") + " has SundewGetTextExtract=false.", true));
        filtered.Projects.Should().BeEmpty();
        named.Projects.Select(x => x.Name).Should().Equal("Core");
        named.Notes.Should().Equal(new InputNote("Note: " + folder.GetPath("Core/Core.csproj") + " has SundewGetTextExtract=false; it is used because it was named as an input.", true));
    }

    [Test]
    public async Task Run_When_AnOptedOutProjectHasCatalogs_Then_EveryVerbSaysSoWhileVerboseNamesTheOthers()
    {
        using var folder = new TempFolder();
        var core = folder.Write("Core/Core.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><SundewGetTextExtract>false</SundewGetTextExtract></PropertyGroup><ItemGroup><PackageReference Include=\"Sundew.GetText\" /></ItemGroup></Project>");
        var pot = folder.Write("Core/Catalogs/Core.pot", "msgid \"\"\nmsgstr \"\"\n");
        folder.Write("Core/Catalogs/da.po", "msgid \"\"\nmsgstr \"\"\n");
        var plain = folder.Write("Plain/Plain.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><SundewGetTextExtract>false</SundewGetTextExtract></PropertyGroup><ItemGroup><PackageReference Include=\"Sundew.GetText\" /></ItemGroup></Project>");

        var stats = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "stats", ".", "--check");
        var update = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "update", ".", "-v");

        stats.Output.Should().Contain("Nothing to count");
        stats.Error.Should().Contain("Note: " + core + " has SundewGetTextExtract=false, so sgx leaves its catalogs alone (" + pot + ", ")
            .And.NotContain(plain, "a project without catalogs is named only with -v");
        update.Error.Should().Contain("Skipped: " + plain + " has SundewGetTextExtract=false.").And.Contain("Note: " + core);
    }

    [Test]
    [Arguments("<PropertyGroup><SundewGetTextExtract>false</SundewGetTextExtract></PropertyGroup>", true)]
    [Arguments("<PropertyGroup><SundewGetTextExtract> False </SundewGetTextExtract></PropertyGroup>", true)]
    [Arguments("<PropertyGroup><SundewGetTextExtract>true</SundewGetTextExtract></PropertyGroup>", false)]
    [Arguments("<PropertyGroup><SundewGetTextExtract>$(NoSgx)</SundewGetTextExtract></PropertyGroup>", false)]
    [Arguments("<PropertyGroup><SundewGetTextExtract>true</SundewGetTextExtract></PropertyGroup><PropertyGroup><SundewGetTextExtract>false</SundewGetTextExtract></PropertyGroup>", true)]
    [Arguments("<PropertyGroup><SundewGetTextExtract>false</SundewGetTextExtract></PropertyGroup><PropertyGroup><SundewGetTextExtract>true</SundewGetTextExtract></PropertyGroup>", false)]
    [Arguments("", false)]
    public void Read_When_SundewGetTextExtractIsSet_Then_OnlyALastValueOfFalseOptsOut(string propertyGroups, bool expected)
    {
        using var folder = new TempFolder();
        var path = folder.Write("P/P.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\">" + propertyGroups + "<ItemGroup><PackageReference Include=\"Sundew.GetText\" /></ItemGroup></Project>");

        var project = ProjectFile.Read(path);

        project.ExtractDisabled.Should().Be(expected);
        project.IsInScope.Should().Be(!expected);
    }

    [Test]
    public void Read_When_NoWarnListsIds_Then_TheyAreReadAsCscReadsThemWithoutProperties()
    {
        using var folder = new TempFolder();
        var path = folder.Write("P/P.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><NoWarn>$(NoWarn);SGX0001, SGX0007;CS1591</NoWarn></PropertyGroup></Project>");

        var project = ProjectFile.Read(path);

        project.NoWarn.Should().BeEquivalentTo(new[] { "SGX0001", "SGX0007", "CS1591" });
    }

    [Test]
    [Arguments("<PropertyGroup><NoWarn>$(NoWarn);SGX0001</NoWarn></PropertyGroup><PropertyGroup Condition=\"'$(Configuration)' == 'Release'\"><NoWarn>$(NoWarn);CS1591</NoWarn></PropertyGroup>", "SGX0001;CS1591")]
    [Arguments("<PropertyGroup><NoWarn>SGX0001</NoWarn></PropertyGroup><PropertyGroup><NoWarn>$(NoWarn);CS1591</NoWarn></PropertyGroup>", "SGX0001;CS1591")]
    [Arguments("<PropertyGroup><NoWarn>SGX0001</NoWarn></PropertyGroup><PropertyGroup><NoWarn Condition=\"'$(X)' == 'y'\">CS1591</NoWarn></PropertyGroup>", "SGX0001;CS1591")]
    [Arguments("<PropertyGroup><NoWarn>SGX0001</NoWarn></PropertyGroup><PropertyGroup><NoWarn>CS1591</NoWarn></PropertyGroup>", "CS1591")]
    public void Read_When_SeveralNoWarnsBuildItUp_Then_TheyAddUpAsInMsBuild(string propertyGroups, string expected)
    {
        using var folder = new TempFolder();
        var path = folder.Write("P/P.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\">" + propertyGroups + "</Project>");

        var project = ProjectFile.Read(path);

        project.NoWarn.Should().BeEquivalentTo(expected.Split(';'));
    }

    [Test]
    public void Read_When_NoWarnIsWrittenInLowerCase_Then_ItMatchesAsCscMatchesIt()
    {
        using var folder = new TempFolder();
        var path = folder.Write("P/P.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><NoWarn>$(NoWarn);sgx0001</NoWarn></PropertyGroup></Project>");

        var project = ProjectFile.Read(path);

        project.NoWarn.Contains("SGX0001").Should().BeTrue("csc's NoWarn is case-insensitive, unlike #pragma warning");
    }

    [Test]
    public void Resolve_When_InputDoesNotExist_Then_ItThrows()
    {
        using var folder = new TempFolder();

        var act = () => InputResolver.Resolve(new[] { "Missing.slnx" }, Array.Empty<string>(), Environment(folder));

        act.Should().Throw<FileNotFoundException>();
    }

    [Test]
    public void GetSourceFiles_When_ProjectHasBinObjAndNestedProjects_Then_OnlyItsOwnSourcesAreRead()
    {
        using var folder = new TempFolder();
        folder.Write("P/P.csproj", App);
        folder.Write("P/A.cs", string.Empty);
        folder.Write("P/Views/V.xaml", string.Empty);
        folder.Write("P/Views/W.axaml", string.Empty);
        folder.Write("P/obj/G.cs", string.Empty);
        folder.Write("P/bin/B.cs", string.Empty);
        folder.Write("P/Nested/N.csproj", App);
        folder.Write("P/Nested/N.cs", string.Empty);

        var files = InputResolver.GetSourceFiles(ProjectFile.Read(folder.GetPath("P/P.csproj")));

        files.Select(x => Path.GetRelativePath(folder.Path, x).Replace('\\', '/')).Should().Equal("P/A.cs", "P/Views/V.xaml", "P/Views/W.axaml");
    }

    [Test]
    public void GetPotPath_When_Rules_Then_CatalogsOptionThenExistingPotThenCatalogItemThenCatalogsFolder()
    {
        using var folder = CreateSolution();
        var app = ProjectFile.Read(folder.GetPath("App/App.csproj"));
        var library = ProjectFile.Read(folder.GetPath("Lib/Lib.csproj"));

        CatalogFolders.GetPotPath(app, "App", "Texts").Should().Be(folder.GetPath("App/Texts/App.pot"));
        CatalogFolders.GetPotPath(app, "App", null).Should().Be(folder.GetPath("App/Catalogs/App.pot"));
        CatalogFolders.GetPotPath(library, "My.Library", null).Should().Be(folder.GetPath("Lib/Locales/My.Library.pot"));
        folder.Write("App/Resources/Po/App.pot", string.Empty);
        CatalogFolders.GetPotPath(app, "App", null).Should().Be(folder.GetPath("App/Resources/Po/App.pot"));
    }

    private static TempFolder CreateSolution()
    {
        var folder = new TempFolder();
        folder.Write("App/App.csproj", App);
        folder.Write("Lib/Lib.csproj", Library);
        folder.Write("App.Tests/App.Tests.csproj", Tests);
        folder.Write("Other/Other.csproj", Unrelated);
        return folder;
    }

    private static SgxEnvironment Environment(TempFolder folder)
    {
        return new SgxEnvironment { CurrentDirectory = folder.Path };
    }
}
