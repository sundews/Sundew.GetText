// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HoleNamesTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Internal;

using AwesomeAssertions;
using Sundew.GetText.Internal;
using TUnit.Core;

/// <summary>
/// The rule that names a hole of a named msgid from the source text of its expression, shared with the generator (named msgids at run time).
/// </summary>
public class HoleNamesTest
{
    [Test]
    [Arguments("done", "done")]
    [Arguments("files.Count", "files.Count")]
    [Arguments("user.Name.Length", "user.Name.Length")]
    [Arguments("_count", "_count")]
    [Arguments("this.total", "total")]
    [Arguments("base.total", "total")]
    [Arguments("this.files.Count", "files.Count")]
    [Arguments("maybe?.Count", "maybe.Count")]
    [Arguments("maybe? .Count", "maybe.Count")]
    [Arguments("a?.b?.c", "a.b.c")]
    [Arguments("@event", "event")]
    [Arguments("this.@event.Count", "event.Count")]
    [Arguments("@true", "true")]
    [Arguments("(int)count", "count")]
    [Arguments("(long) items.Count", "items.Count")]
    [Arguments("( nuint )count", "count")]
    [Arguments("(int)(done)", "done")]
    [Arguments("((long)(x . y))", "x.y")]
    [Arguments("(done)", "done")]
    [Arguments(" done ", "done")]
    [Arguments("files . Count", "files.Count")]
    [Arguments("files\r\n            .Count", "files.Count")]
    [Arguments("name!", "name")]
    [Arguments("files!.Count", "files.Count")]
    [Arguments("files! .Count!", "files.Count")]
    [Arguments("størrelse", "størrelse")]
    [Arguments("गिनती", "गिनती")]
    [Arguments("this.फ़ाइलें.गिनती", "फ़ाइलें.गिनती")]
    [Arguments("(int)गिनती", "गिनती")]
    [Arguments("a\u0301b", "a\u0301b")]
    [Arguments("x\u203Fy", "x\u203Fy")]
    [Arguments("\u2160x", "\u2160x")]
    public void Derive_When_TheExpressionIsANamePath_Then_ItIsNamedByThePath(string expression, string expected)
    {
        HoleNames.Derive(expression).Should().Be(expected);
    }

    [Test]
    [Arguments("GetCount()")]
    [Arguments("a + b")]
    [Arguments("items[0]")]
    [Arguments("1")]
    [Arguments("1.5")]
    [Arguments("\"text\"")]
    [Arguments("true")]
    [Arguments("false")]
    [Arguments("null")]
    [Arguments("default")]
    [Arguments("this")]
    [Arguments("base")]
    [Arguments("(object)x")]
    [Arguments("(int)GetCount()")]
    [Arguments("global::System.Environment.ProcessorCount")]
    [Arguments("Get<int>()")]
    [Arguments("List<int>.Empty")]
    [Arguments("done /* comment */")]
    [Arguments("a?.b()")]
    [Arguments("-x")]
    [Arguments("x.")]
    [Arguments(".x")]
    [Arguments("a..b")]
    [Arguments("x.1")]
    [Arguments("this.")]
    [Arguments("done switch { 1 => \"a\", _ => \"b\" }")]
    [Arguments("")]
    [Arguments("   ")]
    [Arguments("(")]
    [Arguments("(int")]
    public void Derive_When_TheExpressionIsNotANamePath_Then_ItHasNoName(string expression)
    {
        HoleNames.Derive(expression).Should().BeNull();
    }

    [Test]
    public void Derive_When_TheExpressionIsNull_Then_ItHasNoName()
    {
        HoleNames.Derive(null).Should().BeNull();
        HoleNames.Derive(null, out var cast).Should().BeNull();
        cast.Should().BeNull();
    }

    [Test]
    [Arguments("ratio", "ratio", null)]
    [Arguments("this.ratio!", "ratio", null)]
    [Arguments("(ratio)", "ratio", null)]
    [Arguments("(int)ratio", "ratio", "(int)")]
    [Arguments("( int ) ratio", "ratio", "(int)")]
    [Arguments("((int)this.ratio)", "ratio", "(int)")]
    [Arguments("(int)(ratio)", "ratio", "(int)")]
    [Arguments("(long)(int)ratio", "ratio", "(long)(int)")]
    [Arguments("(int)(int)ratio", "ratio", "(int)")]
    [Arguments("(int)((int)ratio)", "ratio", "(int)")]
    [Arguments("(int)(long)(int)ratio", "ratio", "(int)(long)(int)")]
    [Arguments("(nuint)@ratio!", "ratio", "(nuint)")]
    [Arguments("(sbyte)a?.b", "a.b", "(sbyte)")]
    [Arguments("(int)GetCount()", null, null)]
    [Arguments("(double)ratio", null, null)]
    public void Derive_When_ANameIsCast_Then_TheCastIsReturnedNormalized(string expression, string? expectedName, string? expectedCast)
    {
        // The user's decision B: holes with the same name are one argument only with the same cast, compared as normalized text.
        HoleNames.Derive(expression, out var cast).Should().Be(expectedName);
        cast.Should().Be(expectedCast);
    }

    [Test]
    [Arguments("done")]
    [Arguments("files.Count")]
    public void Derive_When_TheTextIsItsName_Then_TheTextIsReturned(string expression)
    {
        HoleNames.Derive(expression).Should().BeSameAs(expression);
    }
}
