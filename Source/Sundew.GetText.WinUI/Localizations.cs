// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Localizations.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Documents;
using Sundew.GetText.Internal;

/// <summary>
/// The values the translations of an element use: attached properties, so they take <c>{x:Bind}</c> and
/// <c>{Binding}</c>, and a change of any of them refreshes the element's translations.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="ValueProperty"/> is what <c>{sgt:Localize}</c> translates when it has no <c>Text</c>, such as an enum; with a <c>Text</c>
/// such as <c>'Status: {0}'</c>, it is <c>{0}</c>. With a <c>Converter</c> on the extension, the converter's result is translated. A live
/// text (<see cref="ILocalized"/>) as the Value, as the converter's result or as an argument is shown as its <see cref="ILocalized.Text"/>,
/// never looked up, and followed, so the element changes when the live text does.
/// </para>
/// <para>
/// <see cref="Argument0Property"/> to <see cref="Argument9Property"/> are the format arguments. In a named text such as
/// <c>'{Done} of {Total} files'</c>, the Sundew.GetText.WinUI generator names each from the last segment of its binding path
/// (<c>{x:Bind ViewModel.Done}</c> is <c>Done</c>), per XAML file. Where no name can be derived, or for XAML the generator does not see,
/// the element form <see cref="ArgumentsProperty"/> names them explicitly:
/// <c>&lt;sgt:Localizations.Arguments&gt;&lt;sgt:Arg Placeholder="Done" Value="{x:Bind ViewModel.Done, Mode=OneWay}"/&gt;&lt;/sgt:Localizations.Arguments&gt;</c>.
/// In a numbered text such as <c>'Signed in as {0}'</c>, ArgumentN is <c>{N}</c>.
/// </para>
/// <para><see cref="CountProperty"/> is the count of <c>{sgt:Plural}</c>, unless it names an argument with <c>Count=</c>.</para>
/// </remarks>
public static class Localizations
{
    /// <summary>
    /// Identifies the Value attached property: the value to translate, such as an enum, or <c>{0}</c> of a text; a live text is shown as its
    /// text and followed.
    /// </summary>
    public static readonly DependencyProperty ValueProperty = RegisterValue("Value");

    /// <summary>Identifies the Argument0 attached property.</summary>
    public static readonly DependencyProperty Argument0Property = RegisterValue("Argument0");

    /// <summary>Identifies the Argument1 attached property.</summary>
    public static readonly DependencyProperty Argument1Property = RegisterValue("Argument1");

    /// <summary>Identifies the Argument2 attached property.</summary>
    public static readonly DependencyProperty Argument2Property = RegisterValue("Argument2");

    /// <summary>Identifies the Argument3 attached property.</summary>
    public static readonly DependencyProperty Argument3Property = RegisterValue("Argument3");

    /// <summary>Identifies the Argument4 attached property.</summary>
    public static readonly DependencyProperty Argument4Property = RegisterValue("Argument4");

    /// <summary>Identifies the Argument5 attached property.</summary>
    public static readonly DependencyProperty Argument5Property = RegisterValue("Argument5");

    /// <summary>Identifies the Argument6 attached property.</summary>
    public static readonly DependencyProperty Argument6Property = RegisterValue("Argument6");

    /// <summary>Identifies the Argument7 attached property.</summary>
    public static readonly DependencyProperty Argument7Property = RegisterValue("Argument7");

    /// <summary>Identifies the Argument8 attached property.</summary>
    public static readonly DependencyProperty Argument8Property = RegisterValue("Argument8");

    /// <summary>Identifies the Argument9 attached property.</summary>
    public static readonly DependencyProperty Argument9Property = RegisterValue("Argument9");

    /// <summary>Identifies the Count attached property: the count of a plural.</summary>
    public static readonly DependencyProperty CountProperty = RegisterValue("Count");

    /// <summary>Identifies the Arguments attached property: the element form of named arguments.</summary>
    public static readonly DependencyProperty ArgumentsProperty = DependencyProperty.RegisterAttached(
        "Arguments",
        typeof(ArgCollection),
        typeof(Localizations),
        new PropertyMetadata(null, OnArgumentsChanged));

    /// <summary>The translations of an element, held by the element (a managed list, so the element and its translations are collected together).</summary>
    internal static readonly DependencyProperty TargetsProperty = DependencyProperty.RegisterAttached(
        "Targets",
        typeof(object),
        typeof(Localizations),
        new PropertyMetadata(null));

    private static readonly DependencyProperty[] ArgumentProperties =
    {
        Argument0Property, Argument1Property, Argument2Property, Argument3Property, Argument4Property,
        Argument5Property, Argument6Property, Argument7Property, Argument8Property, Argument9Property,
    };

    /// <summary>Gets the value to translate.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    public static object? GetValue(DependencyObject element) => Get(element, ValueProperty);

    /// <summary>Sets the value to translate.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetValue(DependencyObject element, object? value) => Set(element, ValueProperty, value);

    /// <summary>Gets Argument0.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    public static object? GetArgument0(DependencyObject element) => Get(element, Argument0Property);

    /// <summary>Sets Argument0.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetArgument0(DependencyObject element, object? value) => Set(element, Argument0Property, value);

    /// <summary>Gets Argument1.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    public static object? GetArgument1(DependencyObject element) => Get(element, Argument1Property);

    /// <summary>Sets Argument1.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetArgument1(DependencyObject element, object? value) => Set(element, Argument1Property, value);

    /// <summary>Gets Argument2.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    public static object? GetArgument2(DependencyObject element) => Get(element, Argument2Property);

