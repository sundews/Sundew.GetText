// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WpfArgumentPlanBuilder.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Data;

/// <summary>
/// Reads the values of a WPF usage: constants arrive as <see cref="ConstantBinding"/> (the properties are typed BindingBase), sgt:Arg as
/// a MultiBinding marked by <see cref="ArgumentNameConverter"/>, <c>Count=Total</c> as a constant <see cref="CountName"/>, and a nested
/// translation as the binding it provides: to its live text, or a MultiBinding with a <see cref="LocalizationConverter"/>.
/// </summary>
internal sealed class WpfArgumentPlanBuilder : XamlArgumentPlanBuilder<BindingBase>
{
    private const string ResourceExpressionTypeName = "System.Windows.ResourceReferenceExpression";
    private Dictionary<int, LocalizationConverter>? nested;
    private int childCount;

    /// <summary>
    /// Initializes a new instance of the <see cref="WpfArgumentPlanBuilder"/> class.
    /// </summary>
    /// <param name="usage">The usage.</param>
    public WpfArgumentPlanBuilder(ExtensionUsage usage)
        : base(usage)
    {
    }

    /// <summary>
    /// Gets the nested translations that are MultiBindings, by the index of their first child in the converter's values, or
    /// <see langword="null"/> when there are none.
    /// </summary>
    public IReadOnlyDictionary<int, LocalizationConverter>? Nested => this.nested;

    /// <summary>
    /// Gets a value indicating whether the usage, or a translation nested in it, has a bound value.
    /// </summary>
    public bool HasBoundValues { get; private set; }

    /// <inheritdoc/>
    protected override XamlValueSource Read(object? value, out string? name)
    {
        name = null;
        switch (value)
        {
            case ConstantBinding constant:
                return this.ReadConstant(constant.Value);
            case MultiBinding { Converter: ArgumentNameConverter marker } multiBinding:
                name = marker.Name;
                if (marker.Translation != null)
                {
                    return this.AddNested(marker.Translation, multiBinding.Bindings);
                }

                return multiBinding.Bindings.Count == 0 ? this.ReadConstant(marker.Constant) : this.Read(multiBinding.Bindings[0], out _);
            case MultiBinding { Converter: LocalizationConverter translation } multiBinding:
                return this.AddNested(translation, multiBinding.Bindings);
            case string text when WpfLocalization.GetPositionalBinding(text) is { } positional:
                return this.Read(positional, out name);
            case Binding { Source: ILocalized live, Converter: null, StringFormat: null } filled when WpfLocalization.HasFilledPath(filled) && (this.Usage.Conversion is null || !ReferenceEquals(filled, this.Usage.Value)):
                // The live text itself, which is followed like one written as a constant, also where bound values cannot be used. Not for a
                // Value with a Converter, which gets the string.
                return XamlValueSource.Constant(live);
            case TemplateBindingExpression expression:
                return this.Read(expression.TemplateBindingExtension, out name);
            case TemplateBindingExtension templateBinding:
                name = templateBinding.Property?.Name;
                return this.AddBoundValue(WpfLocalization.CreateTemplatedParentBinding(templateBinding));
            case BindingBase binding:
                WpfLocalization.ThrowIfItCannotBeAChild(binding, this.Usage.ToString());
                if (binding is Binding plain && !WpfLocalization.HasFilledPath(plain))
                {
                    name = BindingPathName.Derive(plain.Path?.Path, out _);
                }

                return this.AddBoundValue(binding);
            default:
                return this.ReadConstant(value);
        }
    }

    /// <inheritdoc/>
    protected override XamlValueSource? ReadCount(object count, out string? countName, out string? boundCountName)
    {
        if (count is ConstantBinding { Value: CountName name })
        {
            countName = name.Name;
            boundCountName = null;
            return null;
        }

        countName = null;
        return this.Read(count, out boundCountName);
    }

    private XamlValueSource ReadConstant(object? value)
    {
        if (value is Expression && value.GetType().FullName == ResourceExpressionTypeName)
        {
            throw new NotSupportedException($"{this.Usage} has a {{DynamicResource}} as an argument, but WPF follows one only on a dependency property. Use {{StaticResource}}, or bind the argument to a property that has the {{DynamicResource}}.");
        }

        return XamlValueSource.Constant(value);
    }

    private XamlValueSource AddBoundValue(BindingBase binding)
    {
        this.HasBoundValues = true;
        this.childCount++;
        return this.AddChild(binding);
    }

    private XamlValueSource AddNested(LocalizationConverter translation, Collection<BindingBase> children)
    {
        // The children follow each other here, in the order the nested converter expects its values in; the first is its language signal.
        this.HasBoundValues |= translation.HasBoundValues;
        (this.nested ??= new Dictionary<int, LocalizationConverter>()).Add(this.childCount + 1, translation);
        this.childCount += children.Count;
        var source = this.AddChild(children[0]);
        for (var index = 1; index < children.Count; index++)
        {
            this.AddChild(children[index]);
        }

        return source;
    }
}
