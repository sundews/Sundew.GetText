// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestApp.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

using global::Avalonia;
using global::Avalonia.Headless;
using global::Avalonia.Themes.Fluent;

/// <summary>
/// The headless application the tests run in, with the Fluent theme so ItemsControl and TextBox have templates.
/// </summary>
public sealed class TestApp : Application
{
    /// <summary>
    /// Builds the application; called by <see cref="HeadlessUnitTestSession.StartNew(System.Type)"/>.
    /// </summary>
    /// <returns>The builder.</returns>
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<TestApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
    }

    /// <inheritdoc/>
    public override void Initialize()
    {
        this.Styles.Add(new FluentTheme());
    }
}
