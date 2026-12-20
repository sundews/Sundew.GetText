// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AssemblyInfo.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

using TUnit.Core;

// The command tests change the working files of temporary folders and the cross-check uses the shared LocalizationManager
// registrations; the tests run one at a time, as the old extractor's tests did.
[assembly: NotInParallel]
