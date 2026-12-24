// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RepeatedListOptionsTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.CommandLine;

using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using TUnit.Core;

/// <summary>
/// A list option given twice keeps every value (Sundew.CommandLine 10.0.20 keeps only the last list): sgx merges them before parsing.
/// </summary>
public class RepeatedListOptionsTest
{
    [Test]
    [Arguments("update --po a.po --check --po b.po c.po", "update --po a.po b.po c.po --check")]
    [Arguments("export --language da --po a.po --language de -v", "export --language da de --po a.po -v")]
    [Arguments("stats --project A --project B --check", "stats --project A B --check")]
    [Arguments("x --project A --project B", "x --project A B")]
    [Arguments("extract --alias Tr=L --project A --alias Trc=LC", "extract --alias Tr=L Trc=LC --project A")]
    [Arguments("extract --alias Tr=L App.csproj", "extract App.csproj --alias Tr=L")]
    [Arguments("extract --project A* --alias Tr=L Trc=LC App.csproj Lib.csproj -v", "extract App.csproj Lib.csproj --project A* --alias Tr=L Trc=LC -v")]
    [Arguments("extract App.csproj --alias Tr=L", "extract App.csproj --alias Tr=L")]
    [Arguments("add --input App.slnx da pt-BR", "add da pt-BR --input App.slnx")]
    [Arguments("add da --input src Lib/Lib.csproj de --input . -v", "add de da --input src Lib/Lib.csproj . -v")]
    [Arguments("a da --project A* B* --dry-run --project C", "a da --project A* B* C --dry-run")]
    [Arguments("update --po a.po", "update --po a.po")]
    [Arguments("import --po a.po --po b.po", "import --po a.po --po b.po")]
    [Arguments("update --pot a.pot --pot b.pot", "update --pot a.pot --pot b.pot")]
    public void Merge_When_ArgumentsAreGiven_Then_EachListOptionHoldsAllItsValuesOnce(string arguments, string expected)
    {
        string.Join(" ", RepeatedListOptions.Merge(arguments.Split(' '))).Should().Be(expected);
    }
}
