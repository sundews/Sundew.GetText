// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CallerArgumentExpressionPolyfillTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests;

using System;
using System.IO;
using System.Linq;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Sundew.GetText.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// When the generator emits CallerArgumentExpressionAttribute, which the plurals of the generated Texts use (decision 3), and that the compiler
/// then fills in the count's text.
/// </summary>
public class CallerArgumentExpressionPolyfillTest
{
    private const string HintName = "CallerArgumentExpressionAttribute.g.cs";
    private const string AttributeName = "System.Runtime.CompilerServices.CallerArgumentExpressionAttribute";

    private const string Library = """
        namespace Probe
        {
            public static class Usage
            {
                public static object Files(int done, int total) => LN($"{done} of {total} file", $"{done} of {total} files", total);
            }
        }
        """;

    [Test]
    public void Generate_When_TargetHasTheAttribute_Then_NoPolyfill()
    {
        var result = GeneratorHarness.Run(new TestProject(Library));

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources.Should().NotContainKey(HintName);
        GetCountExpression(result).Should().Be("total");
    }

    [Test]
    public void Generate_When_NetStandardWithoutPolySharp_Then_PolyfillAndItCompiles()
    {
        var result = GeneratorHarness.Run(new TestProject(Library) { Target = TargetKind.NetStandard21 });

        result.CompileDiagnostics.Should().BeEmpty(HarnessResult.Describe(result.CompileDiagnostics));
        result.Sources.Should().ContainKey(HintName);
        result.Sources[HintName].Should().Contain("[global::Microsoft.CodeAnalysis.Embedded]");
        CountDeclarations(result, "CallerArgumentExpressionAttribute").Should().Be(1);
        GetCountExpression(result).Should().Be("total");
    }

    [Test]
    public void Generate_When_NetStandardWithPolySharp_Then_PolySharpGeneratesTheOnlyAttribute()
    {
        var result = GeneratorHarness.Run(new TestProject(Library) { Target = TargetKind.NetStandard21, WithPolySharp = true });

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources.Should().NotContainKey(HintName);
        CountDeclarations(result, "CallerArgumentExpressionAttribute").Should().Be(1);
        GetCountExpression(result).Should().Be("total");
    }

    [Test]
    public void Generate_When_PolySharpExcludesTheAttribute_Then_Polyfill()
    {
        var project = new TestProject(Library) { Target = TargetKind.NetStandard21, WithPolySharp = true };
        project.Properties["PolySharpExcludeGeneratedTypes"] = "System.Index; " + AttributeName;

        var result = GeneratorHarness.Run(project);

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources.Should().ContainKey(HintName);
        result.Sources.Should().NotContainKey("ModuleInitializerAttribute.g.cs");
        CountDeclarations(result, "CallerArgumentExpressionAttribute").Should().Be(1);
    }

    [Test]
    public void Generate_When_PolySharpIncludesOtherTypesOnly_Then_Polyfill()
    {
        var project = new TestProject(Library) { Target = TargetKind.NetStandard21, WithPolySharp = true };
        project.Properties["PolySharpIncludeGeneratedTypes"] = "System.Runtime.CompilerServices.IsExternalInit";

        var result = GeneratorHarness.Run(project);

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources.Should().ContainKey(HintName);
        CountDeclarations(result, "CallerArgumentExpressionAttribute").Should().Be(1);
    }

    [Test]
    public void Generate_When_PolyfillIsOff_Then_NoPolyfill()
    {
        var project = new TestProject(Library) { Target = TargetKind.NetStandard21 };
        project.Properties["SundewGetTextCallerArgumentExpressionPolyfill"] = "false";
        project.Sources.Add("namespace System.Runtime.CompilerServices { [System.AttributeUsage(System.AttributeTargets.Parameter)] internal sealed class CallerArgumentExpressionAttribute : System.Attribute { public CallerArgumentExpressionAttribute(string parameterName) { } } }");

        var result = GeneratorHarness.Run(project);

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources.Should().NotContainKey(HintName);
        result.Sources.Should().ContainKey("ModuleInitializerAttribute.g.cs");
    }

    [Test]
    public void Generate_When_PolyfillIsTrue_Then_PolyfillAlthoughTheTargetHasIt()
    {
        var project = new TestProject(Library);
        project.Properties["SundewGetTextCallerArgumentExpressionPolyfill"] = "true";

        var result = GeneratorHarness.Run(project);

        result.Sources.Should().ContainKey(HintName);
        result.Sources.Should().NotContainKey("ModuleInitializerAttribute.g.cs");
    }

