// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NameEntry.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Model;

using Sundew.GetText.Generator.Model;

/// <summary>
/// The argument names of a text in a XAML file (route 1).
/// </summary>
/// <param name="Context">The context, or <see langword="null"/>.</param>
/// <param name="Text">The msgid.</param>
/// <param name="PluralText">The msgid_plural, or <see langword="null"/>.</param>
/// <param name="ElementName">The x:Name the entry is for, or <see langword="null"/> for the file's default.</param>
/// <param name="Names">The name of each Localizations.ArgumentN by N; empty where ArgumentN has no name.</param>
/// <param name="CountName">The name derived for Localizations.Count, or <see langword="null"/>.</param>
/// <param name="Origin">The usages, for the comment in the generated code.</param>
internal sealed record NameEntry(string? Context, string Text, string? PluralText, string? ElementName, EquatableArray<string> Names, string? CountName, string Origin);
