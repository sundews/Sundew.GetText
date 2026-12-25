// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LanguageCommands.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;

/// <summary>
/// The view model of a language menu whose command waits for the change and then saves the setting.
/// </summary>
public sealed class LanguageCommands
{
    /// <summary>
    /// Gets what happened, in order, with the managed thread id it happened on.
    /// </summary>
    public List<(string Entry, int ThreadId)> Log { get; } = new();

    /// <summary>
    /// Gets the last run of the command.
    /// </summary>
    public Task LastRun { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Gets this menu, as the property of a window's view model.
    /// </summary>
    public LanguageCommands Menu => this;

    /// <summary>
    /// Changes the language and saves it when it is still the current one; the menu binds a command to this method.
    /// </summary>
    /// <param name="name">The culture name.</param>
    /// <returns>A task.</returns>
    public Task SwitchLanguageAsync(string name)
    {
        return this.LastRun = this.SwitchAsync(name);
    }

    /// <summary>
    /// Changes the language in a method that is not async, so that the caller gets the UI culture that <see cref="LocalizationManager.SynchronizeUICulture"/> sets.
    /// </summary>
    /// <param name="name">The culture name.</param>
    /// <returns>A task.</returns>
    public Task SwitchUICultureAsync(string name)
    {
        var culture = CultureInfo.GetCultureInfo(name);
        return this.LastRun = this.SaveAsync(culture, LocalizationManager.Default.SetCultureAsync(culture));
    }

    /// <summary>
    /// Adds an entry with the current thread.
    /// </summary>
    /// <param name="entry">The entry.</param>
    public void Record(string entry)
    {
        this.Log.Add((entry, Environment.CurrentManagedThreadId));
    }

    private async Task SwitchAsync(string name)
    {
        var culture = CultureInfo.GetCultureInfo(name);
        await this.SaveAsync(culture, LocalizationManager.Default.SetCultureAsync(culture));
    }

    private async Task SaveAsync(CultureInfo culture, Task change)
    {
        await change;

        // The command of an earlier choice may end after that of a later one.
        if (culture.Equals(LocalizationManager.Default.Culture))
        {
            this.Record("saved " + culture.Name);
        }
    }
}
