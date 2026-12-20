// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AssemblyInfo.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

using System;
using System.Runtime.CompilerServices;

[assembly: CLSCompliant(false)]

// The WinUI tester checks that removed elements and their translation targets are collected (spec 9.2, G1).
[assembly: InternalsVisibleTo("Sundew.GetText.WinUI.Development.Tester")]
