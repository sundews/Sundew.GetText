// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlArgumentPlan.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Collections.Generic;

/// <summary>
/// The arguments, Value and Count of one usage: which are bindings (children of the MultiBinding) and which are constants, and the name of
/// each argument.
/// </summary>
/// <typeparam name="TBinding">The platform's binding type.</typeparam>
internal sealed class XamlArgumentPlan<TBinding>
    where TBinding : class
{
    private readonly bool hasArguments;
    private readonly bool hasValue;

    /// <summary>
    /// Initializes a new instance of the <see cref="XamlArgumentPlan{TBinding}"/> class.
    /// </summary>
    /// <param name="children">The bound values, the children of the MultiBinding after the language signal.</param>
    /// <param name="layout">Where each value comes from.</param>
    /// <param name="entry">The argument names.</param>
    /// <param name="countName">The name of the argument a plural is counted by (<c>Count=Total</c>), or <see langword="null"/>.</param>
    /// <param name="hasArguments">Whether any argument is set.</param>
    /// <param name="hasValue">Whether Value is set.</param>
    public XamlArgumentPlan(IReadOnlyList<TBinding> children, XamlArgumentLayout layout, ArgumentNameEntry entry, string? countName, bool hasArguments, bool hasValue)
    {
        this.Children = children;
        this.Layout = layout;
        this.Entry = entry;
        this.CountName = countName;
        this.hasArguments = hasArguments;
        this.hasValue = hasValue;
    }

    /// <summary>
    /// Gets the bound values, the children of the MultiBinding after the language signal.
    /// </summary>
    public IReadOnlyList<TBinding> Children { get; }

    /// <summary>
    /// Gets where each value comes from.
    /// </summary>
    public XamlArgumentLayout Layout { get; }

    /// <summary>
    /// Gets the argument names.
    /// </summary>
    public ArgumentNameEntry Entry { get; }

    /// <summary>
    /// Gets the name of the argument a plural is counted by (<c>Count=Total</c>), or <see langword="null"/>.
    /// </summary>
    public string? CountName { get; }

    /// <summary>
    /// Determines whether a usage is a plain text: no arguments, no value, no holes and not a plural, which binds to a live text.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns><see langword="true"/> for a plain text.</returns>
    public bool IsPlain(LocalizationRequest request)
    {
        return !request.IsPlural && !this.hasArguments && !this.hasValue && LocalizationManager.GetArgumentNames(request.Text, null).Count == 0;
    }

    /// <summary>
    /// Determines whether a usage may show a live text, which its element then follows (WPF and Avalonia add the element and its signal
    /// as children of the MultiBinding).
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns><see langword="true"/> when the usage may show a live text.</returns>
    public bool MayShowLiveText(LocalizationRequest request)
    {
        return this.Layout.MayShowLiveText(request.Conversion != null);
    }
}
