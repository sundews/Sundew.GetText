// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizableProperties.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using Microsoft.UI.Xaml;
using Sundew.GetText.Internal;

/// <summary>
/// The properties {sgt:Localize} and {sgt:Plural} keep live (decision 18), registered by the module initializers the Sundew.GetText.WinUI
/// generator emits from each project's XAML; not meant to be called by hand.
/// </summary>
/// <remarks>
/// WinUI gives a markup extension only the name and declaring type of its target property, and under NativeAOT neither reflection nor
/// WinUI's XAML metadata finds the dependency property, so the generator emits a table. Its getters are lazy, because module initializers
/// run before WinUI starts. A property no compiled XAML uses is added with <see cref="LocalizablePropertyAttribute"/>.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class LocalizableProperties
{
    private static readonly TypeMemberTable<TargetProperty> Table = new TypeMemberTable<TargetProperty>();
    private static int typedTargetPropertyCount;

    /// <summary>
    /// Gets the number of registered properties.
    /// </summary>
    internal static int Count => Table.Count;

    /// <summary>
    /// Gets the assemblies that registered properties, in registration order.
    /// </summary>
    internal static IReadOnlyList<string> Sources => Table.Sources;

    /// <summary>
    /// Gets the number of ProvideValue calls whose target property arrived as a typed ProvideValueTargetProperty, directly or re-wrapped
    /// from its native pointer, while <see cref="ArgumentNames.IsMeasuring"/> is set; under NativeAOT it arrives untyped unless the
    /// re-wrapping code is kept.
    /// </summary>
    internal static int TypedTargetPropertyCount => Volatile.Read(ref typedTargetPropertyCount);

    /// <summary>
    /// Registers a dependency property.
    /// </summary>
    /// <param name="source">The registering assembly.</param>
    /// <param name="declaringType">The type WinUI reports as the property's declaring type.</param>
    /// <param name="propertyName">The property name.</param>
    /// <param name="getProperty">Gets the dependency property; called after WinUI starts.</param>
    public static void Register(string source, Type declaringType, string propertyName, Func<DependencyProperty> getProperty)
    {
        Table.Add(
            source ?? throw new ArgumentNullException(nameof(source)),
            declaringType ?? throw new ArgumentNullException(nameof(declaringType)),
            propertyName ?? throw new ArgumentNullException(nameof(propertyName)),
            new TargetProperty(getProperty ?? throw new ArgumentNullException(nameof(getProperty)), declaringType.Name + "." + propertyName));
    }

    /// <summary>
    /// Registers a property that is not a dependency property, such as Run.Text (decision 19).
    /// </summary>
    /// <param name="source">The registering assembly.</param>
    /// <param name="declaringType">The type WinUI reports as the property's declaring type.</param>
    /// <param name="propertyName">The property name.</param>
    /// <param name="setter">Sets the property.</param>
    public static void RegisterSetter(string source, Type declaringType, string propertyName, Action<DependencyObject, object?> setter)
    {
        Table.Add(
            source ?? throw new ArgumentNullException(nameof(source)),
            declaringType ?? throw new ArgumentNullException(nameof(declaringType)),
            propertyName ?? throw new ArgumentNullException(nameof(propertyName)),
            new TargetProperty(setter ?? throw new ArgumentNullException(nameof(setter)), declaringType.Name + "." + propertyName));
    }

    /// <summary>
    /// Finds a property on the declaring type or its base types; without a declaring type, on the target's type or its base types.
    /// </summary>
    /// <param name="declaringType">The declaring type, or <see langword="null"/>.</param>
    /// <param name="propertyName">The property name.</param>
    /// <param name="target">The target object.</param>
    /// <returns>The property, or <see langword="null"/>.</returns>
    internal static TargetProperty? Find(Type? declaringType, string propertyName, object target)
    {
        return Table.Find(declaringType, propertyName, target.GetType());
    }

    /// <summary>
    /// Counts a typed target property.
    /// </summary>
    internal static void CountTypedTargetProperty()
    {
        if (!ArgumentNames.IsMeasuring)
        {
            return;
        }

        Interlocked.Increment(ref typedTargetPropertyCount);
    }
}
