// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtractCommandTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.CommandLine;

using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Po;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// <c>sgx extract</c> end to end in a temporary folder: one .pot per domain, written only when its entries change (5.4), and the exit codes
/// of 3.2.
/// </summary>
public class ExtractCommandTest
{
    private static readonly DateTimeOffset Saturday = new DateTimeOffset(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Sunday = new DateTimeOffset(2026, 12, 20, 11, 30, 0, TimeSpan.Zero);

    [Test]
    public async Task Run_When_ProjectWithCSharpAndXaml_Then_OnePotPerDomainIsWritten()
    {
        using var folder = CreateProject();

        var (exitCode, _, error) = await Run(folder, Saturday, "extract", "--foreign-domains", "App/App.csproj");

        exitCode.Should().Be(ExitCodes.Success, error);
        var pot = PoReader.ReadFile(folder.GetPath("App/Catalogs/App.pot"));
        pot.HeaderFields.Get("POT-Creation-Date").Should().Be("2026-12-19 10:00+0000");
        pot.Entries.Select(x => (x.Context ?? "~") + "|" + x.Id + "|" + string.Join(",", x.Flags) + "|" + string.Join(" ", x.References)).Should().Equal(
            "~|Hello {name}|python-brace-format|../Code.cs:8",
            "~|Open||../Code.cs:7 ../Views/Main.xaml:2",
            "~|Total: {0:N2}|csharp-format|../Views/Main.xaml:3",
            "Status|Done||../Code.cs:15",
            "Status|In progress||../Code.cs:14");
        PoReader.ReadFile(folder.GetPath("App/Catalogs/Shared.pot")).Entries.Single().Id.Should().Be("Shared text");
        File.ReadAllText(folder.GetPath("App/Catalogs/App.pot")).Should().NotContain("\r");
    }

    [Test]
    public async Task Run_When_EntriesAreUnchanged_Then_TheFileIsNotTouchedAndTheDateStays()
    {
        using var folder = CreateProject();
        await Run(folder, Saturday, "extract", "App/App.csproj");
        var path = folder.GetPath("App/Catalogs/App.pot");
        var written = File.GetLastWriteTimeUtc(path);
        File.SetLastWriteTimeUtc(path, written.AddHours(-1));

        var (exitCode, output, _) = await Run(folder, Sunday, "extract", "App/App.csproj");

        exitCode.Should().Be(ExitCodes.Success);
        File.GetLastWriteTimeUtc(path).Should().Be(written.AddHours(-1));
        output.Should().Contain("Unchanged: " + path);
    }

    [Test]
    public async Task Run_When_AnEntryChanges_Then_TheDateMovesAndCheckReportsIt()
    {
        using var folder = CreateProject();
        await Run(folder, Saturday, "extract", "App/App.csproj");
        folder.Write("App/More.cs", "public static class More { public static object Run() => Texts.L(\"New\"); }");

        var (checkExitCode, _, _) = await Run(folder, Sunday, "extract", "--check", "App/App.csproj");
        var unchangedByCheck = PoReader.ReadFile(folder.GetPath("App/Catalogs/App.pot"));
        var (exitCode, _, _) = await Run(folder, Sunday, "x", "App/App.csproj");

        checkExitCode.Should().Be(ExitCodes.Findings);
        unchangedByCheck.Entries.Should().NotContain(x => x.Id == "New");
        exitCode.Should().Be(ExitCodes.Success);
        var pot = PoReader.ReadFile(folder.GetPath("App/Catalogs/App.pot"));
        pot.HeaderFields.Get("POT-Creation-Date").Should().Be("2026-12-20 11:30+0000");
        pot.Entries.Should().Contain(x => x.Id == "New");
        File.Exists(folder.GetPath("App/Catalogs/App.pot.bak")).Should().BeFalse();
    }

    [Test]
    public async Task Run_When_AProjectHasNoTexts_Then_NoPotIsWrittenAndThatIsSaid()
    {
        using var folder = CreateProject();
        folder.Write("Lib/Lib.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup><ProjectReference Include="..\Sundew.GetText\Sundew.GetText.csproj" /></ItemGroup>
            </Project>
            """);
        folder.Write("Lib/Code.cs", "public static class Code { public static int Run() => 1; }");

        var (exitCode, output, _) = await Run(folder, Saturday, "extract", "Lib/Lib.csproj");

        exitCode.Should().Be(ExitCodes.Success);
        output.Should().Contain("No texts (no .pot written): " + folder.GetPath("Lib/Catalogs/Lib.pot")).And.NotContain("Unchanged");
        File.Exists(folder.GetPath("Lib/Catalogs/Lib.pot")).Should().BeFalse();
    }

    [Test]
    public async Task Run_When_AProjectOptsOut_Then_ItGetsNoPotAndNoDiagnosticsUnlessItIsNamed()
    {
        using var folder = CreateProject();
        folder.Write("Core/Core.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><SundewGetTextExtract>false</SundewGetTextExtract></PropertyGroup>
              <ItemGroup><ProjectReference Include="..\Sundew.GetText\Sundew.GetText.csproj" /></ItemGroup>
            </Project>
            """);
        folder.Write("Core/Code.cs", "public static class Core { public static object[] Run(string context) => new object[] { Sundew.GetText.Texts.LC(context, \"x\"), Sundew.GetText.Texts.L(\"Core text\") }; }");

        var (exitCode, output, error) = await Run(folder, Saturday, "extract", ".");
        var (namedExitCode, _, namedError) = await Run(folder, Saturday, "extract", "-v", "Core/Core.csproj");

        exitCode.Should().Be(ExitCodes.Success, error);
        output.Should().NotContain("Core");
        error.Should().NotContain("Core");
        namedExitCode.Should().Be(ExitCodes.Success, namedError);
        namedError.Should().Contain("Note: " + folder.GetPath("Core/Core.csproj") + " has SundewGetTextExtract=false; it is used because it was named as an input.")
            .And.Contain("warning SGX0001");
        PoReader.ReadFile(folder.GetPath("Core/Catalogs/Core.pot")).Entries.Select(x => x.Id).Should().Equal("Core text");
    }

    [Test]
    public async Task Run_When_CreationDateIsGiven_Then_ItIsWritten()
    {
        using var folder = CreateProject();

        await Run(folder, Saturday, "extract", "--creation-date", "2026-12-12 00:00+0000", "App/App.csproj");

        PoReader.ReadFile(folder.GetPath("App/Catalogs/App.pot")).HeaderFields.Get("POT-Creation-Date").Should().Be("2026-12-12 00:00+0000");
    }

    [Test]
    public async Task Run_When_ReportIsGiven_Then_EveryUsageAndDiagnosticIsListed()
    {
        using var folder = CreateProject();

        await Run(folder, Saturday, "extract", "--report", "report.tsv", "App/App.csproj");

        var lines = File.ReadAllLines(folder.GetPath("report.tsv"));
        lines.Count(x => x.StartsWith("usage\t", StringComparison.Ordinal)).Should().Be(6);
        lines.Should().Contain(x => x.StartsWith("diagnostic\t", StringComparison.Ordinal) && x.Contains("\tSGX0010\t", StringComparison.Ordinal));
    }

    [Test]
    [Arguments("extract --unknown")]
    [Arguments("extract --location somewhere App/App.csproj")]
    [Arguments("extract --creation-date tomorrow App/App.csproj")]
    [Arguments("extract Missing.csproj")]
    [Arguments("unknown")]
    public async Task Run_When_UsageIsWrong_Then_ExitCodeIs2(string arguments)
    {
        using var folder = CreateProject();

        var (exitCode, _, error) = await Run(folder, Saturday, arguments.Split(' '));

        exitCode.Should().Be(ExitCodes.Usage);
        error.Should().NotBeEmpty();
    }

    [Test]
    public async Task Run_When_EmptyMsgId_Then_ExitCodeIs1()
    {
        using var folder = CreateProject();
        folder.Write("App/Empty.cs", "public static class Empty { public static object Run() => Texts.L(\"\"); }");

        var (exitCode, _, error) = await Run(folder, Saturday, "extract", "App/App.csproj");

        exitCode.Should().Be(ExitCodes.Findings);
        error.Should().Contain("error SGX0011");
    }

    [Test]
    public async Task Run_When_HelpIsAsked_Then_ExitCodeIs0()
    {
        using var folder = CreateProject();

        var (exitCode, output, _) = await Run(folder, Saturday, "-?");

        exitCode.Should().Be(ExitCodes.Success);
        output.Should().Contain("extract");
    }

    private static TempFolder CreateProject()
    {
        var folder = new TempFolder();
        folder.Write("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><UseWPF>true</UseWPF></PropertyGroup>
              <ItemGroup><ProjectReference Include="..\Sundew.GetText\Sundew.GetText.csproj" /></ItemGroup>
            </Project>
            """);
        folder.Write("App/Code.cs", """
            using Sundew.GetText;

            public static class Code
            {
                public static object[] Run(LocalizationManager manager, string name) => new object[]
                {
                    Texts.L("Open"),
                    Texts.L($"Hello {name}"),
                    manager.Text("Shared", "Shared text"),
                };
            }

            [LocalizedEnum]
            public enum Status { [Localized("In progress")] InProgress,
                Done }
            """);
        folder.Write("App/Views/Main.xaml", """
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:sgt="https://github.com/sundews/Sundew.GetText">
              <StackPanel><TextBlock Text="{sgt:Localize Open}" />
                <TextBlock Text="{sgt:Localize 'Total: {0:N2}', Argument0={Binding Total}}" />
              </StackPanel>
            </UserControl>
            """);
        return folder;
    }

    private static async Task<(int ExitCode, string Output, string Error)> Run(TempFolder folder, DateTimeOffset now, params string[] arguments)
    {
        var output = new StringWriter(new StringBuilder());
        var error = new StringWriter(new StringBuilder());
        var environment = new SgxEnvironment
        {
            CurrentDirectory = folder.Path,
            Output = output,
            Error = error,
            GetUtcNow = () => now,
        };
        var exitCode = await Program.RunAsync(arguments, environment);
        return (exitCode, output.ToString(), error.ToString());
    }
}
