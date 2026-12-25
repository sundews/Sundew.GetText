// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TranslationFormatsTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Formats;

using System.Collections.Generic;
using System.Linq;
using System.Text;
using AwesomeAssertions;
using Sundew.GetText.Shared;
using TUnit.Core;

/// <summary>
/// The copy of a .po that <c>msgfmt -c</c> checks: what is removed, what is left, the line numbers and the formats that are reported.
/// </summary>
public class TranslationFormatsTest
{
    private const string Header = "msgid \"\"\nmsgstr \"\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\n";
    private const string Flag = "#, python-brace-format\n";

    [Test]
    [Arguments("{price}", "{price}")]
    [Arguments("{price:N0}", "{price}")]
    [Arguments("{price,12}", "{price}")]
    [Arguments("{price,-12:#,##0.0%} for {count:N0} stk", "{price} for {count} stk")]
    [Arguments("{price:}", "{price}")]
    [Arguments("{user.Total:C}", "{user.Total}")]
    [Arguments("{0:N3} MB", "{0} MB")]
    [Arguments("{{price:N0}} {price:N0}", "{{price:N0}} {price}")]
    [Arguments("{time:hh\\\\:mm}", "{time}")]
    [Arguments("{day:'\\\"'d}", "{day}")]
    [Arguments("{price:N0}\"\n\"{count:N0", "{price}\"\n\"{count:N0")]
    [Arguments("{price:N\"\n\"0} kr\"\n\"{count:N0}", "{price\"\n\"} kr\"\n\"{count}")]
    [Arguments("\\x7bprice:N0\\175", "\\x7bprice\\175")]
    [Arguments("Størrelse: {størrelse:N0} ÷ {n:N0}", "Størrelse: {størrelse} ÷ {n}")]
    [Arguments("{price", "{price")]
    [Arguments("{:N0} {,5}", "{:N0} {,5}")]
    [Arguments("{price:{width}} {count:N0}", "{price:{width}} {count:N0}")]
    [Arguments("price: N0", "price: N0")]
    public void RemoveFromPo_When_ATranslationHasFormats_Then_OnlyTheyAreRemoved(string translation, string expected)
    {
        var entry = Flag + "msgid \"x\"\nmsgstr \"";

        var copy = Remove(Header + entry + translation + "\"\n");

        copy.Should().Be(translation == expected ? null : Header + entry + expected + "\"\n");
    }

    [Test]
    [Arguments("#, python-brace-format\nmsgid \"x\"\nmsgstr \"{a:N0}\"\n", true)]
    [Arguments("#: A.cs:1\n#, python-brace-format, no-wrap\n#| msgid \"y\"\nmsgctxt \"c\"\nmsgid \"x\"\nmsgid_plural \"xs\"\nmsgstr[0] \"{a}\"\nmsgstr[1] \"{a:N0}\"\n", true)]
    [Arguments("#,python-brace-format\nmsgid \"x\"\nmsgstr \"{a:N0}\"\n", true)]
    [Arguments("#, no-wrap python-brace-format\nmsgid \"x\"\nmsgstr \"{a:N0}\"\n", true)]
    [Arguments("#, no-wrap\tpossible-python-brace-format\r\nmsgid \"x\"\r\nmsgstr \"{a:N0}\"\r\n", true)]
    [Arguments("#, python-brace-format fuzzy\nmsgid \"x\"\nmsgstr \"{a:.2f}\"\n", false)]
    [Arguments("#= python-brace-format\nmsgid \"x\"\nmsgstr \"{a:N0}\"\n", true)]
    [Arguments("#, possible-python-brace-format\nmsgid \"x\"\nmsgstr \"{a:N0}\"\n", true)]
    [Arguments("#, python-brace-format\nmsgid \"x\" msgstr \"{a:N0}\"\n", true)]
    [Arguments("#, python-brace-format\n\tmsgid \"x\"\n\tmsgstr\n\t\"{a:N0}\"", true)]
    [Arguments("#, fuzzy, python-brace-format\nmsgid \"x\"\nmsgstr \"{a:.2f}\"\n", false)]
    [Arguments("#, fuzzy\n#, python-brace-format\nmsgid \"x\"\nmsgstr \"{a:.2f}\"\n", false)]
    [Arguments("#, no-python-brace-format\nmsgid \"x\"\nmsgstr \"{a:.2f}\"\n", false)]
    [Arguments("#, python-format\nmsgid \"x\"\nmsgstr \"{a:.2f}\"\n", false)]
    [Arguments("#. python-brace-format\n#: python-brace-format\nmsgid \"x\"\nmsgstr \"{a:.2f}\"\n", false)]
    [Arguments("#, python-brace-format\nmsgid \"{a:.2f}\"\nmsgid_plural \"{a:.2f}\"\nmsgstr[0] \"\"\n", false)]
    [Arguments("#, python-brace-format\n#~ msgid \"x\"\n#~ msgstr \"{a:.2f}\"\n", false)]
    [Arguments("#, python-brace-format\n#~ msgid \"x\"\n#~ msgstr \"y\"\n\nmsgid \"z\"\nmsgstr \"{a:.2f}\"\n", false)]
    [Arguments("#, python-brace-format\nmsgid \"x\"\nmsgstr \"{a}\"\n\nmsgid \"z\"\nmsgstr \"{a:.2f}\"\n", false)]
    public void RemoveFromPo_When_AnEntryIsRead_Then_OnlyAFlaggedCurrentTranslationIsChecked(string entries, bool isRemoved)
    {
        var problems = new List<KeyValuePair<int, string>>();

        var copy = Remove(Header + entries, problems);

        copy.Should().Be(isRemoved ? Header + entries.Replace("{a:N0}", "{a}", System.StringComparison.Ordinal) : null);
        problems.Should().BeEmpty();
    }

