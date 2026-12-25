// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PythonFormatTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Formats;

using AwesomeAssertions;
using Sundew.GetText.Shared;
using TUnit.Core;

/// <summary>
/// The test for a format that is written for Python, which the build, the XAML generators and sgx share.
/// </summary>
public class PythonFormatTest
{
    [Test]
    [Arguments(",")]
    [Arguments(",d")]
    [Arguments("_")]
    [Arguments("_d")]
    [Arguments(".2f")]
    [Arguments(".0f")]
    [Arguments(",.0f")]
    [Arguments(",.2f")]
    [Arguments("+.2f")]
    [Arguments("0.2f")]
    [Arguments("08.3e")]
    [Arguments(".1%")]
    [Arguments(",.0%")]
    [Arguments(".3")]
    [Arguments("05d")]
    [Arguments("5")]
    [Arguments("10s")]
    [Arguments("#06x")]
    [Arguments("+d")]
    [Arguments("<")]
    [Arguments("<8")]
    [Arguments(">10.2f")]
    [Arguments("0>5")]
    [Arguments("*^12")]
    [Arguments("%Y")]
    [Arguments("%Y-%m-%d")]
    [Arguments("%H:%M")]
    [Arguments("%d/%m")]
    [Arguments("%H o'clock, %M")]
    [Arguments("%H'h'%Y")]
    public void LooksLikePython_When_AFormatIsPythons_Then_ItDoes(string format)
    {
        PythonFormat.LooksLikePython(format).Should().BeTrue();
    }

    [Test]
    [Arguments("")]
    [Arguments("N2")]
    [Arguments("n0")]
    [Arguments("C")]
    [Arguments("P1")]
    [Arguments("D")]
    [Arguments("D3")]
    [Arguments("X8")]
    [Arguments("x2")]
    [Arguments("E3")]
    [Arguments("d")]
    [Arguments("g")]
    [Arguments("s")]
    [Arguments("%d")]
    [Arguments("%M")]
    [Arguments("0")]
    [Arguments("#")]
    [Arguments("00")]
    [Arguments("0.0")]
    [Arguments("0.00")]
    [Arguments("0.##")]
    [Arguments(".00")]
    [Arguments("#,##0")]
    [Arguments("#,##0.0")]
    [Arguments("#,##0.00")]
    [Arguments("0,0")]
    [Arguments("0,,")]
    [Arguments("0%")]
    [Arguments("0.0%")]
    [Arguments("0.00%")]
    [Arguments("#,##0.0%")]
    [Arguments(".0%")]
    [Arguments("0.0s")]
    [Arguments("0.00g")]
    [Arguments("0d")]
    [Arguments("0x")]
    [Arguments("0f")]
    [Arguments("#,##0.0d")]
    [Arguments("0.0 %")]
    [Arguments("0.0e+0")]
    [Arguments("+0;-0;0")]
    [Arguments("+0.0")]
    [Arguments(">0.0")]
    [Arguments("0.0' of 5'")]
    [Arguments(" d")]
    [Arguments("yyyy-MM-dd")]
    [Arguments("d. MMMM yyyy")]
    [Arguments("dd.MM.yyyy")]
    [Arguments("HH:mm")]
    [Arguments("hh\\:mm")]
    [Arguments("%h'h '%m'm'")]
    [Arguments("%d' days '%h")]
    [Arguments("%h\\:%m")]
    [Arguments("%d\"d \"%h\"h \"%m\"m \"%s\"s\"")]
    [Arguments("MMM d, yyyy")]
    public void LooksLikePython_When_DotNetCanMeanTheFormat_Then_ItDoesNot(string format)
    {
        PythonFormat.LooksLikePython(format).Should().BeFalse();
    }
}
