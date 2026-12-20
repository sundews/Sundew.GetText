// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RequiresGettextAttribute.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Infrastructure;

using System;
using System.Threading.Tasks;
using Sundew.GetText.Extractor.Gettext;
using TUnit.Core;

/// <summary>
/// Skips a test when GNU gettext's tools are not found as sgx finds them, unless <c>SGX_TESTS_REQUIRE_GETTEXT=1</c>, which makes the test
/// run (and fail) on machines that are meant to have them.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class RequiresGettextAttribute : SkipAttribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RequiresGettextAttribute"/> class.
    /// </summary>
    public RequiresGettextAttribute()
        : base("GNU gettext (msgmerge, msgfmt) not found: add Gettext.Tools or install gettext; see sgx's error text")
    {
    }

    /// <summary>
    /// Gets the tools, or <see langword="null"/> when they are not found.
    /// </summary>
    /// <returns>The tools.</returns>
    internal static GettextTools? Locate()
    {
        return GettextLocator.Locate(null, SgxEnvironment.Default, out _);
    }

    /// <inheritdoc/>
    public override Task<bool> ShouldSkip(TestRegisteredContext context)
    {
        if (Environment.GetEnvironmentVariable("SGX_TESTS_REQUIRE_GETTEXT") == "1")
        {
            return Task.FromResult(false);
        }

        return Task.FromResult(Locate() is null);
    }
}
