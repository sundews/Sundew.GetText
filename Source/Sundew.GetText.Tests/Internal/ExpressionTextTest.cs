// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExpressionTextTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Internal;

using AwesomeAssertions;
using Sundew.GetText.Internal;
using TUnit.Core;

/// <summary>
/// The textual rule that decides which holes of a plural hold its count, shared with SGT0004 (decision 3, follow-up design 3.3).
/// </summary>
public class ExpressionTextTest
{
    [Test]
    [Arguments("total", " total ")]
    [Arguments("items.Count", "items . Count")]
    [Arguments("(total)", "total")]
    [Arguments("((total))", "total")]
    [Arguments("(total)", "((total))")]
    [Arguments("(long)total", "total")]
    [Arguments("(long) items.Count", "items.Count")]
    [Arguments("( int )total", "total")]
    [Arguments("(nuint)@total", "@total")]
    [Arguments("total\r\n    + 1", "total + 1")]
    [Arguments("d[\"a b\"]", "d[ \"a b\" ]")]
    [Arguments("GetCount( )", "GetCount()")]
    [Arguments("a  b", "a\tb")]
    [Arguments("f(\")\") + 1", "f( \")\" )+1")]
    [Arguments("(f(')'))", "f(')')")]
    [Arguments("@\"a\"\" (b\" + x", "@\"a\"\" (b\"+x")]
    [Arguments("@total", "total")]
    [Arguments("(long)@total", "total")]
    [Arguments("items.@Count", "items.Count")]
    [Arguments("a - -b", "a - - b")]
    [Arguments("-a + b", "- a+b")]
    [Arguments("\"\" + x", "\"\"+x")]
    [Arguments("\"\"\" a \"b c\" \"\"\" + x", "\"\"\" a \"b c\" \"\"\"+x")]
    [Arguments("$@\"a\\\" + x", "$@\"a\\\"+x")]
    [Arguments("@$\"a\\\" + x", "@$\"a\\\"+x")]
    public void Matches_When_TheTextsAreWrittenAlike_Then_True(string left, string right)
    {
        ExpressionText.Matches(left, right).Should().BeTrue();
    }

    [Test]
    [Arguments("this.total", "total")]
    [Arguments("base.total", "this.total")]
    [Arguments("total!", "total")]
    [Arguments("maybe?.Count", "maybe.Count")]
    [Arguments("maybe!.Count", "this.maybe?.Count")]
    [Arguments("(int)(total)", "total")]
    [Arguments("(int)this.total", "total")]
    [Arguments("(this.total)", "@total")]
    public void Matches_When_NamePathsHaveTheSameName_Then_True(string left, string right)
    {
        // The user's decision D: the count matches a hole by name, as holes match each other (decision A), and a cast is tolerated.
        ExpressionText.Matches(left, right).Should().BeTrue();
        ExpressionText.Matches(right, left).Should().BeTrue();
        ExpressionText.Matches(left, HoleNames.Derive(left), right, HoleNames.Derive(right)).Should().BeTrue();
    }

    [Test]
    [Arguments("(double)total", "total")]
    [Arguments("(long)a + b", "a + b")]
    [Arguments("(a) + (b)", "a + b")]
    [Arguments("items.Count()", "items.Count")]
    [Arguments("total /* c */", "total")]
    [Arguments("d[\"a b\"]", "d[\"ab\"]")]
    [Arguments("Total", "total")]
    [Arguments("a b", "ab")]
    [Arguments("x is int", "xisint")]
    [Arguments("new Foo()", "newFoo()")]
    [Arguments(null, "total")]
    [Arguments(null, null)]
    [Arguments("", "")]
    [Arguments("  ", "  ")]
    [Arguments("()", "( )")]
    [Arguments("'a b'", "'ab'")]
    [Arguments("- -a", "--a")]
    [Arguments("a - -b", "a--b")]
    [Arguments("a < = b", "a <= b")]
    [Arguments("\"\"\" a \"b c\" \"\"\"", "\"\"\" a \"b  c\" \"\"\"")]
    [Arguments("\"\"\"\" a \"\"\" b \"\"\"\"", "\"\"\"\" a \"\"\"  b \"\"\"\"")]
    [Arguments("@\"a b\"", "\"a b\"")]
    [Arguments("this.total", "total2")]
    [Arguments("items.Count", "Count")]
    [Arguments("this.total", "this.total()")]
    public void Matches_When_TheTextsDiffer_Then_False(string? left, string? right)
    {
        ExpressionText.Matches(left, right).Should().BeFalse();
    }

    [Test]
    [Arguments("total", " total ")]
    [Arguments("(long) items.Count", "items.Count")]
    [Arguments("(int)(total)", "total")]
    [Arguments("a b", "ab")]
    [Arguments(null, "total")]
    [Arguments("d[\"a b\"]", "d[ \"a b\" ]")]
    public void Matches_When_TheArgumentsAreSwapped_Then_TheAnswerIsTheSame(string? left, string? right)
    {
        ExpressionText.Matches(right, left).Should().Be(ExpressionText.Matches(left, right));
    }

    [Test]
    [Arguments("(int)total", "total", false)]
    [Arguments("(long) items.Count", "items.Count", false)]
    [Arguments("(int)(total)", "total", false)]
    [Arguments("(int)total", "( int ) total", true)]
    [Arguments("@total", "total", true)]
    [Arguments(" total ", "total", true)]
    [Arguments("(total)", "total", true)]
    [Arguments("items . Count", "items.Count", true)]
    [Arguments("this.total", "total", false)]
    [Arguments(null, null, false)]
    public void IsSameValue_When_Compared_Then_LikeMatchesExceptThatACastCounts(string? left, string? right, bool expected)
    {
        ExpressionText.IsSameValue(left, right).Should().Be(expected);
        ExpressionText.IsSameValue(right, left).Should().Be(expected);
    }

    [Test]
    public void Matches_When_TheNameHasCombiningMarks_Then_ItsCastIsSkippedAsForAnyName()
    {
        ExpressionText.Matches("(int)\u0917\u093F\u0928\u0924\u0940", "\u0917\u093F\u0928\u0924\u0940").Should().BeTrue();
    }
}
