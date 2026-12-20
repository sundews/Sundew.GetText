// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EnumReaderTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Extraction.Enums;

using AwesomeAssertions;
using Sundew.GetText.Extractor.Extraction;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The texts of <c>[LocalizedEnum]</c> enums (decision 22), one per distinct value, as the generator registers them.
/// </summary>
public class EnumReaderTest
{
    [Test]
    public void Read_When_LocalizedEnum_Then_EachValueHasItsTextUnderTheEnumsName()
    {
        var result = ExtractionHarness.ExtractCSharp("""
            namespace Probe;

            using Sundew.GetText;

            [LocalizedEnum]
            public enum Status
            {
                [Localized("Not started")]
                NotStarted,
                InProgress = 5,
                [Sundew.GetText.LocalizedAttribute("Done")]
                Completed,
                Finished = Completed,
                [Localized("Cancelled by user")]
                Cancelled = 1 << 4,
            }

            public enum NotLocalized
            {
                Ignored,
            }
            """);

        result.Keys.Should().Equal("~|Status|Not started|~", "~|Status|InProgress|~", "~|Status|Done|~", "~|Status|Cancelled by user|~");
        result.Texts[0].Line.Should().Be(9);
    }

    [Test]
    public void Read_When_LaterMemberWithTheSameValueIsLocalized_Then_ItsTextWins()
    {
        var result = ExtractionHarness.ExtractCSharp("""
            [Sundew.GetText.LocalizedEnum]
            public enum Mode
            {
                Off,
                [Sundew.GetText.Localized("Switched off")]
                Disabled = Off,
                [Sundew.GetText.Localized("On")]
                On,
                [Sundew.GetText.Localized("Enabled")]
                Enabled = On,
            }
            """);

        result.Keys.Should().Equal("~|Mode|Switched off|~", "~|Mode|On|~");
    }

    [Test]
    public void Read_When_EnumIsInAGenericOrPrivateType_Then_ItIsSkippedAndReported()
    {
        var result = ExtractionHarness.ExtractCSharp("""
            public class Holder<T>
            {
                [Sundew.GetText.LocalizedEnum]
                public enum Inner { A }
            }

            public class Other
            {
                [Sundew.GetText.LocalizedEnum]
                private enum Hidden { B }
            }
            """);

        result.Texts.Should().BeEmpty();
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.EnumSkipped, SgxDiagnostics.EnumSkipped);
    }

    [Test]
    public void Extract_When_EnumIsLookedUpUnderAnotherContext_Then_ItsTextsAreAddedUnderThatContextAndReported()
    {
        var result = ExtractionHarness.ExtractCSharp("""
            using Sundew.GetText;

            [LocalizedEnum]
            public enum Status { [Localized("In progress")] InProgress, Done }

            public static class Usage
            {
                public static void Run(LocalizationManager manager)
                {
                    manager.EnumText(Status.Done, "Short");
                    manager.GetEnumString(Status.Done);
                }
            }
            """);

        result.Keys.Should().Equal("~|Status|In progress|~", "~|Status|Done|~", "~|Short|In progress|~", "~|Short|Done|~");
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.EnumContext);
    }
}
