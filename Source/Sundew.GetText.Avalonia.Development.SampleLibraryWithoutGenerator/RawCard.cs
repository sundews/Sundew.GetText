// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RawCard.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.SampleLibraryWithoutGenerator;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;

/// <summary>
/// A templated control whose default ControlTheme (Themes/RawResources.axaml) uses {sgt:Localize} in its template: the domain comes from
/// the URI of that file (D5).
/// </summary>
public class RawCard : TemplatedControl
{
    private TextBlock? footer;

    /// <summary>
    /// Gets the footer text of the applied template.
    /// </summary>
    public string? FooterText => this.footer?.Text;

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        this.footer = e.NameScope.Find<TextBlock>("PART_Footer");
    }
}
