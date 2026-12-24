// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoLoaderMatchesMsgfmtTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Po;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Gettext;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using Sundew.GetText.Loaders;
using TUnit.Core;

/// <summary>
/// The core's <see cref="PoLoader"/> gives the catalog that <see cref="MoLoader"/> gives for the MO file msgfmt compiles from the same PO file,
/// and refuses what msgfmt refuses to read.
/// </summary>
public class PoLoaderMatchesMsgfmtTest
{
    private const string Header = "msgid \"\"\nmsgstr \"\"\n\"Language: da\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\"Plural-Forms: nplurals=2; plural=(n != 1);\\n\"\n\n";

    /// <summary>
    /// Gets files that msgfmt reads.
    /// </summary>
    /// <returns>The files, by name.</returns>
    public static IEnumerable<(string Name, string Po)> ValidFiles()
    {
        yield return ("HeaderOnly", Header);
        yield return ("StringsOnOneLine", Header + "msgid \"a\" \"b\"\nmsgstr \"x\"\n\"y\" \"z\"\n");
        yield return ("EntriesOnOneLine", Header + "msgid \"a\" msgstr \"b\" msgid\"c\"msgstr\"d\"\n");
        yield return ("MultiLine", Header + "msgid \"\"\n\"a\\n\"\n\"b\"\nmsgstr \"\"\n\"c\\n\"\n\n\"d\"\n");
        yield return ("Escapes", Header + "msgid \"a\\a\\b\\f\\n\\r\\t\\v\\\\\\\"z\"\nmsgstr \"\\101\\x41\\x4142\\1012\\303\\245 \\xc3\\xa5 æ\"\n");
        yield return ("NullEscape", Header + "msgid \"a\"\nmsgstr \"x\\0y\" \"z\"\n\nmsgid \"b\\0c\"\nmsgstr \"x\"\n\nmsgid \"d\"\nmsgstr \"\\0y\"\n");
        yield return ("EscapeThatIsNotUtf8", Header + "msgid \"a\"\nmsgstr \"x\\377y\"\n");
        yield return ("LineContinuation", Header + "msgid \"a\\\nb\"\nmsgstr \"x\"\nmsg\\\nid \"c\"\nmsgstr \"y\"\n# a comment \\\nmsgid \"in the comment\"\nmsgid \"d\"\nmsgstr \"z\"\n");
        yield return ("CarriageReturns", (Header + "msgid \"a\"\nmsgstr \"x\"\n").Replace("\n", "\r\n", StringComparison.Ordinal));
        yield return ("NoFinalLineEnd", Header + "msgid \"a\"\nmsgstr \"x\"");
        yield return ("Contexts", Header + "msgctxt \"\"\nmsgid \"a\"\nmsgstr \"x\"\n\nmsgctxt \"c\"\nmsgid \"a\"\nmsgstr \"y\"\n\nmsgid \"a\"\nmsgstr \"z\"\n\nmsgctxt \"c\"\nmsgid \"\"\nmsgstr \"empty\"\n");
        yield return ("PluralForms", Header + "msgid \"a\"\nmsgid_plural \"as\"\nmsgstr[0] \"x\"\nmsgstr[1] \"\"\n\nmsgid \"b\"\nmsgid_plural \"bs\"\nmsgstr[0] \"\"\nmsgstr[1] \"y\"\n\nmsgid \"c\"\nmsgid_plural \"cs\"\nmsgstr [ 0 ] \"\" \"x\"\nmsgstr[01]\n\"y\"\n\nmsgid \"d\"\nmsgid_plural \"\"\nmsgstr[0] \"x\"\nmsgstr[1] \"y\"\n");
        yield return ("TooFewAndTooManyPluralForms", Header + "msgid \"a\"\nmsgid_plural \"as\"\nmsgstr[0] \"x\"\n\nmsgid \"b\"\nmsgid_plural \"bs\"\nmsgstr[0] \"x\"\nmsgstr[1] \"y\"\nmsgstr[2] \"z\"\n");
        yield return ("Untranslated", Header + "msgid \"a\"\nmsgstr \"\"\n\nmsgid \"b\"\nmsgstr \"x\"\n");
        yield return ("Fuzzy", Header + "#,fuzzy\nmsgid \"a\"\nmsgstr \"x\"\n\n#, c-format,fuzzy , no-wrap\nmsgid \"b\"\nmsgstr \"x\"\n\n#, Fuzzy\nmsgid \"c\"\nmsgstr \"x\"\n\n#, fuzzy-not, notfuzzy, fuzz\nmsgid \"d\"\nmsgstr \"x\"\n\n#,c-format fuzzy\nmsgid \"e\"\nmsgstr \"x\"\n\n#= fuzzy\nmsgid \"f\"\nmsgstr \"x\"\n\n# , fuzzy\nmsgid \"g\"\nmsgstr \"x\"\n");
        yield return ("FuzzyFarFromItsEntry", Header + "#, fuzzy\n\n# later\n#, c-format\n\nmsgid \"a\"\nmsgstr \"x\" #, fuzzy\nmsgid \"b\"\nmsgstr \"x\"\n  #, fuzzy\nmsgctxt \"k\"\nmsgid \"a\"\nmsgstr \"x\"\n#. fuzzy\n#: fuzzy\n#:, fuzzy\nmsgid \"c\"\nmsgstr \"x\"\n#!fuzzy\nmsgid \"d\"\nmsgstr \"x\"\n");
        yield return ("FuzzyObsolete", Header + "#, fuzzy\n#~ msgid \"a\"\n#~ msgstr \"x\"\nmsgid \"b\"\nmsgstr \"x\"\n");
        yield return ("FuzzyHeader", "#, fuzzy\n" + Header + "msgid \"a\"\nmsgstr \"b\"\n");
        yield return ("Previous", Header + "#, fuzzy\n#| msgctxt \"old\"\n#| msgid \"a\"\n#| \"more\"\n#| msgid_plural \"b\"\nmsgid \"x\"\nmsgstr \"y\"\n\n#| msgid \"a\"\nmsgid \"xx\"\nmsgstr \"y\"\n\n#~| msgid \"a\"\n#~ msgid \"zz\"\n#~ msgstr \"y\"\n");
        yield return ("Obsolete", Header + "#~ msgid \"a\" msgstr \"x\"\nmsgid \"b\"\nmsgstr \"c\"\n#~msgid \"d\"\n  #~ msgstr \"e\"\n#~ msgid \"q\"\n#~ msgid_plural \"y\"\n#~ msgstr[0] \"a\"\n#~ msgstr[1] \"a\"\n#~ \"b\"\n#~ # comment\n#~\n");
        yield return ("CreationDates", "msgid \"\"\nmsgstr \"POT-Creation-Date: 1\\nX-POT-Creation-Date: 2\\nContent-Type: text/plain; charset=UTF-8\\nPOT-Creation-Date: 3\\nLanguage: da\\n\"\n");
        yield return ("CreationDateLast", "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=UTF-8\\nPOT-Creation-Date: 1\"\n");
        yield return ("CreationDateInAnotherField", "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=UTF-8\\nX-POT-Creation-Date: 2\\nPOT-Creation-Date: 3\\n\"\n");
        yield return ("EmptyComments", Header + "#\n#|\n#,\n#.\n#:\nmsgid \"q\"\nmsgstr \"y\"\n");
        yield return ("HeaderLast", "msgid \"a\"\nmsgstr \"å\"\n\n" + Header);
        yield return ("HeaderWithoutLineEnd", "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=UTF-8\"\n\nmsgid \"a\"\nmsgstr \"å\"\n");
        yield return ("HeaderInLowerCase", "msgid \"\"\nmsgstr \"Content-Type: text/html; charset=utf-8\\nlanguage: de-AT\\nplural-forms: nplurals=3; plural=n%3;\\nX-A: 1:2\\nNone\\n\"\n\nmsgid \"a\"\nmsgstr \"å\"\n");
        yield return ("HeaderFieldTwice", "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=UTF-8\\nLanguage: da\\nLanguage: de\\n\"\n\nmsgid \"a\"\nmsgstr \"b\"\n");
        yield return ("UnknownLanguage", "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=UTF-8\\nLanguage: not a language\\n\"\n\nmsgid \"a\"\nmsgstr \"b\"\n");
        yield return ("MalformedPluralForms", "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=UTF-8\\nLanguage: fr\\nPlural-Forms: nplurals=INTEGER; plural=EXPRESSION;\\n\"\n\nmsgid \"a\"\nmsgstr \"b\"\n");
        yield return ("NoHeader", "msgid \"a\"\nmsgstr \"b\"\n");
        yield return ("EmptyHeader", "msgid \"\"\nmsgstr \"\"\n\nmsgid \"a\"\nmsgstr \"b\"\n");
        yield return ("NoCharset", "msgid \"\"\nmsgstr \"Language: da\\n\"\n\nmsgid \"a\"\nmsgstr \"b\"\n");
        yield return ("CharsetPlaceholder", "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=CHARSET\\n\"\n\nmsgid \"a\"\nmsgstr \"b\"\n");
        yield return ("NoCharsetButNotAsciiInWhatIsLeftOut", "# blåbær\nmsgid \"\"\nmsgstr \"Language: da\\n\"\n\n#, fuzzy\nmsgid \"å\"\nmsgstr \"b\"\n\nmsgid \"æ\"\nmsgstr \"\"\n\n#~ msgid \"ø\"\n#~ msgstr \"b\"\n\nmsgid \"a\"\nmsgstr \"b\"\n");
        yield return ("LineBreaks", Header + "msgid \"\\na\\n\"\nmsgstr \"\\nx\\n\"\n\nmsgid \"\"\n\"b\\n\"\nmsgid_plural \"bs\\n\"\nmsgstr[0] \"x\\n\"\nmsgstr[1] \"y\\n\"\n\nmsgctxt \"c\\n\"\nmsgid \"a\"\nmsgstr \"x\"\n\nmsgctxt \"c\"\nmsgid \"\"\nmsgstr \"x\\n\"\n");
        yield return ("LineBreaksInWhatIsLeftOut", Header + "#, fuzzy\nmsgid \"a\\n\"\nmsgstr \"x\"\n\nmsgid \"b\\n\"\nmsgstr \"\"\n\n#~ msgid \"c\\n\"\n#~ msgstr \"x\"\n\nmsgid \"d\\n\"\nmsgid_plural \"ds\"\nmsgstr[0] \"\"\nmsgstr[1] \"x\"\n");
        yield return ("ContextSeparatorAfterANull", "# \u0004\n" + Header + "msgid \"a\\0\\004\u0004b\"\nmsgstr \"x\"\n");
        yield return ("Empty", string.Empty);
        yield return ("CommentOnly", "# nothing here\n");
    }

