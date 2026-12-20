// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TargetProperty.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using Microsoft.UI.Xaml;

/// <summary>
/// How a translation is written to its target: a dependency property (SetValue), or for a property that is not one, such as Run.Text
/// (decision 19), a generated setter.
/// </summary>
internal sealed class TargetProperty
{
    private readonly Func<DependencyProperty>? getProperty;
    private readonly Action<DependencyObject, object?>? setter;
    private DependencyProperty? property;

    /// <summary>
    /// Initializes a new instance of the <see cref="TargetProperty"/> class for a dependency property, read lazily because module
    /// initializers register it before WinUI starts.
    /// </summary>
    /// <param name="getProperty">Gets the dependency property.</param>
    /// <param name="name">The property's name, for diagnostics.</param>
    public TargetProperty(Func<DependencyProperty> getProperty, string name)
    {
        this.getProperty = getProperty;
        this.Name = name;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="TargetProperty"/> class for a property that is not a dependency property.
    /// </summary>
    /// <param name="setter">Sets the property.</param>
    /// <param name="name">The property's name, for diagnostics.</param>
    public TargetProperty(Action<DependencyObject, object?> setter, string name)
    {
        this.setter = setter;
        this.Name = name;
    }

    /// <summary>Gets the property's name, for diagnostics.</summary>
    public string Name { get; }

    /// <summary>Gets the dependency property, or <see langword="null"/> for a setter.</summary>
    public DependencyProperty? DependencyProperty => this.getProperty is null ? null : this.property ??= this.getProperty();

    /// <summary>
    /// Creates a target property for a dependency property in hand.
    /// </summary>
    /// <param name="property">The dependency property.</param>
    /// <param name="name">The property's name, for diagnostics.</param>
    /// <returns>The target property.</returns>
    public static TargetProperty For(DependencyProperty property, string name)
    {
        return new TargetProperty(() => property, name);
    }

    /// <summary>
    /// Writes a value.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="value">The value.</param>
    public void Set(DependencyObject target, object? value)
    {
        var dependencyProperty = this.DependencyProperty;
        if (dependencyProperty != null)
        {
            target.SetValue(dependencyProperty, value);
        }
        else
        {
            this.setter!(target, value);
        }
    }
}
