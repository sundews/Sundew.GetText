// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CSharpExtractorTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Extraction.CSharp;

using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Extraction;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// sgx reads the shorthand, manager and catalog calls from syntax and builds the msgids the run time builds, with their domains.
/// Keys are written <c>domain|context|msgid|plural</c>, <c>~</c> for none (the project's domain, no context, no plural).
/// </summary>
public class CSharpExtractorTest
{
    private const string Prologue = """
        namespace Probe;

        using Sundew.GetText;

        public static class Names
        {
            public const string Files = "files";
            public const string Library = "Library";
            public const string Menu = "Menu";
        }

        public sealed class User
        {
            public string Name { get; } = "Kim";
        }

        public static class Usage
        {
            public static void Run(LocalizationManager manager, ICatalog catalog, int n, long count, string name, User user, User? maybe, object? value)
            {

        """;

    private const string Epilogue = """

            }
        }
        """;

    [Test]
    [Arguments("L(\"Open\");", "~|~|Open|~")]
    [Arguments("Texts.L(\"Open\");", "~|~|Open|~")]
    [Arguments("Probe.Texts.L(\"Open\");", "~|~|Open|~")]
    [Arguments("Texts.For(manager).L(\"Open\");", "~|~|Open|~")]
    [Arguments("new DomainTexts(manager, \"Other\").L(\"Open\");", "Other|~|Open|~")]
    [Arguments("new DomainTexts(manager, Names.Library).L(\"Open\");", "Library|~|Open|~")]
    [Arguments("LC(\"Menu\", \"Open\");", "~|Menu|Open|~")]
    [Arguments("LC(Names.Menu, \"Open\");", "~|Menu|Open|~")]
    [Arguments("LC(context: \"Menu\", text: \"Open\");", "~|Menu|Open|~")]
    [Arguments("L($\"Hello {name}\");", "~|~|Hello {name}|~")]
    [Arguments("L($\"Hello {user.Name}\");", "~|~|Hello {user.Name}|~")]
    [Arguments("L($\"Hello {maybe?.Name}\");", "~|~|Hello {maybe.Name}|~")]
    [Arguments("L($\"{n,10:N1} MB\");", "~|~|{n} MB|~")]
    [Arguments("L($\"{n,-6}|\");", "~|~|{n}||~")]
    [Arguments("L($\"Done\");", "~|~|Done|~")]
    [Arguments("L($\"{{x}} {n}\");", "~|~|{{x}} {n}|~")]
    [Arguments("L(\"a\" + \"b\");", "~|~|ab|~")]
    [Arguments("L($\"a{n}\" + $\" b{name}\");", "~|~|a{n} b{name}|~")]
    [Arguments("L(\"\"\"Raw {braces}\"\"\");", "~|~|Raw {braces}|~")]
    [Arguments("L($$\"\"\"Raw {n} {{name}}\"\"\");", "~|~|Raw {{n}} {name}|~")]
    [Arguments("LN(\"One file\", \"{count} files\", count);", "~|~|One file|{count} files")]
    [Arguments("LN($\"{count} file\", $\"{count} files\", count);", "~|~|{count} file|{count} files")]
    [Arguments("LN(\"One file\", $\"{count} files\", count);", "~|~|One file|{count} files")]
    [Arguments("LNC(\"Disk\", \"One file\", $\"{count} files\", count);", "~|Disk|One file|{count} files")]
    [Arguments("Localizable(\"Open\");", "~|~|Open|~")]
    [Arguments("Texts.Localizable(\"Short\", \"In progress\");", "~|Short|In progress|~")]
    [Arguments("manager.Text(Texts.Domain, \"Open\");", "~|~|Open|~")]
    [Arguments("manager.Text(\"Other\", \"Open\");", "Other|~|Open|~")]
    [Arguments("manager.Text(Names.Library, \"Open\");", "Library|~|Open|~")]
    [Arguments("manager.Particular(Texts.Domain, \"Menu\", \"Open\");", "~|Menu|Open|~")]
    [Arguments("manager.Plural(Texts.Domain, \"One\", \"Many\", count);", "~|~|One|Many")]
    [Arguments("manager.ParticularPlural(Texts.Domain, \"Disk\", \"One\", $\"{count} many\", count);", "~|Disk|One|{count} many")]
    [Arguments("manager.Format(Texts.Domain, $\"Hi {name}\");", "~|~|Hi {name}|~")]
    [Arguments("manager.Format(Texts.Domain, \"Menu\", \"Total: {0:N2}\", 1);", "~|Menu|Total: {0:N2}|~")]
    [Arguments("manager.ParticularFormat(Texts.Domain, \"Menu\", \"Hi {0}\");", "~|Menu|Hi {0}|~")]
    [Arguments("manager.GetString(Texts.Domain, \"Open\");", "~|~|Open|~")]
    [Arguments("manager.GetString(domain: \"Other\", text: \"Open\");", "Other|~|Open|~")]
    [Arguments("manager.GetParticularString(Texts.Domain, \"Menu\", \"Open\");", "~|Menu|Open|~")]
    [Arguments("manager.GetPluralString(Texts.Domain, \"One\", \"Many\", count);", "~|~|One|Many")]
    [Arguments("catalog.GetString(\"Open\");", "~|~|Open|~")]
    [Arguments("catalog.GetString(\"Hi {0}\", name);", "~|~|Hi {0}|~")]
    [Arguments("catalog.GetParticularString(\"Menu\", \"Open\");", "~|Menu|Open|~")]
    [Arguments("catalog.GetPluralString(\"One\", \"Many\", n);", "~|~|One|Many")]
    [Arguments("catalog.GetParticularPluralString(\"Disk\", \"One\", \"Many\", n);", "~|Disk|One|Many")]
    [Arguments("maybe?.ToString(); catalog?.GetString(\"Open\");", "~|~|Open|~")]
    [Arguments("L($\"Outer {L(\"Inner\")}\");", "~|~|Outer {0}|~\n~|~|Inner|~")]
    [Arguments("manager.GetFormattedString(Texts.Domain, null, \"Status: {0}\", new object?[] { value });", "~|~|Status: {0}|~")]
    [Arguments("manager.GetFormattedString(Texts.Domain, \"Menu\", \"{Price:N2} each\", new object?[] { value });", "~|Menu|{Price} each|~")]
    [Arguments("manager.GetFormattedString(Texts.Domain, null, \"{Price:N2} each\", [value]);", "~|~|{Price} each|~")]
    [Arguments("manager.GetFormattedString(Texts.Domain, null, \"{Price:N2} each\", []);", "~|~|{Price:N2} each|~")]
    [Arguments("manager.GetFormattedString(Texts.Domain, null, \"{Price:N2} each\", System.Array.Empty<object?>());", "~|~|{Price:N2} each|~")]
    [Arguments("manager.GetFormattedString(Texts.Domain, null, \"Total: {0,8:N2}\", new object?[] { value });", "~|~|Total: {0,8:N2}|~")]
    [Arguments("manager.GetFormattedString(domain: \"Other\", context: null, format: \"Hi {Name}\", arguments: new object?[] { name });", "Other|~|Hi {Name}|~")]
    [Arguments("manager.GetFormattedPluralString(Texts.Domain, \"Disk\", \"{Count:N0} file\", \"{Count:N0} files\", count, new object?[] { count });", "~|Disk|{Count} file|{Count} files")]
    [Arguments("manager.GetFormattedPluralString(Texts.Domain, null, \"{0} file\", \"{0} files\", count, []);", "~|~|{0} file|{0} files")]
    public void Extract_When_Call_Then_KeyIsTheRunTimes(string statement, string expected)
    {
        var result = ExtractionHarness.ExtractCSharp(Prologue + statement + Epilogue);

        result.Keys.Should().BeEquivalentTo(expected.Split('\n'), options => options.WithStrictOrdering());
    }