    /// <summary>
    /// Gets files that msgfmt refuses to read, with the line of the error.
    /// </summary>
    /// <returns>The files, by name.</returns>
    public static IEnumerable<(string Name, string Po, int Line)> MalformedFiles()
    {
        yield return ("CommentInAnEntry", Header + "msgid \"a\"\n# comment\nmsgstr \"b\"\n", 7);
        yield return ("CommentInATranslation", Header + "msgid \"a\"\nmsgstr \"b\"\n#, fuzzy\n\"c\"\n", 10);
        yield return ("Duplicate", Header + "msgid \"a\"\nmsgstr \"b\"\nmsgid \"a\"\nmsgstr \"c\"\n", 9);
        yield return ("DuplicateOfAnUntranslatedEntry", Header + "msgid \"a\"\nmsgstr \"\"\n\nmsgid \"a\"\nmsgstr \"c\"\n", 10);
        yield return ("DuplicateOfAFuzzyEntry", Header + "#, fuzzy\nmsgid \"a\"\nmsgstr \"z\"\n\nmsgid \"a\"\nmsgstr \"c\"\n", 11);
        yield return ("DuplicateOfAnObsoleteEntry", Header + "#~ msgid \"a\"\n#~ msgstr \"z\"\n\nmsgid \"a\"\nmsgstr \"c\"\n", 10);
        yield return ("DuplicateHeader", Header + "msgid \"\"\nmsgstr \"Language: de\\n\"\n", 7);
        yield return ("IndexWithoutPlural", Header + "msgid \"a\"\nmsgstr[0] \"x\"\n", 8);
        yield return ("PluralWithoutIndex", Header + "msgid \"a\"\nmsgid_plural \"as\"\nmsgstr \"x\"\n", 9);
        yield return ("IndexesOutOfOrder", Header + "msgid \"a\"\nmsgid_plural \"as\"\nmsgstr[1] \"x\"\nmsgstr[0] \"y\"\n", 9);
        yield return ("UnknownEscape", Header + "msgid \"a\\'b\"\nmsgstr \"x\"\n", 7);
        yield return ("HexadecimalWithoutDigits", Header + "msgid \"a\"\nmsgstr \"\\xg\"\n", 8);
        yield return ("OctalDigitTooLarge", Header + "msgid \"a\"\nmsgstr \"\\8\"\n", 8);
        yield return ("PreviousAfterTheId", Header + "msgid \"x\"\n#| msgid \"a\"\nmsgstr \"y\"\n", 7);
        yield return ("PreviousWithoutEntry", Header + "#| msgid \"a\"\n\n#, x\nmsgid \"x\"\nmsgstr \"y\"\n", 9);
        yield return ("PreviousContextOnly", Header + "#| msgctxt \"a\"\nmsgid \"x\"\nmsgstr \"y\"\n", 8);
        yield return ("PartlyObsolete", Header + "#~ msgid \"a\"\nmsgstr \"x\"\n", 8);
        yield return ("PartlyObsoleteString", Header + "#~ msgid \"a\"\n#~ msgstr \"x\"\n\"y\"\n", 9);
        yield return ("PreviousObsoleteOnly", Header + "#~| msgid \"a\"\nmsgid \"zz\"\nmsgstr \"y\"\n", 8);
        yield return ("Domain", Header + "domain \"x\"\nmsgid \"a\"\nmsgstr \"x\"\n", 7);
        yield return ("UnknownKeyword", Header + "msgid \"a\"\nmsgstr \"b\"\nfoo \"x\"\n", 9);
        yield return ("Number", Header + "msgid \"a\"\nmsgstr \"b\"\n12\n", 9);
        yield return ("NoQuotes", Header + "msgid a\nmsgstr \"b\"\n", 7);
        yield return ("UnterminatedString", Header + "msgid \"a\nmsgstr \"b\"\n", 7);
        yield return ("UnterminatedLastString", Header + "msgid \"a\"\nmsgstr \"b", 8);
        yield return ("NoId", Header + "msgstr \"b\"\n", 7);
        yield return ("NoTranslation", Header + "msgid \"b\"\n\nmsgid \"c\"\nmsgstr \"x\"\n", 7);
        yield return ("NoTranslationAtTheEnd", Header + "msgctxt \"c\"\nmsgid \"\"\n\"b\"\n\n", 8);
        yield return ("NoTranslationOfAPlural", Header + "msgid \"b\"\nmsgid_plural \"bs\"\n\n# comment\nmsgid \"c\"\nmsgstr \"x\"\n", 7);
        yield return ("ContextOnly", Header + "msgctxt \"b\"\n", 8);
        yield return ("TwoContexts", Header + "msgctxt \"b\"\nmsgctxt \"b\"\nmsgid \"x\"\nmsgstr \"x\"\n", 8);
        yield return ("ByteOrderMark", "\uFEFF" + Header, 1);
        yield return ("NotAscii", "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=ASCII\\n\"\n\nmsgid \"a\"\nmsgstr \"å\"\n", 5);
        yield return ("UnknownCharset", "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=x-nonexistent\\n\"\n\nmsgid \"a\"\nmsgstr \"å\"\n", 1);
        yield return ("NoCharset", "msgid \"\"\nmsgstr \"Language: da\\n\"\n\nmsgid \"a\"\nmsgstr \"å\"\n", 4);
        yield return ("NoCharsetAndAnEscape", "msgid \"\"\nmsgstr \"Language: da\\n\"\n\nmsgid \"a\"\nmsgstr \"\\303\\245\"\n", 4);
        yield return ("NoHeader", "msgid \"a\"\nmsgid_plural \"å\"\nmsgstr[0] \"b\"\nmsgstr[1] \"c\"\n", 1);
        yield return ("CharsetPlaceholder", "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=CHARSET\\n\"\n\nmsgid \"å\"\nmsgstr \"a\"\n", 4);
        yield return ("EscapeThatIsNotAscii", "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=ASCII\\n\"\n\nmsgid \"a\"\nmsgstr \"\\345\"\n", 5);
        yield return ("LineBreakAtTheEndOfTheIdOnly", Header + "msgid \"\"\n\"a\\n\"\nmsgstr \"x\"\n", 9);
        yield return ("LineBreakAtTheEndOfTheTranslationOnly", Header + "msgid \"a\"\nmsgstr \"x\\n\"\n", 8);
        yield return ("LineBreakAtTheStartOfTheIdOnly", Header + "msgid \"\\na\"\nmsgstr \"x\"\n", 8);
        yield return ("LineBreakMissingInThePlural", Header + "msgid \"a\\n\"\nmsgid_plural \"as\"\nmsgstr[0] \"x\\n\"\nmsgstr[1] \"y\\n\"\n", 9);
        yield return ("LineBreakMissingInAPluralForm", Header + "msgid \"a\\n\"\nmsgid_plural \"as\\n\"\nmsgstr[0] \"x\\n\"\nmsgstr[1] \"\"\n", 9);
        yield return ("ContextSeparatorInTheId", Header + "msgid \"a\\004b\"\nmsgstr \"x\"\n", 7);
        yield return ("ContextSeparatorInTheTranslation", Header + "msgid \"a\"\nmsgstr \"x\"\n\"y\u0004\"\n", 9);
        yield return ("ContextSeparatorInAnObsoleteEntry", Header + "#~ msgid \"a\\x4\"\n#~ msgstr \"x\"\n", 7);
    }

