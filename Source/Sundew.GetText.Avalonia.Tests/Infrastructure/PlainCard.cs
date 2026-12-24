// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PlainCard.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

using global::Avalonia;
using global::Avalonia.Controls;

/// <summary>
/// A control with a property of each kind: a plain one, a styled one and a direct one.
/// </summary>
public sealed class PlainCard : Border
{
    public static readonly StyledProperty<string?> HeaderProperty = AvaloniaProperty.Register<PlainCard, string?>(nameof(Header));

    public static readonly DirectProperty<PlainCard, string?> NoteProperty =
        AvaloniaProperty.RegisterDirect<PlainCard, string?>(nameof(Note), static x => x.Note, static (x, value) => x.Note = value);

    private string? note;

    public string? Header
    {
        get => this.GetValue(HeaderProperty);
        set => this.SetValue(HeaderProperty, value);
    }

    public string? Note
    {
        get => this.note;
        set => this.SetAndRaise(NoteProperty, ref this.note, value);
    }

    public string? Caption { get; set; }
}
