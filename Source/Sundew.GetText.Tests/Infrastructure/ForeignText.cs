// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ForeignText.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Infrastructure;

using System;
using System.ComponentModel;

/// <summary>
/// A live text as an application may write its own: a class that implements <see cref="ILocalized"/> and does not override
/// <see cref="object.ToString"/>.
/// </summary>
public sealed class ForeignText : ILocalized
{
    private readonly Func<string> getText;

    /// <summary>
    /// Initializes a new instance of the <see cref="ForeignText"/> class.
    /// </summary>
    /// <param name="manager">The manager.</param>
    /// <param name="getText">Gets the text.</param>
    public ForeignText(LocalizationManager manager, Func<string> getText)
    {
        this.Manager = manager;
        this.getText = getText;
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc/>
    public LocalizationManager Manager { get; }

    /// <inheritdoc/>
    public string Text => this.getText();

    /// <summary>
    /// Gets the number of handlers on the event.
    /// </summary>
    public int HandlerCount => this.PropertyChanged?.GetInvocationList().Length ?? 0;

    /// <summary>
    /// Raises the event.
    /// </summary>
    /// <param name="propertyName">The name of the property.</param>
    public void Raise(string? propertyName = nameof(ILocalized.Text))
    {
        this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <inheritdoc/>
    public IDisposable Subscribe(IObserver<string> observer)
    {
        throw new NotSupportedException();
    }
}
