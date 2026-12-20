// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NameRoot.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Model;

using Sundew.GetText.Generator.Model;

/// <summary>
/// A XAML file with argument names: how the run time recognises it, and its entries.
/// </summary>
/// <param name="Uri">The ms-appx URI, or <see langword="null"/>.</param>
/// <param name="AlternateUris">Other URIs WinUI reports for the file.</param>
/// <param name="XClass">The x:Class, or <see langword="null"/>.</param>
/// <param name="IsApplication">Whether the file is App.xaml.</param>
/// <param name="Fingerprint">The C# expressions of the keys of a theme dictionary loaded without Source; empty for none.</param>
/// <param name="File">The file's path in the project, which tells files apart that have neither a URI nor an x:Class.</param>
/// <param name="Entries">The entries.</param>
internal sealed record NameRoot(string? Uri, EquatableArray<string> AlternateUris, string? XClass, bool IsApplication, EquatableArray<string> Fingerprint, string File, EquatableArray<NameEntry> Entries);
