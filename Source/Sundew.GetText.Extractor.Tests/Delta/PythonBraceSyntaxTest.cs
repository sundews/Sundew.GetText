// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PythonBraceSyntaxTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Delta;

using AwesomeAssertions;
using Sundew.GetText.Extractor.Gettext;
using TUnit.Core;

/// <summary>
/// The python-brace-format grammar of <c>msgfmt -c</c> (GNU gettext 1.0), as probed: what it accepts and what it refuses.
/// </summary>
public class PythonBraceSyntaxTest
{
    [Test]
    [Arguments("Plain text", true)]
    [Arguments("{name} and {0} and {}", true)]
    [Arguments("{user.Name} {items[0]} {a.b[c]}", true)]
    [Arguments("{{literal}} }", true)]
    [Arguments("{count:>5} {a:*^10} {b:+#08.2f} {c:.3} {d:x} {e:%}", true)]
    [Arguments("{a:{width}}", true)]
    [Arguments("{name", false)]
    [Arguments("{count:N0}", false)]
    [Arguments("{a:,.2f}", false)]
    [Arguments("{a:s}", false)]
    [Arguments("{a:,}", false)]
    [Arguments("{a!r}", false)]
    [Arguments("{a b}", false)]
    public void IsValid_When_AFormatIsChecked_Then_ItAgreesWithMsgfmt(string text, bool expected)
    {
        PythonBraceSyntax.IsValid(text).Should().Be(expected);
    }
}
