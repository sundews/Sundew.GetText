// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtensionOwnerTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Extraction.Xaml;

using System;
using System.IO;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Extraction;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// A library's <c>{l:Localize}</c> comes from the project XAML finds it in: WPF <c>clr-namespace:X</c> is the file's own assembly,
/// <c>;assembly=A</c> the project with assembly name A, and <c>using:X</c> the project that generates the extensions into X, preferring
/// the project itself and then the projects it references. Only a library with XAML that references the platform's Sundew.GetText package
/// and does not turn the extensions off generates them.
/// </summary>
public class ExtensionOwnerTest
{
    [Test]
    [Arguments("Avalonia")]
    [Arguments("WinUI")]
    [Arguments("Wpf")]
    public async Task Extract_When_TwoProjectsShareARootNamespaceAndOnlyOneHasXaml_Then_TheExtensionsAreThoseOfTheOneWithXaml(string platform)
    {
        using var folder = new TempFolder();
        folder.Write("Core.Ui/Core.Ui.csproj", """<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><PackageReference Include="Sundew.GetText" /></ItemGroup></Project>""");
        folder.Write("Core.Ui/Code.cs", "class Code { string M() => L(\"Core text\"); }");
        WriteLibrary(folder, "Core.Ui." + platform, "Core.Ui", platform, Namespace(platform, "Core.Ui", null), "Library text");
        var app = Namespace(platform, "Core.Ui", platform == "Wpf" ? "Core.Ui.Wpf" : null);
        WriteApplication(folder, platform, app, "Core.Ui/Core.Ui.csproj", "Core.Ui." + platform + "/Core.Ui." + platform + ".csproj");

        var result = await Extract(folder);

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Error.Should().BeEmpty();
        var library = File.ReadAllText(folder.GetPath("Core.Ui." + platform + "/Catalogs/Core.Ui." + platform + ".pot"));
        library.Should().Contain("msgid \"Library text\"").And.Contain("msgid \"App text\"");
        File.ReadAllText(folder.GetPath("Core.Ui/Catalogs/Core.Ui.pot")).Should().Contain("msgid \"Core text\"").And.NotContain("Library text").And.NotContain("App text");
    }

    [Test]
    public async Task Extract_When_WpfClrNamespaceHasNoAssembly_Then_ItIsTheFilesOwnAssemblyEvenWhenAnotherProjectOwnsTheNamespace()
    {
        using var folder = new TempFolder();
        WriteLibrary(folder, "First", "Shared", "Wpf", "clr-namespace:Shared", "First text");
        WriteLibrary(folder, "Second", "Shared", "Wpf", "clr-namespace:Shared", "Second text");

        var result = await Extract(folder);

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Error.Should().BeEmpty();
        File.ReadAllText(folder.GetPath("First/Catalogs/First.pot")).Should().Contain("msgid \"First text\"").And.NotContain("Second text");
        File.ReadAllText(folder.GetPath("Second/Catalogs/Second.pot")).Should().Contain("msgid \"Second text\"").And.NotContain("First text");
    }

    [Test]
    [Arguments("Wpf")]
    [Arguments("Avalonia")]
    public async Task Extract_When_TheXmlNamespaceNamesAnAssembly_Then_TheProjectWithThatAssemblyNameOwnsTheExtension(string platform)
    {
        using var folder = new TempFolder();
        WriteLibrary(folder, "Controls", "Acme.Controls", platform, Namespace(platform, "Acme.Controls", null), "Control text", "<AssemblyName>Acme.Controls</AssemblyName>");
        WriteLibrary(folder, "Other", "Acme.Controls", platform, Namespace(platform, "Acme.Controls", null), "Other text");
        var (extension, root) = platform == "Wpf" ? ("xaml", "<UserControl xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"") : ("axaml", "<UserControl xmlns=\"https://github.com/avaloniaui\"");
        WriteApplication(folder, platform, "clr-namespace:Acme.Controls;assembly=Acme.Controls");
        folder.Write("App/Missing." + extension, root + " xmlns:m=\"clr-namespace:Acme.Controls;assembly=Missing.Assembly\"><TextBlock Text=\"{m:Localize 'Lost text'}\" /></UserControl>");

        var result = await Extract(folder);

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        File.ReadAllText(folder.GetPath("Controls/Catalogs/Acme.Controls.pot")).Should().Contain("msgid \"App text\"").And.NotContain("Lost text");
        File.ReadAllText(folder.GetPath("Other/Catalogs/Other.pot")).Should().NotContain("App text");
        result.Error.Should().Contain("warning " + SgxDiagnostics.UnknownLibrary + ": 'Missing.Assembly' is the assembly of no input project");
        result.Error.Should().NotContain(SgxDiagnostics.AmbiguousLibrary);
    }

