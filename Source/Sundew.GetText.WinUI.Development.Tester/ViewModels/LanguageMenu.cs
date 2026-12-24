// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LanguageMenu.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.ViewModels;

using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

/// <summary>
/// The view model of a language menu in the WinUI form that the README shows.
/// </summary>
public sealed class LanguageMenu : INotifyPropertyChanged
{
    private readonly LocalizationManager manager = LocalizationManager.Default;

    public LanguageMenu()
    {
        var dispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
        this.manager.PropertyChanged += (_, _) => dispatcherQueue.TryEnqueue(() =>
        {
            this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(this.Languages)));
            this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(this.Selected)));
        });
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public List<CultureInfo> Languages => this.manager.AvailableCultures.ToList();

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
            if (value != null && !value.Equals(this.Selected))
            {
                this.manager.Culture = value;
            }
        }
    }
}