    [Test]
    public void Generate_When_TextsIsOff_Then_NoPolyfill()
    {
        var project = new TestProject("namespace Probe { [Sundew.GetText.LocalizedEnum] public enum Status { Idle } }") { Target = TargetKind.NetStandard21 };
        project.Properties["SundewGetTextTexts"] = "false";

        var result = GeneratorHarness.Run(project);

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources.Should().NotContainKey(HintName);
        result.Sources.Should().ContainKey("ModuleInitializerAttribute.g.cs");
    }

    [Test]
    public void Generate_When_BothPolyfillsAreEmitted_Then_EmbeddedAttributeIsDeclaredOnce()
    {
        var result = GeneratorHarness.Run(new TestProject(Library) { Target = TargetKind.NetStandard21 });

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources.Should().ContainKey("ModuleInitializerAttribute.g.cs");
        result.Sources.Should().ContainKey(HintName);
        result.Sources.Should().ContainKey("Microsoft.CodeAnalysis.EmbeddedAttribute.g.cs");
        CountDeclarations(result, "EmbeddedAttribute").Should().Be(1);
    }

    [Test]
    public void Generate_When_ANet10AssemblySeesThePolyfillThroughInternalsVisibleTo_Then_ItUsesItsOwnAttribute()
    {
        var consumerName = "Gen" + Guid.NewGuid().ToString("N");
        var library = new TestProject(Library, "[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"" + consumerName + "\")]") { Target = TargetKind.NetStandard21 };
        var libraryResult = GeneratorHarness.Run(library);
        libraryResult.CompileErrors.Should().BeEmpty(HarnessResult.Describe(libraryResult.CompileErrors));
        libraryResult.Sources.Should().ContainKey(HintName);
        using var image = new MemoryStream();
        libraryResult.OutputCompilation.Emit(image).Success.Should().BeTrue();
        var consumer = new TestProject(Library.Replace("namespace Probe", "namespace Consumer", StringComparison.Ordinal)) { AssemblyName = consumerName };
        consumer.Properties["RootNamespace"] = "Consumer";
        consumer.References.Add(MetadataReference.CreateFromImage(image.ToArray()));

        var result = GeneratorHarness.Run(consumer);

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources.Should().NotContainKey(HintName);
        GetCountExpression(result).Should().Be("total");
    }

    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public void Generate_When_ANetStandardAssemblySeesAnotherOnesPolyfillsThroughInternalsVisibleTo_Then_ItEmitsItsOwn(bool libraryUsesPolySharp, bool asCompilationReference)
    {
        // The compiler never binds to an embedded type of another assembly, so the library's internal polyfills do not count.
        var consumerName = "Gen" + Guid.NewGuid().ToString("N");
        var library = new TestProject(Library, "[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"" + consumerName + "\")]") { Target = TargetKind.NetStandard21, WithPolySharp = libraryUsesPolySharp };
        var libraryResult = GeneratorHarness.Run(library);
        libraryResult.CompileErrors.Should().BeEmpty(HarnessResult.Describe(libraryResult.CompileErrors));
        var consumer = new TestProject(Library.Replace("namespace Probe", "namespace Consumer", StringComparison.Ordinal)) { AssemblyName = consumerName, Target = TargetKind.NetStandard21 };
        consumer.Properties["RootNamespace"] = "Consumer";
        consumer.References.Add(asCompilationReference ? libraryResult.OutputCompilation.ToMetadataReference() : EmitReference(libraryResult));

        var result = GeneratorHarness.Run(consumer);

        result.CompileDiagnostics.Should().BeEmpty(HarnessResult.Describe(result.CompileDiagnostics));
        result.Sources.Should().ContainKey(HintName);
        result.Sources.Should().ContainKey("ModuleInitializerAttribute.g.cs");
        result.Sources.Should().ContainKey("Microsoft.CodeAnalysis.EmbeddedAttribute.g.cs");
        GetCountExpression(result).Should().Be("total");
    }

    private static MetadataReference EmitReference(HarnessResult result)
    {
        using var image = new MemoryStream();
        result.OutputCompilation.Emit(image).Success.Should().BeTrue();
        return MetadataReference.CreateFromImage(image.ToArray());
    }

    private static int CountDeclarations(HarnessResult result, string className)
    {
        return result.OutputCompilation.SyntaxTrees
            .SelectMany(x => x.GetRoot().DescendantNodes())
            .OfType<ClassDeclarationSyntax>()
            .Count(x => x.Identifier.Text == className);
    }

    // The text the compiler passes as countExpression in the LN call of Usage.Files.
    private static string? GetCountExpression(HarnessResult result)
    {
        var tree = result.OutputCompilation.SyntaxTrees.First();
        var invocation = tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().First();
        var operation = (IInvocationOperation)result.OutputCompilation.GetSemanticModel(tree).GetOperation(invocation)!;
        var argument = operation.Arguments.Single(x => x.Parameter!.Name == "countExpression");
        return argument.Value.ConstantValue.Value as string;
    }
}