    [Test]
    [RequiresGettext]
    [MethodDataSource(nameof(ValidFiles))]
    public async Task Load_When_MsgfmtReadsTheFile_Then_TheCatalogsAreEqual(string name, string po)
    {
        await CompareAsync(name, Encoding.UTF8.GetBytes(po));
    }

    [Test]
    [RequiresGettext]
    [MethodDataSource(nameof(MalformedFiles))]
    public async Task Load_When_MsgfmtRefusesTheFile_Then_CatalogLoadingExceptionNamesTheLine(string name, string po, int line)
    {
        using var folder = new TempFolder();
        var path = folder.GetPath("in.po");
        File.WriteAllBytes(path, Encoding.UTF8.GetBytes(po));

        var result = await RunMsgfmtAsync(folder, "-c");
        var act = () => new Catalog(new PoLoader(path), CultureInfo.GetCultureInfo("de"));

        result.ExitCode.Should().NotBe(0, name);
        var msgfmtLines = result.Error.Split('\n').Where(x => !x.Contains("warning: ", StringComparison.Ordinal)).Select(x => x.Split(':')).Where(x => x[0] == "in.po" && x.Length > 2).Select(x => x[1]).ToList();
        if (msgfmtLines.Count > 0 && name is not ("PreviousWithoutEntry" or "UnterminatedString"))
        {
            // Those two are named by msgfmt where it gives up, one line further down.
            msgfmtLines.Should().Contain(line.ToString(CultureInfo.InvariantCulture), name);
        }

        act.Should().Throw<CatalogLoadingException>().WithMessage(path + "(" + line + "): *").Which.LineNumber.Should().Be(line, name);
    }