    /// <summary>Sets Argument2.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetArgument2(DependencyObject element, object? value) => Set(element, Argument2Property, value);

    /// <summary>Gets Argument3.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    public static object? GetArgument3(DependencyObject element) => Get(element, Argument3Property);

    /// <summary>Sets Argument3.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetArgument3(DependencyObject element, object? value) => Set(element, Argument3Property, value);

    /// <summary>Gets Argument4.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    public static object? GetArgument4(DependencyObject element) => Get(element, Argument4Property);

    /// <summary>Sets Argument4.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetArgument4(DependencyObject element, object? value) => Set(element, Argument4Property, value);

    /// <summary>Gets Argument5.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    public static object? GetArgument5(DependencyObject element) => Get(element, Argument5Property);

    /// <summary>Sets Argument5.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetArgument5(DependencyObject element, object? value) => Set(element, Argument5Property, value);

    /// <summary>Gets Argument6.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    public static object? GetArgument6(DependencyObject element) => Get(element, Argument6Property);

    /// <summary>Sets Argument6.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetArgument6(DependencyObject element, object? value) => Set(element, Argument6Property, value);

    /// <summary>Gets Argument7.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    public static object? GetArgument7(DependencyObject element) => Get(element, Argument7Property);

    /// <summary>Sets Argument7.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetArgument7(DependencyObject element, object? value) => Set(element, Argument7Property, value);

    /// <summary>Gets Argument8.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    public static object? GetArgument8(DependencyObject element) => Get(element, Argument8Property);

    /// <summary>Sets Argument8.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetArgument8(DependencyObject element, object? value) => Set(element, Argument8Property, value);

    /// <summary>Gets Argument9.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    public static object? GetArgument9(DependencyObject element) => Get(element, Argument9Property);

    /// <summary>Sets Argument9.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetArgument9(DependencyObject element, object? value) => Set(element, Argument9Property, value);

    /// <summary>Gets the count of a plural.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    public static object? GetCount(DependencyObject element) => Get(element, CountProperty);

    /// <summary>Sets the count of a plural.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetCount(DependencyObject element, object? value) => Set(element, CountProperty, value);

    /// <summary>
    /// Gets the element form arguments, created on first use: the XAML parser calls this for the property element and adds the
    /// <see cref="Arg"/> children.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The arguments.</returns>
    public static ArgCollection GetArguments(DependencyObject element)
    {
        if (element is null)
        {
            throw new ArgumentNullException(nameof(element));
        }

        if (element.GetValue(ArgumentsProperty) is not ArgCollection arguments)
        {
            arguments = new ArgCollection();
            element.SetValue(ArgumentsProperty, arguments);
        }

        return arguments;
    }

    /// <summary>Sets the element form arguments.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The arguments.</param>
    public static void SetArguments(DependencyObject element, ArgCollection value) => Set(element, ArgumentsProperty, value);

    /// <summary>
    /// Reads the values the translations of an element use.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The values.</returns>
    internal static ArgumentInput ReadInput(DependencyObject element)
    {
        var arguments = new object?[ArgumentInput.ArgumentCount];
        for (var index = 0; index < arguments.Length; index++)
        {
            arguments[index] = element.GetValue(ArgumentProperties[index]);
        }

        var named = Array.Empty<KeyValuePair<string, object?>>() as IReadOnlyList<KeyValuePair<string, object?>>;
        if (element.GetValue(ArgumentsProperty) is ArgCollection collection && collection.Count > 0)
        {
            var list = new List<KeyValuePair<string, object?>>(collection.Count);
            foreach (var item in collection)
            {
                if (item is Arg arg && !string.IsNullOrWhiteSpace(arg.Placeholder))
                {
                    list.Add(new KeyValuePair<string, object?>(arg.Placeholder!.Trim(), arg.Value));
                }
            }

            named = list;
        }

        return new ArgumentInput(
            element.GetValue(ValueProperty),
            IsSet(element, ValueProperty),
            arguments,
            element.GetValue(CountProperty),
            IsSet(element, CountProperty),
            named,
            GetElementName(element));
    }

    private static string? GetElementName(DependencyObject element)
    {
        var name = element switch
        {
            FrameworkElement frameworkElement => frameworkElement.Name,
            TextElement textElement => textElement.Name,
            _ => null,
        };
        return string.IsNullOrEmpty(name) ? null : name;
    }

    private static bool IsSet(DependencyObject element, DependencyProperty property)
    {
        return !ReferenceEquals(element.ReadLocalValue(property), DependencyProperty.UnsetValue) || element.GetValue(property) != null;
    }

    private static object? Get(DependencyObject element, DependencyProperty property)
    {
        return (element ?? throw new ArgumentNullException(nameof(element))).GetValue(property);
    }

    private static void Set(DependencyObject element, DependencyProperty property, object? value)
    {
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(property, value);
    }

    private static DependencyProperty RegisterValue(string name)
    {
        return DependencyProperty.RegisterAttached(name, typeof(object), typeof(Localizations), new PropertyMetadata(null, OnValueChanged));
    }

    private static void OnValueChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        LocalizationTargets.Refresh(element);
    }

    private static void OnArgumentsChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is ArgCollection replaced && !ReferenceEquals(replaced, e.NewValue))
        {
            replaced.SetOwner(null);
        }

        if (e.NewValue is ArgCollection arguments)
        {
            arguments.SetOwner(element);
        }

        LocalizationTargets.Refresh(element);
    }
}
