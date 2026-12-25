// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AssemblyInfo.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

using System;
using System.Runtime.CompilerServices;
using Avalonia.Metadata;

[assembly: CLSCompliant(false)]
[assembly: XmlnsDefinition("http://sundew.dev/gettext", "Sundew.GetText")]
[assembly: XmlnsPrefix("http://sundew.dev/gettext", "sgt")]
[assembly: InternalsVisibleTo("Sundew.GetText.Avalonia.Tests")]

// The Avalonia tester checks that removed controls and their translations are collected.
[assembly: InternalsVisibleTo("Sundew.GetText.Avalonia.Development.Tester")]
