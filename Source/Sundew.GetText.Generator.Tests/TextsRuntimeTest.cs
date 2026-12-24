// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TextsRuntimeTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests;

using System.Globalization;
using System.Linq;
using System.Runtime.Loader;
using AwesomeAssertions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Sundew.GetText.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The generated shorthand compiled and run, and which overload of the shorthand each kind of text binds.
/// </summary>
public class TextsRuntimeTest
{
    [Test]
    public void Shorthand_When_Run_Then_EveryMemberTranslatesInTheAssemblysDomain()
    {
        var project = new TestProject("""
            namespace Probe;

            using Sundew.GetText;

            public static class Usage
            {
                public static string[] Run(LocalizationManager other, long n, string name)
                {
                    LocalizableText marked = Localizable("Menu", "Open");
                    return new string[]
                    {
                        L("Open"),
                        L($"Hello {name}"),
                        LC("Menu", "Open"),
                        LN("{0} file", "{0} files", n),
                        LN("One file", $"{n} files", n),
                        LN($"{name} has one file", $"{name} has {n} files", n),
                        LNC("Disk", "{0} file", "{0} files", n),
                        L(marked),
                        For(other).L("Open"),
                        Texts.Domain,
                    };
                }
            }
            """);
        var result = GeneratorHarness.Run(project);
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        var source = new DictionaryCatalogSource()
            .Add("da", "Open", "Åbn")
            .Add("fr", "Open", "Ouvrir")
            .Add("da", "Hello {name}", "Hej {name}")
            .AddParticular("da", "Menu", "Open", "Åbn (menu)")
            .Add("da", "{0} file", "{0} fil", "{0} filer")
            .Add("da", "One file", "Én fil", "{0} filer")
            .Add("da", "{name} has one file", "{name} har én fil", "{name} har {n} filer")
            .AddParticular("da", "Disk", "{0} file", "{0} diskfil", "{0} diskfiler");
        var context = new AssemblyLoadContext(project.AssemblyName, isCollectible: true);
        try
        {
            using var registration = LocalizationManager.RegisterCatalogs(project.AssemblyName, source);
            using var scope = new LocalizationManager(CultureInfo.GetCultureInfo("da")).Use();
            var run = result.LoadInto(context).GetType("Probe.Usage", true)!.GetMethod("Run")!;

            var values = (string[])run.Invoke(null, new object[] { new LocalizationManager(CultureInfo.GetCultureInfo("fr")), 3L, "Kim" })!;

            values.Should().Equal("Åbn", "Hej Kim", "Åbn (menu)", "3 filer", "3 filer", "Kim har 3 filer", "3 diskfiler", "Åbn (menu)", "Ouvrir", project.AssemblyName);
        }
        finally
        {
            context.Unload();
        }
    }

    [Test]
    public void Shorthand_When_CountIsSet_Then_TheHoleWrittenLikeTheCountIsReplaced()
    {
        // The generated LN passes the compiler's text of the count on; without it the core would see the text "count".
        var project = new TestProject("""
            namespace Probe;

            using Sundew.GetText;

            public static class Usage
            {
                public static LocalizedPlural Run(int done, int total) => LN($"{done} of {total} file", $"{done} of {total} files", total);

                public static LocalizedPlural RunInContext(int done, int total) => LNC("Disk", $"{done} of {total} file", $"{done} of {total} files", (long)total);
            }
            """);
        var result = GeneratorHarness.Run(project);
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        var source = new DictionaryCatalogSource()
            .Add("da", "{done} of {total} file", "{done} af {total} fil", "{done} af {total} filer")
            .AddParticular("da", "Disk", "{done} of {total} file", "{done} af {total} diskfil", "{done} af {total} diskfiler");
        var context = new AssemblyLoadContext(project.AssemblyName, isCollectible: true);
        try
        {
            using var registration = LocalizationManager.RegisterCatalogs(project.AssemblyName, source);
            using var scope = new LocalizationManager(CultureInfo.GetCultureInfo("da")).Use();
            var usage = result.LoadInto(context).GetType("Probe.Usage", true)!;
            var plural = (LocalizedPlural)usage.GetMethod("Run")!.Invoke(null, new object[] { 2, 1 })!;
            var particular = (LocalizedPlural)usage.GetMethod("RunInContext")!.Invoke(null, new object[] { 2, 1 })!;

            plural.Count = 9;
            particular.Count = 9;

            plural.Arguments.Should().Equal(2, 9);
            plural.Text.Should().Be("2 af 9 filer");
            particular.Arguments.Should().Equal(2, 9);
            particular.Text.Should().Be("2 af 9 diskfiler");
        }
        finally
        {
            context.Unload();
        }
    }

    [Test]
    [Arguments("LN(\"One file\", $\"{n} files\", n)", "LN(string, Sundew.GetText.LocalizeFormat, long, string?)")]
    [Arguments("LN($\"{n} file\", $\"{n} files\", n)", "LN(Sundew.GetText.LocalizeFormat, Sundew.GetText.LocalizeFormat, long, string?)")]
    [Arguments("LN(\"{0} file\", \"{0} files\", n)", "LN(string, string, long, string?)")]
    [Arguments("LNC(\"Disk\", \"One file\", $\"{n} files\", n)", "LNC(string, string, Sundew.GetText.LocalizeFormat, long, string?)")]
    [Arguments("L($\"Hello {n}\")", "L(Sundew.GetText.LocalizeFormat)")]
    [Arguments("L($\"Nested {\"constant\"} text\")", "L(string)")]
    public void Binding_When_Called_Then_TheExpectedOverloadIsChosen(string call, string expected)
    {
        var result = GeneratorHarness.Run(new TestProject("namespace Probe; public static class Usage { public static object Run(int n) => " + call + "; }"));

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        var tree = result.OutputCompilation.SyntaxTrees.First();
        var invocation = tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().First();
        var method = result.OutputCompilation.GetSemanticModel(tree).GetSymbolInfo(invocation).Symbol!;
        method.ToDisplayString().Should().EndWith("Texts." + expected);
    }

    [Test]
    [Arguments("L(\"Menu\", \"Open\")", "CS1501")]
    [Arguments("LN($\"{n} file\", \"{0} files\", n)", "CS0121")]
    [Arguments("LNC(\"Disk\", $\"{n} file\", \"{0} files\", n)", "CS0121")]
    public void Binding_When_CalledWithoutAMatchingOverload_Then_CompileError(string call, string expected)
    {
        var result = GeneratorHarness.Run(new TestProject("namespace Probe; public static class Usage { public static object Run(int n) => " + call + "; }"));

        result.CompileErrors.Select(x => x.Id).Should().Equal(expected);
    }
}
