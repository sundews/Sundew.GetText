// --------------------------------------------------------------------------------------------------------------------
// <copyright file="VersionOptionTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.CommandLine;

using System.Reflection;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// <c>sgx --version</c>.
/// </summary>
public class VersionOptionTest
{
    [Test]
    public async Task Run_When_OnlyVersionIsGiven_Then_TheVersionOfSgxIsPrinted()
    {
        using var folder = new TempFolder();

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "--version");

        result.ExitCode.Should().Be(ExitCodes.Success, result.All);
        result.Error.Should().BeEmpty();
        result.Output.Trim().Should().NotBeEmpty().And.Be(typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion);
    }

    [Test]
    public async Task Run_When_OnlyVersionIsGiven_Then_TheCommitIsPrintedOnce()
    {
        using var folder = new TempFolder();

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "--version");

        // A second commit would follow the first one after a dot: 1.0.0+<short commit>.<full commit>.
        result.Output.Trim().Should().MatchRegex(@"^[^+]+(\+[^+.]+)?$");
    }

    [Test]
    public async Task Run_When_VersionIsGivenToAVerb_Then_ItIsAUsageError()
    {
        using var folder = new TempFolder();

        var result = await SgxRun.WithFakeAsync(folder.Path, NoProcessRunner.Instance, "update", "--version");

        result.ExitCode.Should().Be(ExitCodes.Usage, result.All);
    }
}
