// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AssemblyInfo.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

using System;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

[assembly: CLSCompliant(false)]
[assembly: XmlnsDefinition("https://github.com/sundews/Sundew.GetText", "Sundew.GetText")]
[assembly: XmlnsPrefix("https://github.com/sundews/Sundew.GetText", "sgt")]
[assembly: InternalsVisibleTo("Sundew.GetText.Wpf.Tests")]

// The WPF tester checks that removed elements and their translations are collected.
[assembly: InternalsVisibleTo("Sundew.GetText.Wpf.Development.Tester")]
