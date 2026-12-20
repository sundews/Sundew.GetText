// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SuppressionsTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Extraction;

using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// sgx leaves out the diagnostics a project suppresses as the C# compiler does: <c>#pragma warning disable/restore SGXnnnn</c> in C#
/// (Roslyn's own rules) and the SGX ids of the project's <c>NoWarn</c>, in C# and XAML; errors are never suppressed.
/// </summary>
public class SuppressionsTest
{
    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup><UseWPF>true</UseWPF>{0}</PropertyGroup>
          <ItemGroup><PackageReference Include="Sundew.GetText.Wpf" /></ItemGroup>
        </Project>
        """;

    private const string Pragmas = """
        using Sundew.GetText;

        public static class Code
        {
            public static object A(string context) => Texts.LC(context, "A");
        #pragma warning disable SGX0001 // the caller's context, passed through
            public static object B(string context) => Texts.LC(context, "B");
        #pragma warning restore SGX0001
            public static object C(string context) => Texts.LC(context, "C");
        #pragma warning disable sgx0001
            public static object D(string context) => Texts.LC(context, "D");
        #pragma warning restore sgx0001
        #if false
        #pragma warning disable SGX0001
        #endif
            public static object E(string context) => Texts.LC(context, "E");
        #pragma warning disable
            public static object F(string context) => Texts.LC(context, "F");
        #pragma warning restore
            public static object G(string context)
            {
        #pragma warning disable SGX0001
                return Texts.LC(context, "G");
        #pragma warning restore SGX0001
            }
        }
        """;

    [Test]
    public async Task Run_When_PragmasDisableAndRestoreSgxIds_Then_TheCompilersRulesApply()
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", string.Format(Project, string.Empty));
        var code = folder.Write("App/Code.cs", Pragmas);

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "App/App.csproj");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        GetMethods(result.Error, code, "SGX0001").Should().Equal(new[] { "A", "C", "D", "E" }, "a lower-case id and a pragma under #if false suppress nothing (csc)");
    }

    [Test]
    public async Task Run_When_NoWarnNamesSgxIds_Then_CSharpAndXamlDiagnosticsOfThoseIdsAreLeftOut()
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", string.Format(Project, "<NoWarn>$(NoWarn);SGX0001,SGX0007</NoWarn>"));
        folder.Write("App/Code.cs", Pragmas);
        folder.Write("App/Views/Broken.xaml", "<UserControl");
        folder.Write("App/Views/Main.xaml", """
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:sgt="https://github.com/sundews/Sundew.GetText">
              <TextBlock Text="{sgt:Localize}" />
            </UserControl>
            """);

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "App/App.csproj");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Error.Should().NotContain("SGX0001").And.NotContain("SGX0007").And.Contain("warning SGX0008", "only the ids NoWarn names are left out");
    }

    [Test]
    public async Task Run_When_AnErrorIsUnderAPragmaAndInNoWarn_Then_ItIsStillReported()
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", string.Format(Project, "<NoWarn>SGX0011</NoWarn>"));
        folder.Write("App/Code.cs", """
            using Sundew.GetText;

            #pragma warning disable
            public static class Code
            {
                public static object Run() => Texts.L("");
            }
            """);

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "App/App.csproj");

        result.ExitCode.Should().Be(ExitCodes.Findings);
        result.Error.Should().Contain("error SGX0011");
    }

    [Test]
    public async Task Run_When_APassThroughCallIsUnderAPragma_Then_TheRunIsClean()
    {
        using var folder = new TempFolder();
        folder.Write("Lib/Lib.csproj", string.Format(Project, string.Empty));
        folder.Write("Lib/Code.cs", """
            using Sundew.GetText;

            public static class Menu
            {
                public static object Item(string context, string text)
                {
            #pragma warning disable SGX0001, SGX0013 // the caller's texts, passed through
                    return Texts.LC(context, text);
            #pragma warning restore SGX0001, SGX0013
                }

                public static object Open() => Texts.LC("Menu", "Open");
            }
            """);

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "-v", "Lib/Lib.csproj");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Error.Should().BeEmpty();
        File.ReadAllText(folder.GetPath("Lib/Catalogs/Lib.pot")).Should().Contain("msgctxt \"Menu\"\nmsgid \"Open\"");
    }

    [Test]
    [Arguments("<NoWarn>$(NoWarn);SGX0001</NoWarn>", "", true)]
    [Arguments("<NoWarn>$(NoWarn);SGX0001</NoWarn>", "<NoWarn>sgx0001</NoWarn>", false)]
    public async Task Run_When_TwoProjectsShareAFile_Then_ItsDiagnosticIsLeftOutOnlyWhenBothSuppressIt(string first, string second, bool expectReported)
    {
        using var folder = new TempFolder();
        folder.Write("Both/A.csproj", string.Format(Project, "<AssemblyName>A</AssemblyName>" + first));
        folder.Write("Both/B.csproj", string.Format(Project, "<AssemblyName>B</AssemblyName>" + second));
        folder.Write("Both/Code.cs", "public static class Code { public static object Run(string context) => Sundew.GetText.Texts.LC(context, \"A\"); }");

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "Both/A.csproj", "Both/B.csproj");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Error.Contains("warning SGX0001", StringComparison.Ordinal).Should().Be(expectReported, result.Error);
    }

    [Test]
    public async Task Run_When_PragmaWarningIsOnlyTextInAStringOrComment_Then_NothingIsSuppressed()
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", string.Format(Project, string.Empty));
        folder.Write("App/Code.cs", """
            public static class Code
            {
                // #pragma warning disable SGX0001
                public static object Run(string context) => Sundew.GetText.Texts.LC(context, "#pragma warning disable SGX0001");
            }
            """);

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", "App/App.csproj");

        result.Error.Should().Contain("warning SGX0001");
    }

    private static string[] GetMethods(string error, string codePath, string id)
    {
        // The name of the method on each reported line: "    public static object A(...)" gives A.
        var lines = File.ReadAllLines(codePath);
        return Regex.Matches(error, Regex.Escape(codePath) + @"\((?<line>\d+),\d+\): warning " + id)
            .Select(x => lines[int.Parse(x.Groups["line"].Value, System.Globalization.CultureInfo.InvariantCulture) - 1])
            .Select(x => Regex.Match(x, @"object (?<name>\w+)\(|LC\(context, ""(?<name>\w+)""\)").Groups["name"].Value)
            .ToArray();
    }
}
