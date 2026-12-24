// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LanguageMenu.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Infrastructure;

using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

/// <summary>
/// The view model of a language menu, as the README shows it.
/// </summary>
public sealed class LanguageMenu : INotifyPropertyChanged
{
    private readonly LocalizationManager manager = LocalizationManager.Default;

    /// <summary>
    /// Initializes a new instance of the <see cref="LanguageMenu"/> class.
    /// </summary>
    public LanguageMenu()
    {
        this.manager.PropertyChanged += (_, _) =>
        {
            this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(this.Languages)));
            this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(this.Selected)));
        };
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Gets the languages to choose from.
    /// </summary>
    public IReadOnlyList<CultureInfo> Languages => this.manager.AvailableCultures;

    /// <summary>
    /// Gets or sets the language in the list that matches the culture best: da for da-DK when there is no da-DK.
    /// </summary>
    public CultureInfo? Selected
    {
        get
        {
            var culture = this.manager.Culture;
            while (culture.Name.Length != 0 && !this.Languages.Contains(culture))
            {
                culture = culture.Parent;
            }

            return culture.Name.Length != 0 ? culture : null;
        }

        set
        {
            // The menu sets null when the language disappears from the list.
            if (value != null && !value.Equals(this.Selected))
            {
                this.manager.Culture = value;
            }
        }
    }
}