    [Test]
    [RequiresGettext]
    [Arguments("ISO-8859-1", 28591, "blåbær")]
    [Arguments("KOI8-R", 20866, "тест")]
    [Arguments("Shift_JIS", 932, "表示ソ")]
    [Arguments("EUC-JP", 51932, "表示")]
    [Arguments("EUC-KR", 51949, "한국")]
    [Arguments("GB2312", 936, "汉字")]
    [Arguments("GBK", 936, "漢字")]
    [Arguments("GB18030", 54936, "漢字€😀")]
    [Arguments("BIG5", 950, "功能")]
    [Arguments("CP850", 850, "blåbær")]
    [Arguments("CP874", 874, "ไทย")]
    [Arguments("CP932", 932, "表示ソ")]
    [Arguments("CP949", 949, "한국")]
    [Arguments("CP950", 950, "功能")]
    [Arguments("CP1250", 1250, "Łódź")]
    [Arguments("CP1251", 1251, "тест")]
    [Arguments("cp1252", 1252, "blåbær€")]
    [Arguments("CP1253", 1253, "ναι")]
    [Arguments("CP1254", 1254, "ığ")]
    [Arguments("CP1256", 1256, "نعم")]
    [Arguments("CP1257", 1257, "ąž")]
    public async Task Load_When_TheFileHasAnotherCharset_Then_TheCatalogsAreEqual(string charset, int codePage, string text)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var encoding = Encoding.GetEncoding(codePage);
        var escaped = string.Concat(encoding.GetBytes(text).Select(x => "\\" + Convert.ToString(x, 8)));
        var po = "msgid \"\"\nmsgstr \"\"\n\"Content-Type: text/plain; charset=" + charset + "\\n\"\n\nmsgid \"a\"\nmsgstr \"" + text + "\"\n\nmsgid \"" + text + "\"\nmsgstr \"b\"\n\nmsgid \"escaped\"\nmsgstr \"" + escaped + "\\n\"\n\"" + text + escaped + "\"\n";

