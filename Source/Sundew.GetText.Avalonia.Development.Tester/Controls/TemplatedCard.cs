// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TemplatedCard.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.Controls;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;

/// <summary>
/// A templated control whose ControlTheme (TemplatesView) localizes its parts (T2-T5, N6).
/// </summary>
public class TemplatedCard : TemplatedControl
{
    private INameScope? parts;

    /// <summary>
    /// Gets the text of a part of the applied template.
    /// </summary>
    /// <param name="name">The part's name.</param>
    /// <returns>The text, or <see langword="null"/> when there is no such part.</returns>
    public string? PartText(string name)
    {
        return this.parts?.Find<TextBlock>(name)?.Text;
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        this.parts = e.NameScope;
    }
}