    [Test]
    [Arguments("L($\"{n,10:N1} MB, {name}\");", "n:N1 name")]
    [Arguments("L($\"{user.Name:C}\");", "user.Name:C")]
    [Arguments("L($\"{n / 2:N2} MB\");", "0:N2")]
    [Arguments("L($\"{n,10} MB\");", "n")]
    [Arguments("L($\"Done\");", "")]
    [Arguments("L(\"Open {x:N2}\");", "")]
    [Arguments("LC(\"Menu\", $\"{n:N1} MB\");", "n:N1")]
    [Arguments("LN($\"{count:N0} file, {n:N1} MB\", $\"{count:N0} files, {n:N1} MB\", count);", "count:N0 n:N1")]
    [Arguments("LN(\"One file\", $\"{count:N0} files\", count);", "count:N0")]
    [Arguments("LN($\"One file, {n:N1} MB\", \"Many files\", count);", "n:N1")]
    [Arguments("LN(\"One file\", \"{count:N0} files\", count);", "")]
    [Arguments("manager.Format(Texts.Domain, $\"{n:N1} MB\");", "n:N1")]
    [Arguments("manager.Format(Texts.Domain, \"Menu\", \"Total: {0:N2}\", 1);", "")]
    [Arguments("manager.GetFormattedString(Texts.Domain, null, \"{Price,8:N2} each\", new object?[] { value });", "Price:N2")]
    [Arguments("manager.GetFormattedString(Texts.Domain, null, \"Total: {0,8:N2}\", new object?[] { value });", "")]
    [Arguments("manager.GetFormattedString(Texts.Domain, null, \"{Price:N2} each\", []);", "")]
    [Arguments("manager.GetFormattedPluralString(Texts.Domain, null, \"{Count} file\", \"{Count:N0} files\", count, new object?[] { count });", "Count:N0")]
    public void Extract_When_TheMsgidDoesNotShowTheFormats_Then_TheyAreKeptWithoutTheWidths(string statement, string expected)
    {
        var result = ExtractionHarness.ExtractCSharp(Prologue + statement + Epilogue);

        string.Join(" ", result.Texts.Single().Formats.Select(x => x.Key + x.Value)).Should().Be(expected);
    }

