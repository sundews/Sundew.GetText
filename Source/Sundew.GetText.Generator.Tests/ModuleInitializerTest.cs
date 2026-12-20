// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ModuleInitializerTest.cs" company="Sundews">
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
using Sundew.GetText.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// When the generator emits ModuleInitializerAttribute (design 3.1, 3.2, 3.4; review 1). Below C# 10 nothing is generated (decision 5, TextsGeneratorTest).
/// </summary>
public class ModuleInitializerTest
{
    private const string ModuleInitializerAttribute = "System.Runtime.CompilerServices.ModuleInitializerAttribute";

    private const string Library = """
        namespace Probe
        {
            [Sundew.GetText.LocalizedEnum]
            public enum Connection
            {
                [Sundew.GetText.Localized("Not connected")]
                Disconnected,
                Connected,
            }

            public static class Usage
            {
                public static string Open() => Texts.L("Open");
            }
        }
        """;

    [Test]
    public void Generate_When_TargetHasTheAttribute_Then_NoPolyfill()
    {
        var result = GeneratorHarness.Run(new TestProject(Library));

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources.Should().NotContainKey("ModuleInitializerAttribute.g.cs");
        result.Sources["Texts.g.cs"].Should().Contain("[global::System.Runtime.CompilerServices.ModuleInitializer]");
    }

    [Test]
    public void Generate_When_NetStandardWithoutPolySharp_Then_Polyfill()
    {
        var result = GeneratorHarness.Run(new TestProject(Library) { Target = TargetKind.NetStandard21 });

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources.Should().ContainKey("ModuleInitializerAttribute.g.cs");
        CountModuleInitializerAttributes(result).Should().Be(1);
    }

    [Test]
    public void Generate_When_NetStandardWithPolySharp_Then_PolySharpGeneratesTheOnlyAttribute()
    {
        var result = GeneratorHarness.Run(new TestProject(Library) { Target = TargetKind.NetStandard21, WithPolySharp = true });

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources.Should().NotContainKey("ModuleInitializerAttribute.g.cs");
        CountModuleInitializerAttributes(result).Should().Be(1);
    }

    [Test]
    public void Generate_When_PolySharpExcludesTheAttribute_Then_Polyfill()
    {
        var project = new TestProject(Library) { Target = TargetKind.NetStandard21, WithPolySharp = true };
        project.Properties["PolySharpExcludeGeneratedTypes"] = "System.Index; " + ModuleInitializerAttribute;

        var result = GeneratorHarness.Run(project);

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources.Should().ContainKey("ModuleInitializerAttribute.g.cs");
        CountModuleInitializerAttributes(result).Should().Be(1);
    }

    [Test]
    public void Generate_When_PolySharpIncludesOtherTypesOnly_Then_Polyfill()
    {
        var project = new TestProject(Library) { Target = TargetKind.NetStandard21, WithPolySharp = true };
        project.Properties["PolySharpIncludeGeneratedTypes"] = "System.Runtime.CompilerServices.IsExternalInit";

        var result = GeneratorHarness.Run(project);

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources.Should().ContainKey("ModuleInitializerAttribute.g.cs");
        CountModuleInitializerAttributes(result).Should().Be(1);
    }

    [Test]
    public void Generate_When_ANet10AssemblySeesThePolyfillThroughInternalsVisibleTo_Then_ItUsesItsOwnAttribute()
    {
        // Review wf8: without [Microsoft.CodeAnalysis.Embedded] on the polyfill, a net10.0 test project with InternalsVisibleTo access to a
        // netstandard2.1 library saw two ModuleInitializerAttribute types and failed with CS0433.
        var consumerName = "Gen" + Guid.NewGuid().ToString("N");
        var library = new TestProject(Library, "[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"" + consumerName + "\")]") { Target = TargetKind.NetStandard21 };
        var libraryResult = GeneratorHarness.Run(library);
        libraryResult.CompileErrors.Should().BeEmpty(HarnessResult.Describe(libraryResult.CompileErrors));
        libraryResult.Sources.Should().ContainKey("ModuleInitializerAttribute.g.cs");
        libraryResult.Sources.Should().ContainKey("Microsoft.CodeAnalysis.EmbeddedAttribute.g.cs");
        using var image = new MemoryStream();
        libraryResult.OutputCompilation.Emit(image).Success.Should().BeTrue();
        var consumer = new TestProject(Library.Replace("namespace Probe", "namespace Consumer", StringComparison.Ordinal)) { AssemblyName = consumerName };
        consumer.Properties["RootNamespace"] = "Consumer";
        consumer.References.Add(MetadataReference.CreateFromImage(image.ToArray()));

        var result = GeneratorHarness.Run(consumer);

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources.Should().NotContainKey("ModuleInitializerAttribute.g.cs");
        result.Sources["Texts.g.cs"].Should().Contain("[global::System.Runtime.CompilerServices.ModuleInitializer]");
    }

    [Test]
    public void Generate_When_TheCompilationDeclaresEmbeddedAttribute_Then_ThePolyfillUsesIt()
    {
        var project = new TestProject(Library, "namespace Microsoft.CodeAnalysis { internal sealed class EmbeddedAttribute : System.Attribute { } }") { Target = TargetKind.NetStandard21 };

        var result = GeneratorHarness.Run(project);

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources.Should().ContainKey("ModuleInitializerAttribute.g.cs");
        result.Sources.Should().NotContainKey("Microsoft.CodeAnalysis.EmbeddedAttribute.g.cs");
    }

    [Test]
    public void Generate_When_PolyfillIsOff_Then_NoPolyfill()
    {
        var project = new TestProject(Library) { Target = TargetKind.NetStandard21 };
        project.Properties["SundewGetTextModuleInitializerPolyfill"] = "false";
        project.Sources.Add("namespace System.Runtime.CompilerServices { internal sealed class ModuleInitializerAttribute : System.Attribute { } }");

        var result = GeneratorHarness.Run(project);

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        result.Sources.Should().NotContainKey("ModuleInitializerAttribute.g.cs");
    }

    [Test]
    public void Generate_When_PolyfillIsTrue_Then_PolyfillAlthoughTheTargetHasIt()
    {
        var project = new TestProject(Library);
        project.Properties["SundewGetTextModuleInitializerPolyfill"] = "true";

        var result = GeneratorHarness.Run(project);

        result.Sources.Should().ContainKey("ModuleInitializerAttribute.g.cs");
    }

    private static int CountModuleInitializerAttributes(HarnessResult result)
    {
        return result.OutputCompilation.SyntaxTrees
            .SelectMany(x => x.GetRoot().DescendantNodes())
            .OfType<Microsoft.CodeAnalysis.CSharp.Syntax.ClassDeclarationSyntax>()
            .Count(x => x.Identifier.Text == "ModuleInitializerAttribute");
    }
}
