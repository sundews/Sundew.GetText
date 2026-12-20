// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationIsolation.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests;

using System;
using System.Collections.Concurrent;
using System.Globalization;
using TUnit.Core;

/// <summary>
/// Gives every test its own <see cref="LocalizationManager"/>, so tests that switch <see cref="LocalizationManager.Current"/> run in parallel
/// (the plan's "Parallel tests"). Tests never write <see cref="LocalizationManager.Default"/>.
/// </summary>
public static class LocalizationIsolation
{
    private static readonly ConcurrentDictionary<TestContext, IDisposable> Scopes = new();

    /// <summary>
    /// Opens a scope with a new English manager for the test.
    /// </summary>
    /// <param name="context">The test context.</param>
    [BeforeEvery(Test)]
    public static void Isolate(TestContext context)
    {
        Scopes[context] = new LocalizationManager(CultureInfo.GetCultureInfo("en")).Use();

        // Required: without it the scope set in the hook does not reach the test body.
        context.AddAsyncLocalValues();
    }

    /// <summary>
    /// Closes the scope of the test.
    /// </summary>
    /// <param name="context">The test context.</param>
    [AfterEvery(Test)]
    public static void Restore(TestContext context)
    {
        if (Scopes.TryRemove(context, out var scope))
        {
            scope.Dispose();
        }
    }
}