    [Test]
    public void RemoveFromPo_When_AFormatIsRemoved_Then_EveryLineKeepsItsNumberAndLineEnd()
    {
        var po = (Header + Flag + "msgid \"x\"\nmsgstr \"\"\n\"{a:N\"\n\"0}\"\n\n" + Flag + "msgid \"y\"\nmsgstr \"{b:C}\"\n").Replace("\n", "\r\n", System.StringComparison.Ordinal);

        var copy = Remove(po);

        copy.Should().Be(po.Replace(":N\"", "\"", System.StringComparison.Ordinal).Replace("\"0}", "\"}", System.StringComparison.Ordinal).Replace(":C", string.Empty, System.StringComparison.Ordinal));
    }

    [Test]
    [Arguments("UTF-8", true)]
    [Arguments("ISO-8859-1", true)]
    [Arguments("EUC-JP", true)]
    [Arguments("Shift_JIS", false)]
    [Arguments("GBK", false)]
    [Arguments("gb18030", false)]
    [Arguments("BIG5-HKSCS", false)]
    [Arguments("JOHAB", false)]
    public void RemoveFromPo_When_ACharacterCanHaveTheByteOfABrace_Then_ThereIsNoCopy(string charset, bool isRemoved)
    {
        var problems = new List<KeyValuePair<int, string>>();

        var copy = Remove("# charset=GBK or charset=UTF-8\n" + Header.Replace("UTF-8", charset, System.StringComparison.Ordinal) + Flag + "msgid \"x\"\nmsgstr \"{a:.2f}\"\n", problems);

        (copy != null).Should().Be(isRemoved);
        problems.Count.Should().Be(isRemoved ? 1 : 0);
    }

    [Test]
    public void RemoveFromPo_When_FormatsCannotBeRight_Then_EachIsReportedAtItsLine()
    {
        var problems = new List<KeyValuePair<int, string>>();

        Remove(
            Header + Flag + "msgid \"x\"\nmsgstr \"\"\n\"{a:N0} \"\n\"{størrelse:.2f} {b,x}\"\n\n#, csharp-format\nmsgid \"{0:N2}\"\nmsgstr \"{0:,d}\"\n\n" + Flag + "msgid \"y\"\nmsgstr \"{a:{b}}\"\n",
            problems);

        problems.Select(x => x.Key).Should().Equal(9, 9, 13, 17);
        problems[0].Value.Should().Be("the format '.2f' of {størrelse} looks like Python's, which .NET shows as text; write a .NET format, such as N2, or {størrelse} for the format of the source text");
        problems[1].Value.Should().Be("the width 'x' of {b} is not a number, so the width and the format of the source text are used");
        problems[2].Value.Should().StartWith("the format ',d' of {0} looks like Python's");
        problems[3].Value.Should().StartWith("the format of {a} is another placeholder");
    }

    [Test]
    [Arguments("{a,5}")]
    [Arguments("{a, -5 :N0}")]
    [Arguments("{a,0}")]
    public void Remove_When_TheWidthIsANumber_Then_ItIsNotReported(string translation)
    {
        var problems = new List<string>();

        TranslationFormats.Remove(translation, problems).Should().Be("{a}");

        problems.Should().BeEmpty();
    }

    [Test]
    [Arguments("{a,}", "")]
    [Arguments("{a,+5}", "+5")]
    [Arguments("{a,-}", "-")]
    [Arguments("{a,5 5:N0}", "5 5")]
    public void Remove_When_TheWidthIsNotANumber_Then_ItIsReported(string translation, string width)
    {
        var problems = new List<string>();

        TranslationFormats.Remove(translation, problems).Should().Be("{a}");

        problems.Should().ContainSingle().Which.Should().StartWith("the width '" + width + "' of {a} is not a number");
    }

    private static string? Remove(string po, List<KeyValuePair<int, string>>? problems = null)
    {
        var copy = TranslationFormats.RemoveFromPo(Encoding.UTF8.GetBytes(po), problems ?? new List<KeyValuePair<int, string>>());
        return copy is null ? null : Encoding.UTF8.GetString(copy);
    }
}