        var catalog = await CompareAsync(charset, encoding.GetBytes(po));

        catalog.Translations["a"].Should().Equal(text);
        catalog.Translations["escaped"].Should().Equal(text + "\n" + text + text);
    }

    [Test]
    [RequiresGettext]
    [Arguments("EUC-JP", "\\306\\374", "日")]
    [Arguments("EUC-JP", "\\306\"\n\"\\374", "日")]
    [Arguments("Shift_JIS", "\\203A\\203\\\\\\223\\372", "アソ日")]
    [Arguments("GB18030", "\\xba\\xba", "汉")]
    [Arguments("GB2312", "\\303\\245", "氓")]
    public async Task Load_When_ACharacterIsEscapedInItsCharset_Then_TheCatalogsAreEqual(string charset, string translation, string expected)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        var catalog = await CompareAsync(charset, Encoding.Latin1.GetBytes(CreateBytes(charset, translation)));

        catalog.Translations["a"].Should().Equal(expected);
    }

    [Test]
    [RequiresGettext]
    [Arguments("UTF-8", "")]
    [Arguments("EUC-JP", "")]
    [Arguments("CP932", "\u0083")]
    public async Task Load_When_ACommentIsNotValidInTheCharset_Then_TheCatalogsAreEqual(string charset, string lastByte)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        var catalog = await CompareAsync(charset, Encoding.Latin1.GetBytes("# J\u00FFrgen\n" + CreateBytes(charset, "x\"\n\n# J\u00FFrgen" + lastByte + "\nmsgid \"b\"\nmsgstr \"y")));

        catalog.Translations["b"].Should().Equal("y");
    }

    [Test]
    [RequiresGettext]
    [Arguments("EUC-JP", "x\"\n\"\u00C6\u00FC\u00FF\u00C6\u00FC", 6)]
    [Arguments("EUC-JP", "\\306", 5)]
    [Arguments("Shift_JIS", "\u0083", 5)]
    [Arguments("CP1252", "\u0081", 5)]
    [Arguments("UTF-8", "x\"\n\"\u00C6", 6)]
    public async Task Load_When_ATextIsNotValidInTheCharset_Then_CatalogLoadingExceptionNamesTheLine(string charset, string translation, int line)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        using var folder = new TempFolder();
        var path = folder.GetPath("in.po");
        File.WriteAllBytes(path, Encoding.Latin1.GetBytes(CreateBytes(charset, translation)));

        var result = await RunMsgfmtAsync(folder, "--no-hash");
        var act = () => new Catalog(new PoLoader(path));

        result.ExitCode.Should().NotBe(0);
        act.Should().Throw<CatalogLoadingException>().WithMessage(path + "(" + line + "): *").Which.LineNumber.Should().Be(line);
    }

    [Test]
    [RequiresGettext]
    public async Task Load_When_TheHeaderOfAUtf8FileHasOtherBytes_Then_TheCatalogsAreEqual()
    {
        var po = "msgid \"\"\nmsgstr \"\"\n\"Last-Translator: J\u00F8rgen\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\nmsgid \"a\"\nmsgstr \"b\"\n";

        var catalog = await CompareAsync("header", Encoding.Latin1.GetBytes(po));

        catalog.Translations["a"].Should().Equal("b");
    }

    [Test]
    [RequiresGettext]
    public async Task Load_When_TheFileIsOneOfThisRepository_Then_TheCatalogsAreEqual()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var source = typeof(PoLoaderMatchesMsgfmtTest).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(x => x.Key == "SourceDirectory").Value!;
        var files = Directory.GetDirectories(source)
            .SelectMany(x => Directory.EnumerateFiles(x, "*.po*", SearchOption.AllDirectories))
            .Where(x => Path.GetExtension(x) is ".po" or ".pot")
            .Where(x => !Path.GetRelativePath(source, x).Split(Path.DirectorySeparatorChar).Any(folder => folder is "bin" or "obj"))
            .ToList();

        var compared = 0;
        foreach (var file in files)
        {
            // TestData holds a template that is broken on purpose; msgfmt refuses it as the loader does.
            if (Path.GetFileName(file) == "bad.pot")
            {
                var act = () => new Catalog(new PoLoader(file));
                act.Should().Throw<CatalogLoadingException>();
                continue;
            }

            await CompareAsync(file, File.ReadAllBytes(file));
            compared++;
        }

        compared.Should().BeGreaterThan(50);
    }

    [Test]
    [RequiresGettext]
    public async Task Load_When_TheFileIsGenerated_Then_TheCatalogsAreEqual()
    {
        // SGX_WRITER_FUZZ_SEED runs another seed, to look for differences beyond the fixed one.
        var seed = int.TryParse(Environment.GetEnvironmentVariable("SGX_WRITER_FUZZ_SEED"), out var value) ? value : 20261219;
        var random = new Random(seed);
        for (var file = 0; file < 20; file++)
        {
            var po = Generate(random, 200);
            var catalog = await CompareAsync("generated file " + file + " of seed " + seed + ":\n" + po, Encoding.UTF8.GetBytes(po));
            catalog.Translations.Count.Should().BeGreaterThan(20);
        }
    }

    private static async Task<Catalog> CompareAsync(string name, byte[] bytes)
    {
        using var folder = new TempFolder();
        File.WriteAllBytes(folder.GetPath("in.po"), bytes);
        var result = await RunMsgfmtAsync(folder, "--no-hash");
        result.ExitCode.Should().Be(0, result.Error + name);

        // German is neither the language nor the plural rule of the files, so both must come from the file.
        var culture = CultureInfo.GetCultureInfo("de");
        var output = folder.GetPath("out.mo");
        var expected = File.Exists(output) ? new Catalog(new MoLoader(output), culture) : new Catalog(culture);
        using var stream = new MemoryStream(bytes);
        var actual = new Catalog(new PoLoader(stream), culture);

        // Sorted, as BeEquivalentTo compares every key with every other one.
        actual.Translations.Keys.Order(StringComparer.Ordinal).Should().Equal(expected.Translations.Keys.Order(StringComparer.Ordinal), name);
        foreach (var translation in expected.Translations)
        {
            actual.Translations[translation.Key].Should().Equal(translation.Value, "'{0}' of {1}", translation.Key, name);
        }

        actual.CultureInfo.Name.Should().Be(expected.CultureInfo.Name, name);
        actual.PluralRule.NumPlurals.Should().Be(expected.PluralRule.NumPlurals, name);
        Enumerable.Range(0, 200).Select(x => actual.PluralRule.Evaluate(x)).Should().Equal(Enumerable.Range(0, 200).Select(x => expected.PluralRule.Evaluate(x)), name);
        return actual;
    }

    /// <summary>
    /// Creates a file whose characters stand for its bytes.
    /// </summary>
    private static string CreateBytes(string charset, string translation)
    {
        return "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=" + charset + "\\n\"\n\nmsgid \"a\"\nmsgstr \"" + translation + "\"\n";
    }

    private static Task<ProcessResult> RunMsgfmtAsync(TempFolder folder, string option)
    {
        var tools = RequiresGettextAttribute.Locate() ?? throw new InvalidOperationException("GNU gettext was not found.");
        return tools.RunAsync(new ProcessRunner(), "msgfmt", new[] { option, "-o", "out.mo", "in.po" }, folder.Path);
    }

    private static string Generate(Random random, int count)
    {
        var builder = new StringBuilder(Header);
        for (var i = 0; i < count; i++)
        {
            // Unique, as msgfmt also refuses the duplicate of an entry it leaves out.
            var id = Text(random, i);
            var isObsolete = random.Next(8) == 0;
            var isPlural = random.Next(4) == 0;
            var prefix = isObsolete ? "#~ " : string.Empty;
            if (random.Next(5) == 0)
            {
                builder.Append(random.Next(3) switch { 0 => "#, fuzzy\n", 1 => "#, c-format, fuzzy\n", _ => "#: a.cs:1\n#. note, fuzzy\n# translator \"\n" });
            }

            if (random.Next(6) == 0)
            {
                AppendTexts(builder, random, isObsolete ? "#~| " : "#| ", "msgid", Text(random));
            }

            if (random.Next(5) == 0)
            {
                AppendTexts(builder, random, prefix, "msgctxt", Text(random));
            }

            AppendTexts(builder, random, prefix, "msgid", id);
            if (isPlural)
            {
                AppendTexts(builder, random, prefix, "msgid_plural", Text(random));
            }

            for (var form = 0; form < (isPlural ? 2 : 1); form++)
            {
                AppendTexts(builder, random, prefix, isPlural ? "msgstr[" + form + "]" : "msgstr", random.Next(5) == 0 ? string.Empty : Text(random));
            }

            builder.Append(random.Next(4) == 0 ? string.Empty : random.Next(4) == 0 ? "\r\n \t\n" : "\n");
        }

        return builder.ToString();
    }

    private static string Text(Random random, int number = 0)
    {
        // The number and the end keep line ends from the ends of the text, where msgfmt wants them in every text of the entry.
        string[] pieces = { "Open", " ", "file", "{name}", "\\n", "\\t", "\\\\", "\\\"", "æøå", "漢字", "😀", "\\303\\245", "\\x41g", "\\x1", "\\1019", "#", "msgid", "'", "?", "[0]", "\\a", "\u00A0", "\u2028", "\\\n" };
        return number + string.Concat(Enumerable.Range(0, random.Next(1, 8)).Select(_ => pieces[random.Next(pieces.Length)])) + ".";
    }

    private static void AppendTexts(StringBuilder builder, Random random, string prefix, string keyword, string text)
    {
        // A string may be split anywhere between two lines, here between a first and a second half without an escape.
        builder.Append(prefix).Append(keyword).Append(' ');
        var split = text.IndexOf("file", StringComparison.Ordinal);
        if (split >= 0 && random.Next(2) == 0)
        {
            builder.Append('"').Append(text, 0, split).Append("\"\n").Append(prefix).Append('"').Append(text, split, text.Length - split).Append("\"\n");
            return;
        }

        builder.Append('"').Append(text).Append('"').Append(random.Next(10) == 0 ? "\r\n" : "\n");
    }
}