    [Test]
    [Arguments("Avalonia", "")]
    [Arguments("WinUI", "")]
    [Arguments("Avalonia", "First/First.csproj;Second/Second.csproj")]
    public async Task Extract_When_SeveralProjectsOwnTheNamespaceAndTheAppReferencesNoneOrBoth_Then_ItIsReportedAndNothingIsExtracted(string platform, string references)
    {
        using var folder = new TempFolder();
        WriteLibrary(folder, "First", "Shared", platform, "using:Shared", "First text");
        WriteLibrary(folder, "Second", "Shared", platform, "using:Shared", "Second text");
        WriteApplication(folder, platform, "using:Shared", references.Split(';', StringSplitOptions.RemoveEmptyEntries));

        var result = await Extract(folder);

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Error.Should().Contain("warning " + SgxDiagnostics.AmbiguousLibrary + ": 'Shared' is the root namespace of several input projects that generate the extensions (First, Second)");
        File.ReadAllText(folder.GetPath("First/Catalogs/First.pot")).Should().NotContain("App text");
        File.ReadAllText(folder.GetPath("Second/Catalogs/Second.pot")).Should().NotContain("App text");
    }

    [Test]
    [Arguments("Second/Second.csproj", "", "Second")]
    [Arguments("", "<SundewGetTextXamlExtensions>false</SundewGetTextXamlExtensions>", "First")]
    [Arguments("", "<SundewGetTextXaml>false</SundewGetTextXaml>", "First")]
    [Arguments("", "<OutputType>WinExe</OutputType>", "First")]
    public async Task Extract_When_OneOfSeveralProjectsWithTheNamespaceIsReferencedOrGeneratesTheExtensions_Then_ItOwnsThem(string references, string secondProperties, string expected)
    {
        using var folder = new TempFolder();
        WriteLibrary(folder, "First", "Shared", "Avalonia", "using:Shared", "First text");
        WriteLibrary(folder, "Second", "Shared", "Avalonia", "using:Shared", "Second text", secondProperties);
        WriteApplication(folder, "Avalonia", "using:Shared", references.Split(';', StringSplitOptions.RemoveEmptyEntries));

        var result = await Extract(folder);

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Error.Should().NotContain(SgxDiagnostics.AmbiguousLibrary).And.NotContain(SgxDiagnostics.UnknownLibrary);
        File.ReadAllText(folder.GetPath(expected + "/Catalogs/" + expected + ".pot")).Should().Contain("msgid \"App text\"");
    }

    private static Task<SgxRunResult> Extract(TempFolder folder)
    {
        return SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "extract", ".");
    }

    private static string Namespace(string platform, string clrNamespace, string? assembly)
    {
        var prefix = platform == "Wpf" ? "clr-namespace:" : "using:";
        return assembly is null ? prefix + clrNamespace : "clr-namespace:" + clrNamespace + ";assembly=" + assembly;
    }

    private static void WriteLibrary(TempFolder folder, string name, string rootNamespace, string platform, string xmlNamespace, string text, string properties = "")
    {
        folder.Write(name + "/" + name + ".csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><RootNamespace>" + rootNamespace + "</RootNamespace>" + properties + "</PropertyGroup>" + PlatformReferences(platform) + "</Project>");
        WriteView(folder, name + "/View", platform, xmlNamespace, text);
    }

    private static void WriteApplication(TempFolder folder, string platform, string xmlNamespace, params string[] references)
    {
        var projectReferences = string.Concat(Array.ConvertAll(references, x => "<ProjectReference Include=\"..\\" + x.Replace('/', '\\') + "\" />"));
        folder.Write("App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>WinExe</OutputType></PropertyGroup>" + PlatformReferences(platform) + "<ItemGroup>" + projectReferences + "</ItemGroup></Project>");
        WriteView(folder, "App/MainWindow", platform, xmlNamespace, "App text");
    }

    private static string PlatformReferences(string platform)
    {
        return platform switch
        {
            "Avalonia" => "<ItemGroup><PackageReference Include=\"Avalonia\" /><PackageReference Include=\"Sundew.GetText.Avalonia\" /></ItemGroup>",
            "WinUI" => "<PropertyGroup><UseWinUI>true</UseWinUI></PropertyGroup><ItemGroup><PackageReference Include=\"Sundew.GetText.WinUI\" /></ItemGroup>",
            _ => "<PropertyGroup><UseWPF>true</UseWPF></PropertyGroup><ItemGroup><PackageReference Include=\"Sundew.GetText.Wpf\" /></ItemGroup>",
        };
    }

    private static void WriteView(TempFolder folder, string path, string platform, string xmlNamespace, string text)
    {
        var view = platform switch
        {
            "Avalonia" => (".axaml", "<UserControl xmlns=\"https://github.com/avaloniaui\" xmlns:l=\"" + xmlNamespace + "\"><TextBlock Text=\"{l:Localize '" + text + "'}\" /></UserControl>"),
            "WinUI" => (".xaml", "<UserControl xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:l=\"" + xmlNamespace + "\"><TextBlock Text=\"{l:Localize Text='" + text + "'}\" /></UserControl>"),
            _ => (".xaml", "<UserControl xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:l=\"" + xmlNamespace + "\"><TextBlock Text=\"{l:Localize '" + text + "'}\" /></UserControl>"),
        };
        folder.Write(path + view.Item1, view.Item2);
    }
}
