// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WpfArgumentPlanBuilder.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Windows;
using System.Windows.Data;

/// <summary>
/// Reads the values of a WPF usage: constants arrive as <see cref="ConstantBinding"/> (the properties are typed BindingBase), sgt:Arg as
/// a MultiBinding marked by <see cref="ArgumentNameConverter"/>, and <c>Count=Total</c> as a constant <see cref="CountName"/>.
/// </summary>
internal sealed class WpfArgumentPlanBuilder : XamlArgumentPlanBuilder<BindingBase>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WpfArgumentPlanBuilder"/> class.
    /// </summary>
    /// <param name="usage">The usage.</param>
    public WpfArgumentPlanBuilder(ExtensionUsage usage)
        : base(usage)
    {
    }

    /// <inheritdoc/>
    protected override XamlValueSource Read(object? value, out string? name)
    {
        name = null;
        switch (value)
        {
            case ConstantBinding constant:
                return XamlValueSource.Constant(constant.Value);
            case MultiBinding { Converter: ArgumentNameConverter marker } multiBinding:
                name = marker.Name;
                return multiBinding.Bindings.Count == 0 ? XamlValueSource.Constant(marker.Constant) : this.Read(multiBinding.Bindings[0], out _);
            case TemplateBindingExpression expression:
                return this.Read(expression.TemplateBindingExtension, out name);
            case TemplateBindingExtension templateBinding:
                name = templateBinding.Property?.Name;
                return this.AddChild(new Binding
                {
                    RelativeSource = RelativeSource.TemplatedParent,
                    Path = new PropertyPath(templateBinding.Property),
                    Converter = templateBinding.Converter,
                    ConverterParameter = templateBinding.ConverterParameter,
                    Mode = BindingMode.OneWay,
                });
            case BindingBase binding:
                if (binding is Binding plain && !WpfLocalization.IsLocalizationBinding(binding))
                {
                    name = BindingPathName.Derive(plain.Path?.Path, out _);
                }

                return this.AddChild(binding);
            default:
                return XamlValueSource.Constant(value);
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
}
