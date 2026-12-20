// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SetterRedirect.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using Microsoft.UI.Xaml;

/// <summary>
/// The value of a Style Setter whose property {sgt:Localize} redirected to a slot (decision 20): what the slot's callback needs to keep the
/// original property of each styled element live.
/// </summary>
internal sealed class SetterRedirect
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SetterRedirect"/> class.
    /// </summary>
    /// <param name="property">The property the Setter set before it was redirected.</param>
    /// <param name="propertyName">The property's name, for diagnostics.</param>
    /// <param name="request">What to translate.</param>
    /// <param name="manager">The manager.</param>
    public SetterRedirect(DependencyProperty property, string propertyName, LocalizationRequest request, LocalizationManager manager)
    {
        this.Property = property;
        this.PropertyName = propertyName;
        this.Request = request;
        this.Manager = manager;
    }

    /// <summary>Gets the property the Setter set before it was redirected.</summary>
    public DependencyProperty Property { get; }

    /// <summary>Gets the property's name.</summary>
    public string PropertyName { get; }

    /// <summary>Gets the translation.</summary>
    public LocalizationRequest Request { get; }

    /// <summary>Gets the manager.</summary>
    public LocalizationManager Manager { get; }

    /// <summary>
    /// Returns the translation without an element, which is what shows if WinUI ever displays the value itself.
    /// </summary>
    /// <returns>The translation.</returns>
    public override string ToString()
    {
        return this.Request.Translate(this.Manager, ArgumentInput.Empty, null);
    }
}