    [Test]
    [Arguments("LC(context: \"Menu\", \"Open\");", "~|Menu|Open|~")]
    [Arguments("LN(text: \"One\", \"Many\", count);", "~|~|One|Many")]
    [Arguments("LN(\"One\", pluralText: \"Many\", count);", "~|~|One|Many")]
    [Arguments("LNC(\"Disk\", text: \"One\", \"Many\", count);", "~|Disk|One|Many")]
    [Arguments("Localizable(context: \"Short\", \"In progress\");", "~|Short|In progress|~")]
    [Arguments("manager.Text(domain: \"Other\", \"Open\");", "Other|~|Open|~")]
    [Arguments("manager.Particular(\"Other\", context: \"Menu\", \"Open\");", "Other|Menu|Open|~")]
    [Arguments("manager.Plural(domain: \"Other\", \"One\", \"Many\", count);", "Other|~|One|Many")]
    [Arguments("manager.Format(domain: \"Other\", $\"Hi {name}\");", "Other|~|Hi {name}|~")]
    [Arguments("manager.GetString(domain: \"Other\", \"Open\");", "Other|~|Open|~")]
    [Arguments("manager.GetString(\"Other\", text: \"Open\");", "Other|~|Open|~")]
    [Arguments("manager.GetParticularString(domain: \"Other\", \"Menu\", \"Open\");", "Other|Menu|Open|~")]
    [Arguments("manager.GetParticularString(\"Other\", context: \"Menu\", \"Open\");", "Other|Menu|Open|~")]
    [Arguments("manager.GetPluralString(domain: \"Other\", \"One\", \"Many\", count);", "Other|~|One|Many")]
    [Arguments("manager.GetPluralString(\"Other\", \"One\", \"Many\", count: count);", "Other|~|One|Many")]
    [Arguments("manager.GetParticularPluralString(domain: \"Other\", context: \"Disk\", \"One\", \"Many\", count);", "Other|Disk|One|Many")]
    [Arguments("manager.GetFormattedString(domain: \"Other\", null, \"Hi {Name}\", new object?[] { name });", "Other|~|Hi {Name}|~")]
    [Arguments("catalog.GetString(text: \"Hi {0}\", name);", "~|~|Hi {0}|~")]
    [Arguments("catalog.GetParticularString(context: \"Menu\", \"Open\");", "~|Menu|Open|~")]
    [Arguments("catalog.GetPluralString(\"One\", pluralText: \"Many\", n);", "~|~|One|Many")]
    [Arguments("catalog.GetPluralString(\"One\", \"Many\", n: n, name);", "~|~|One|Many")]
    [Arguments("new DomainTexts(domain: \"Other\", manager: manager).L(\"Open\");", "Other|~|Open|~")]
    [Arguments("catalog.GetString(Names.Files, args: name);", "~|~|files|~")]
    [Arguments("catalog.GetString(text: \"Hi {0}\", \"you\");", "~|~|Hi {0}|~")]
    [Arguments("catalog.GetParticularString(Names.Menu, text: \"Hi {0}\", name);", "~|Menu|Hi {0}|~")]
    [Arguments("catalog.GetPluralString(Names.Files, \"Many\", n: n, name);", "~|~|files|Many")]
    [Arguments("catalog.GetPluralString(Names.Files, pluralText: \"Many\", n, name);", "~|~|files|Many")]
    [Arguments("catalog.GetParticularPluralString(Names.Menu, text: Names.Files, pluralText: \"Many\", n: n, name);", "~|Menu|files|Many")]
    public void Extract_When_NamedArgumentsAreMixedWithPositional_Then_EachArgumentKeepsItsPosition(string statement, string expected)
    {
        // C# allows a positional argument after a named one only when the named one is in its own position.
        var result = ExtractionHarness.ExtractCSharp(Prologue + statement + Epilogue);

        result.Keys.Should().Equal(expected);
        result.DiagnosticIds.Should().BeEmpty();
    }

