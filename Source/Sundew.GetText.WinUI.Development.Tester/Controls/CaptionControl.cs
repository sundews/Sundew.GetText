// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CaptionControl.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Controls;

using Microsoft.UI.Xaml.Controls;

/// <summary>
/// An app control with a plain CLR property that compiled XAML sets only to a literal, so it is in the XAML metadata but not in the
/// generated table: XamlReader XAML that localizes it is updated through IXamlMetadataProvider (X3).
/// </summary>
public sealed partial class CaptionControl : UserControl
{
    public string Caption { get; set; } = string.Empty;
}
