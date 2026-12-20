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
/// each argument (named placeholders, rule 3).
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
    /// Gets a value indicating whether any value is bound.
    /// </summary>
    public bool HasBindings => this.Children.Count != 0;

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
    /// Creates the input of a translation with the constants, and without the bound values.
    /// </summary>
    /// <returns>The input.</returns>
    public ArgumentInput CreateConstantInput()
    {
        return this.Layout.CreateInput(static _ => null);
    }

    /// <summary>
    /// Translates once, with the constants and without the bound values.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="manager">The manager.</param>
    /// <returns>The translation.</returns>
    public string TranslateOnce(LocalizationRequest request, LocalizationManager manager)
    {
        return request.Translate(manager, this.CreateConstantInput(), this.Entry);
    }
}
