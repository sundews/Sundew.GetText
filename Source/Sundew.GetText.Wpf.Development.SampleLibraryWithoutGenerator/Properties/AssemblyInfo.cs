// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AssemblyInfo.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

using System.Windows;
using Sundew.GetText;

// The domain differs from the assembly name, so the URI fallback must map the assembly to its registered domain (D4, D5).
[assembly: LocalizationDomain("Sundew.GetText.Wpf.Raw")]

// RawCard's template is in Themes/Generic.xaml.
[assembly: ThemeInfo(ResourceDictionaryLocation.None, ResourceDictionaryLocation.SourceAssembly)]
