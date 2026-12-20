// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AssemblyInfo.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

using Microsoft.UI.Xaml.Controls;
using Sundew.GetText;

// X4: TextBox.Description is set only by XAML that XamlReader loads, which the generator never sees.
[assembly: LocalizableProperty(typeof(TextBox), nameof(TextBox.Description))]