    [Test]
    [Arguments("L(name);", SgxDiagnostics.NotExtracted)]
    [Arguments("L(user.Name);", SgxDiagnostics.NotExtracted)]
    [Arguments("L(name + \"x\");", SgxDiagnostics.NotConstant)]
    [Arguments("L(string.Format(\"{0}\", n));", SgxDiagnostics.NotConstant)]
    [Arguments("L(n > 1 ? \"a\" : \"b\");", SgxDiagnostics.NotConstant)]
    [Arguments("L($\"a{n}\" + \"b\");", SgxDiagnostics.FormattedBeforeCall)]
    [Arguments("LC(name, \"Open\");", SgxDiagnostics.NotConstant)]
    [Arguments("L(\"\");", SgxDiagnostics.EmptyMsgId)]
    [Arguments("Localizable($\"Hi {name}\");", SgxDiagnostics.FormattedBeforeCall)]
    [Arguments("manager.GetFormattedString(Texts.Domain, null, $\"Hi {name}\", new object?[] { name });", SgxDiagnostics.FormattedBeforeCall)]
    [Arguments("manager.GetFormattedString(Texts.Domain, name, \"Hi {0}\", new object?[] { name });", SgxDiagnostics.NotConstant)]
    public void Extract_When_TextCannotBeExtracted_Then_NothingIsExtractedAndItIsReported(string statement, string expectedId)
    {
        var result = ExtractionHarness.ExtractCSharp(Prologue + statement + Epilogue);

        result.Texts.Should().BeEmpty();
        result.DiagnosticIds.Should().Equal(expectedId);
    }

