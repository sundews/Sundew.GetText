// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizeFormatTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests;

using System;
using AwesomeAssertions;
using TUnit.Core;

/// <summary>
/// The interpolated string handler that turns <c>$"..."</c> into a msgid and arguments (design 2.3; the extractor shares the msgid rule, 12.9):
/// the named <see cref="LocalizeFormat.MsgId"/> of the C# shorthand and the numbered <see cref="LocalizeFormat.Format"/> of the legacy catalog API.
/// </summary>
public class LocalizeFormatTest
{
    [Test]
    public void Handler_When_GivenHoles_Then_EachHoleBecomesANumberedPlaceholder()
    {
        var name = "Kim";
        var count = 3;

        LocalizeFormat format = $"{name} has {count} files";

        format.MsgId.Should().Be("{name} has {count} files");
        format.Format.Should().Be("{0} has {1} files");
        format.Arguments.Should().Equal("Kim", 3);
        format.ToString().Should().Be("{0} has {1} files");
    }

    [Test]
    public void Handler_When_HolesHaveAlignmentAndFormat_Then_TheyAreKeptInThePlaceholder()
    {
        var amount = 1234.5;
        var date = new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Unspecified);

        LocalizeFormat format = $"{amount,10:N2} {amount,-5} {date:yyyy-MM-dd}";

        format.Format.Should().Be("{0,10:N2} {1,-5} {2:yyyy-MM-dd}");
        format.MsgId.Should().Be("{amount} {1} {date}");
        format.Arguments.Should().Equal(amount, amount, date);
    }

    [Test]
    public void Handler_When_TheTextHasLiteralBraces_Then_TheyAreEscaped()
    {
        var value = 1;

        LocalizeFormat format = $"{{literal}} {value} }}";

        format.Format.Should().Be("{{literal}} {0} }}");
        format.MsgId.Should().Be("{{literal}} {value} }}");
        string.Format(System.Globalization.CultureInfo.InvariantCulture, format.Format, format.Arguments[0]).Should().Be("{literal} 1 }");
    }

    [Test]
    public void Handler_When_AHoleIsASpanOrAString_Then_ItIsStoredAsAString()
    {
        var span = "abc".AsSpan();
        string? none = null;

        LocalizeFormat format = $"{span}-{none}";

        format.Format.Should().Be("{0}-{1}");
        format.Arguments.Should().Equal(new object?[] { "abc", null });
    }

    [Test]
    public void Conversion_When_GivenAPlainString_Then_ItIsTheFormatWithoutArguments()
    {
        LocalizeFormat converted = "Use {x}";
        var named = LocalizeFormat.FromString("Use {x}");

        converted.Format.Should().Be("Use {x}");
        converted.MsgId.Should().Be("Use {x}");
        converted.Arguments.Should().BeEmpty();
        named.Format.Should().Be("Use {x}");
    }

    [Test]
    public void Default_When_Created_Then_TheFormatIsEmptyWithoutArguments()
    {
        var format = default(LocalizeFormat);

        format.Format.Should().BeEmpty();
        format.MsgId.Should().BeEmpty();
        format.Arguments.Should().BeEmpty();
    }

    [Test]
    public void L_When_TheInterpolationIsConstant_Then_TheStringOverloadGetsTheFoldedText()
    {
        const string nested = "Literal string";

#pragma warning disable SGT0010 // The constant interpolation is what this test is about.
        var text = L($"Nested {nested} param");
#pragma warning restore SGT0010
        LocalizeFormat format = $"Nested {nested} param";

        // The msgid rule the extractor must share (design 12.9): a constant interpolation binds L(string) with the folded text,
        // while a handler that is the only target still gets a hole.
        text.Text.Should().Be("Nested Literal string param");
        text.Arguments.Should().BeEmpty();
        format.Format.Should().Be("Nested {0} param");
        format.MsgId.Should().Be("Nested {nested} param");
        format.Arguments.Should().Equal("Literal string");
    }

    [Test]
    public void Handler_When_GivenHoles_Then_EachHoleKeepsTheTextOfItsExpression()
    {
        var name = "Kim";
        var total = 3;
        var items = new[] { 1, 2 };

        // The compiler passes the text of the bound expression, without checked(...) (and without redundant parentheses, which StyleCop forbids here).
        LocalizeFormat format = $"{name} {checked(total)} {total,5:N0} {items.Length} {name.AsSpan()} {total + 1:D2}";

        format.GetExpression(0).Should().Be("name");
        format.GetExpression(1).Should().Be("total");
        format.GetExpression(2).Should().Be("total");
        format.GetExpression(3).Should().Be("items.Length");
        format.GetExpression(4).Should().Be("name.AsSpan()");
        format.GetExpression(5).Should().Be("total + 1");
        format.GetExpression(6).Should().BeNull();
        format.GetExpression(-1).Should().BeNull();
    }

    [Test]
    public void Handler_When_MoreHolesAreAppendedThanAnnounced_Then_TheSlotsGrow()
    {
        var format = new LocalizeFormat(0, 1);
        for (var i = 0; i < 9; i++)
        {
            format.AppendLiteral(" ");
            format.AppendFormatted(i, expression: "hole" + i);
        }

        format.Format.Should().Be(" {0} {1} {2} {3} {4} {5} {6} {7} {8}");
        format.MsgId.Should().Be(" {hole0} {hole1} {hole2} {hole3} {hole4} {hole5} {hole6} {hole7} {hole8}");
        format.Arguments.Should().Equal(0, 1, 2, 3, 4, 5, 6, 7, 8);
        format.GetExpression(0).Should().Be("hole0");
        format.GetExpression(8).Should().Be("hole8");
        format.CopyArguments().Should().Equal(0, 1, 2, 3, 4, 5, 6, 7, 8);
    }

    [Test]
    public void FindCountArguments_When_TwoHolesAreWrittenLikeTheCount_Then_TheyAreOneArgumentWithItsBitSet()
    {
        var done = 2;
        var total = 5;

        LocalizeFormat format = $"{total}: {done} of {checked(total)}";
        var shape = format.GetShape()!;

        format.MsgId.Should().Be("{total}: {done} of {total}");
        shape.FindCountArguments("total").Should().Be(0b01UL);
        shape.FindCountArguments("done").Should().Be(0b10UL);
        shape.FindCountArguments("other").Should().Be(0UL);
    }

    [Test]
    public void FindCountArguments_When_TheCountExpressionIsNull_Then_NoArgumentIsACountArgument()
    {
        var total = 5;

        LocalizeFormat format = $"{total} files";

        format.GetShape()!.FindCountArguments(null).Should().Be(0UL);
    }

    [Test]
    public void FindCountArguments_When_TheArgumentIsPastTheSixtyFourth_Then_ItIsNeverACountArgument()
    {
        // Holes written like the count with different formats are different arguments.
        var format = new LocalizeFormat(0, 66);
        for (var i = 0; i < 66; i++)
        {
            format.AppendLiteral(" ");
            format.AppendFormatted(i, "D" + i, expression: i == 0 || i == 63 || i >= 64 ? "count" : "other" + i);
        }

        var shape = format.GetShape()!;

        shape.ArgumentCount.Should().Be(66);
        shape.FindCountArguments("count").Should().Be(1UL | (1UL << 63));
    }
}
