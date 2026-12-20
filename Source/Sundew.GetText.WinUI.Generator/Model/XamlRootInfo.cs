// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlRootInfo.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Model;

using Sundew.GetText.Generator.Model;

/// <summary>
/// The root of a XAML file, as the run time identifies it.
/// </summary>
/// <param name="XClass">The x:Class, or <see langword="null"/>.</param>
/// <param name="IsApplication">Whether the root is an Application.</param>
/// <param name="IsDictionary">Whether the root is a ResourceDictionary.</param>
/// <param name="Keys">The x:Key and x:Name strings of the dictionary's entries.</param>
/// <param name="StyleTargetTypes">The TargetType of each implicit style of the dictionary.</param>
/// <param name="IsFingerprintComplete">Whether every entry of the dictionary has a literal key, name or implicit style type, so its count is known.</param>
internal sealed record XamlRootInfo(string? XClass, bool IsApplication, bool IsDictionary, EquatableArray<string> Keys, EquatableArray<XamlTypeName> StyleTargetTypes, bool IsFingerprintComplete);
