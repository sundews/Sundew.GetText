// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EnumTextsGeneratorTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests;

using System;
using System.Globalization;
using System.Linq;
using System.Runtime.Loader;
using AwesomeAssertions;
using Sundew.GetText.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The texts of [LocalizedEnum] enums, registered in EnumTexts (decisions 1 and 22, design 3.5).
/// </summary>
public class EnumTextsGeneratorTest
{
    private const string Enums = """
        namespace Probe;

        using Sundew.GetText;

        [LocalizedEnum]
        public enum Status
        {
            Idle,
            [Localized("In progress")]
            InProgress,
            Running = InProgress,
            @class,
        }

        [LocalizedEnum]
        [System.Flags]
        public enum Options
        {
            None = 0,
            [Localized("Bold text")]
            Bold = 1,
            Italic = 2,
        }
        """;

    [Test]
    public void Generate_When_EnumsAreLocalized_Then_OneSwitchArmPerValueWithTypeNameContext()
    {
        var project = new TestProject(Enums);

        var result = GeneratorHarness.Run(project);

        result.CompileDiagnostics.Should().BeEmpty(HarnessResult.Describe(result.CompileDiagnostics));
        result.GeneratorDiagnostics.Should().BeEmpty();
        var source = result.Sources["LocalizedEnumTexts.g.cs"];
        var domain = "\"" + project.AssemblyName + "\"";
        source.Should().Contain("global::Sundew.GetText.EnumTexts.Register<global::Probe.Status>(value => value switch")
            .And.Contain("global::Probe.Status.Idle => new global::Sundew.GetText.LocalizableText(" + domain + ", \"Status\", \"Idle\"),")
            .And.Contain("global::Probe.Status.InProgress => new global::Sundew.GetText.LocalizableText(" + domain + ", \"Status\", \"In progress\"),")
            .And.Contain("global::Probe.Status.@class => new global::Sundew.GetText.LocalizableText(" + domain + ", \"Status\", \"class\"),")
            .And.NotContain("Status.Running")
            .And.Contain("_ => new global::Sundew.GetText.LocalizableText(" + domain + ", \"Status\", value.ToString()),")
            .And.Contain("[global::System.Runtime.CompilerServices.ModuleInitializer]");
    }

    [Test]
    public void Generate_When_Run_Then_LookupsAreTranslatedAndUnknownValuesUseTheirName()
    {
        var project = new TestProject(Enums);
        var result = GeneratorHarness.Run(project);
        var context = new AssemblyLoadContext(project.AssemblyName, isCollectible: true);
        try
        {
            var assembly = result.LoadInto(context);
            var status = assembly.GetType("Probe.Status", true)!;
            var options = assembly.GetType("Probe.Options", true)!;
            var source = new DictionaryCatalogSource()
                .AddParticular("da", "Status", "In progress", "I gang")
                .AddParticular("da", "Options", "Bold text", "Fed");
            using var registration = LocalizationManager.RegisterCatalogs(project.AssemblyName, source);
            var manager = new LocalizationManager(CultureInfo.GetCultureInfo("da"));

            manager.GetEnumString((Enum)Enum.ToObject(status, 1)).Should().Be("I gang");
            manager.GetEnumString((Enum)Enum.ToObject(status, 0)).Should().Be("Idle");
            manager.GetEnumString((Enum)Enum.ToObject(status, 1), "Other").Should().Be("In progress");
            manager.GetEnumString((Enum)Enum.ToObject(options, 1)).Should().Be("Fed");
            manager.GetEnumString((Enum)Enum.ToObject(options, 3)).Should().Be("Bold, Italic");
            EnumTexts.TryGet((Enum)Enum.ToObject(status, 1), out var text).Should().BeTrue();
            text.Should().Be(new LocalizableText(project.AssemblyName, "Status", "In progress"));
        }
        finally
        {
            context.Unload();
        }
    }