    [Test]
    public void Extract_When_EveryHoleIsAConstantString_Then_TheConstantIsExtractedAndReported()
    {
        // The compiler makes the interpolated string a constant, which binds L(string) (see the generator's TextsRuntimeTest).
        var result = ExtractionHarness.ExtractCSharp(Prologue + "L($\"Nested {\"constant\"} text\"); L($\"All {Names.Files}\");" + Epilogue);

        result.Keys.Should().Equal("~|~|Nested constant text|~", "~|~|All files|~");
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.ConstantHoles, SgxDiagnostics.ConstantHoles);
    }

    [Test]
    public void Extract_When_AHoleOnlySharesItsNameWithAConstant_Then_ItIsKeptAsAPlaceholder()
    {
        // Constants resolve as C# scopes them: user.Name is a property even though Names.Name is a constant, a local constant of another
        // method is not seen, and an inherited constant is.
        const string Code = """
            namespace Probe;

            using Sundew.GetText;

            public static class Names
            {
                public const string Name = "constant";
            }

            public sealed class User
            {
                public string Name { get; } = "Kim";
            }

            public class Base
            {
                protected const string Product = "Sgx";
            }

            public sealed class Usage : Base
            {
                public static void Other()
                {
                    const string count = "local";
                }

                public static void Run(User user, int count)
                {
                    L($"Hello {user.Name}");
                    L($"{count} rows");
                    L($"About {Product}");
                    L($"Is {Names.Name}");
                }
            }
            """;

        var result = ExtractionHarness.ExtractCSharp(Code);

        result.Keys.Should().Equal("~|~|Hello {user.Name}|~", "~|~|{count} rows|~", "~|~|About Sgx|~", "~|~|Is constant|~");
    }

    [Test]
    public void Extract_When_TwoStringLiteralsAreGivenToGetString_Then_TheCatalogFormIsAssumedAndReported()
    {
        var result = ExtractionHarness.ExtractCSharp(Prologue + "manager.GetString(\"LibA\", \"Open\");" + Epilogue);

        result.Keys.Should().Equal("~|~|LibA|~");
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.Assumed);
        result.Texts[0].IsFormatted.Should().BeTrue();
    }

    [Test]
    public void Extract_When_DomainIsNotAConstant_Then_TheProjectsDomainIsAssumedAndReported()
    {
        var result = ExtractionHarness.ExtractCSharp(Prologue + "manager.Text(name, \"Open\");" + Epilogue);

        result.Keys.Should().Equal("~|~|Open|~");
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.Assumed);
    }

    [Test]
    public void Extract_When_AlignmentIsANamedConstant_Then_ItIsReported()
    {
        var result = ExtractionHarness.ExtractCSharp(Prologue + "L($\"{n,Width} MB\");" + Epilogue);

        result.Keys.Should().Equal("~|~|{n} MB|~");
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.ConstantAlignment);
    }

    [Test]
    [Arguments("L(\"Open\");", false)]
    [Arguments("L($\"Hi {name}\");", true)]
    [Arguments("LN(\"One\", \"Many\", count);", true)]
    [Arguments("manager.Format(Texts.Domain, \"Hi\");", true)]
    [Arguments("catalog.GetString(\"Hi\");", false)]
    [Arguments("catalog.GetString(\"Hi {0}\", n);", true)]
    [Arguments("manager.GetFormattedString(Texts.Domain, null, \"Status: {0}\", new object?[] { value });", true)]
    [Arguments("manager.GetFormattedString(Texts.Domain, null, \"Status\", []);", false)]
    [Arguments("manager.GetFormattedPluralString(Texts.Domain, null, \"{0} file\", \"{0} files\", count, []);", true)]
    public void Extract_When_Called_Then_FormattedIsAsTheRunTimeFormats(string statement, bool expected)
    {
        var result = ExtractionHarness.ExtractCSharp(Prologue + statement + Epilogue);

        result.Texts.Single().IsFormatted.Should().Be(expected);
    }

    [Test]
    public void Extract_When_CommentsHaveTheTranslatorsMarker_Then_TheyAreTheTextsComments()
    {
        var result = ExtractionHarness.ExtractCSharp(Prologue + """
                    // Not for translators.

                    // A note for developers.
                    // TRANSLATORS: Shown on the toolbar.
                    // Keep it short.
                    L("Open");
                    L("Close"); // TRANSLATORS: Closes the file.
                    // A plain comment.
                    L("Save");
            """ + Epilogue);

        result.Texts.Select(x => string.Join("/", x.Comments)).Should().Equal("TRANSLATORS: Shown on the toolbar./Keep it short.", "TRANSLATORS: Closes the file.", string.Empty);
    }

    [Test]
    public void Extract_When_TextSpansLines_Then_TheLineIsTheArgumentsFirstLine()
    {
        var code = Prologue + "L(\n\"Open\");" + Epilogue;
        var expectedLine = Prologue.ReplaceLineEndings("\n").Split('\n').Length + 1;

        var result = ExtractionHarness.ExtractCSharp(code);

        result.Texts.Single().Line.Should().Be(expectedLine);
    }
}
