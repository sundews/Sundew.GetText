// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LibraryCard.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.SampleLibrary;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;

/// <summary>
/// A templated control whose ControlTheme (Themes/LibraryResources.axaml) shows a footer written with {l:Localize}: the library's text (D3),
/// and a <see cref="Title"/> the app sets with {sgt:Localize} (A6).
/// </summary>
public class LibraryCard : TemplatedControl
{
    public static readonly StyledProperty<string?> TitleProperty = AvaloniaProperty.Register<LibraryCard, string?>(nameof(Title));

    private TextBlock? footer;

    public string? Title
    {
        get => this.GetValue(TitleProperty);
        set => this.SetValue(TitleProperty, value);
    }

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