    [Test]
    public void Generate_When_MembersAreObsolete_Then_TheArmsDoNotNameThemAndTheyAreStillTranslated()
    {
        // Review wf8: naming an [Obsolete] member in a switch arm gave CS0618, or CS0619 with error: true, in the consumer's build.
        var project = new TestProject("""
            namespace Probe;

            using System;
            using Sundew.GetText;

            [LocalizedEnum]
            public enum Legacy
            {
                Current,
                [Obsolete("use Current")]
                Old,
                [Obsolete("use Current", true)]
                [Localized("Gone for good")]
                Gone,
                [Obsolete]
                Archived = 5,
                Stored = 5,
            }

            [LocalizedEnum]
            public enum Wide : long
            {
                [Obsolete("too small", true)]
                Min = long.MinValue,
                Max = long.MaxValue,
            }

            [LocalizedEnum]
            public enum Huge : ulong
            {
                [Obsolete("too big", true)]
                Top = ulong.MaxValue,
            }
            """);

        var result = GeneratorHarness.Run(project);

        result.CompileDiagnostics.Should().BeEmpty(HarnessResult.Describe(result.CompileDiagnostics));
        result.GeneratorDiagnostics.Should().BeEmpty();
        var source = result.Sources["LocalizedEnumTexts.g.cs"];
        source.Should().NotContain("Legacy.Old").And.NotContain("Legacy.Gone").And.NotContain("Legacy.Archived").And.NotContain("Wide.Min").And.NotContain("Huge.Top")
            .And.Contain("global::Probe.Legacy.Current =>").And.Contain("global::Probe.Legacy.Stored =>");
        var context = new AssemblyLoadContext(project.AssemblyName, isCollectible: true);
        try
        {
            var assembly = result.LoadInto(context);
            var legacy = assembly.GetType("Probe.Legacy", true)!;
            var wide = assembly.GetType("Probe.Wide", true)!;
            var huge = assembly.GetType("Probe.Huge", true)!;
            var source2 = new DictionaryCatalogSource()
                .AddParticular("da", "Legacy", "Old", "Gammel")
                .AddParticular("da", "Legacy", "Gone for good", "Væk for altid")
                .AddParticular("da", "Legacy", "Archived", "Arkiveret")
                .AddParticular("da", "Wide", "Min", "Mindst")
                .AddParticular("da", "Huge", "Top", "Øverst");
            using var registration = LocalizationManager.RegisterCatalogs(project.AssemblyName, source2);
            var manager = new LocalizationManager(CultureInfo.GetCultureInfo("da"));

            manager.GetEnumString((Enum)Enum.ToObject(legacy, 1)).Should().Be("Gammel");
            manager.GetEnumString((Enum)Enum.ToObject(legacy, 2)).Should().Be("Væk for altid");
            manager.GetEnumString((Enum)Enum.ToObject(legacy, 5)).Should().Be("Arkiveret");
            manager.GetEnumString((Enum)Enum.ToObject(wide, long.MinValue)).Should().Be("Mindst");
            manager.GetEnumString((Enum)Enum.ToObject(huge, ulong.MaxValue)).Should().Be("Øverst");
        }
        finally
        {
            context.Unload();
        }
    }

    [Test]
    public void Generate_When_MembersWithTheSameValueHaveDifferentTexts_Then_Sgt1103AndTheFirstWins()
    {
        var result = GeneratorHarness.Run(new TestProject("""
            namespace Probe;

            [Sundew.GetText.LocalizedEnum]
            public enum Status
            {
                [Sundew.GetText.Localized("Waiting")]
                Idle,
                [Sundew.GetText.Localized("Paused")]
                Paused = Idle,
            }
            """));

        result.CompileDiagnostics.Should().BeEmpty(HarnessResult.Describe(result.CompileDiagnostics));
        result.GeneratorDiagnostics.Select(x => x.Id).Should().Equal("SGT1103");
        result.GeneratorDiagnostics[0].GetMessage(CultureInfo.InvariantCulture).Should().Contain("'Paused'").And.Contain("'Idle'");
        result.Sources["LocalizedEnumTexts.g.cs"].Should().Contain("\"Waiting\"").And.NotContain("\"Paused\"");
    }

    [Test]
    public void Generate_When_EnumIsNestedInAGenericOrPrivate_Then_Sgt1101OrSgt1104AndSkipped()
    {
        var result = GeneratorHarness.Run(new TestProject("""
            namespace Probe;

            public class Holder<T>
            {
                [Sundew.GetText.LocalizedEnum]
                public enum Nested { A }
            }

            public class Owner
            {
                [Sundew.GetText.LocalizedEnum]
                private enum Hidden { A }
            }
            """));

        result.CompileDiagnostics.Should().BeEmpty(HarnessResult.Describe(result.CompileDiagnostics));
        result.GeneratorDiagnostics.Select(x => x.Id).Should().BeEquivalentTo("SGT1101", "SGT1104");
        result.Sources.Should().NotContainKey("LocalizedEnumTexts.g.cs");
    }

    [Test]
    public void Generate_When_LocalizedIsOnAMemberOfAnEnumWithoutLocalizedEnum_Then_Sgt1102()
    {
        var result = GeneratorHarness.Run(new TestProject("""
            namespace Probe;

            public enum Plain
            {
                [Sundew.GetText.Localized("Some text")]
                A,
            }
            """));

        result.GeneratorDiagnostics.Select(x => x.Id).Should().Equal("SGT1102");
        result.GeneratorDiagnostics[0].Location.GetLineSpan().StartLinePosition.Line.Should().Be(5);
    }

    [Test]
    public void Generate_When_EnumTextsIsOff_Then_NothingForEnums()
    {
        var project = new TestProject(Enums + "\npublic enum Plain { [Sundew.GetText.Localized(\"x\")] A }");
        project.Properties["SundewGetTextEnumTexts"] = "false";

        var result = GeneratorHarness.Run(project);

        result.Sources.Should().NotContainKey("LocalizedEnumTexts.g.cs");
        result.GeneratorDiagnostics.Should().BeEmpty();
    }

    [Test]
    public void Generate_When_TextsIsOff_Then_EnumsStillRegisterWithTheDomainLiteral()
    {
        var project = new TestProject(Enums);
        project.Properties["SundewGetTextTexts"] = "false";

        var result = GeneratorHarness.Run(project);

        result.CompileDiagnostics.Should().BeEmpty(HarnessResult.Describe(result.CompileDiagnostics));
        result.Sources.Keys.Should().BeEquivalentTo("LocalizedEnumTexts.g.cs");
        result.Sources["LocalizedEnumTexts.g.cs"].Should().Contain("\"" + project.AssemblyName + "\"");
    }
}
