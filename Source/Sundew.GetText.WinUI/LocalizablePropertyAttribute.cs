// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizablePropertyAttribute.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;

/// <summary>
/// Adds a property to the table of properties {sgt:Localize} and {sgt:Plural} keep live, for XAML the Sundew.GetText.WinUI generator never
/// sees, such as XAML loaded with XamlReader.Load: <c>[assembly: LocalizableProperty(typeof(TextBox), nameof(TextBox.Header))]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class LocalizablePropertyAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizablePropertyAttribute"/> class.
    /// </summary>
    /// <param name="ownerType">The type that declares the property (or the attached property's owner).</param>
    /// <param name="propertyName">The property name.</param>
    public LocalizablePropertyAttribute(Type ownerType, string propertyName)
    {
        this.OwnerType = ownerType;
        this.PropertyName = propertyName;
    }

    /// <summary>
    /// Gets the type that declares the property.
    /// </summary>
    public Type OwnerType { get; }

    /// <summary>
    /// Gets the property name.
    /// </summary>
    public string PropertyName { get; }
}
