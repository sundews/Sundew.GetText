// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AvaloniaArgumentPlanBuilder.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Diagnostics;
using System.Globalization;
using Avalonia.Data;

/// <summary>
/// Reads the values of an Avalonia usage: constants arrive as they are written (the properties are typed object), sgt:Arg as an
/// <see cref="ArgExtension"/>, and Count as a text that is an argument name or a number, or as a binding.
/// </summary>
internal sealed class AvaloniaArgumentPlanBuilder : XamlArgumentPlanBuilder<BindingBase>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AvaloniaArgumentPlanBuilder"/> class.
    /// </summary>
    /// <param name="usage">The usage.</param>
    public AvaloniaArgumentPlanBuilder(ExtensionUsage usage)
        : base(usage)
    {
    }

    /// <inheritdoc/>
    protected override XamlValueSource Read(object? value, out string? name)
    {
        name = null;
        switch (value)
        {
            case ArgExtension argument:
                name = string.IsNullOrWhiteSpace(argument.Placeholder) ? null : argument.Placeholder!.Trim();
                return this.Read(argument.Value, out _);
            case TemplateBinding templateBinding:
                name = templateBinding.Property?.Name;
                return this.AddChild(templateBinding);
            case CompiledBinding compiledBinding:
                if (!AvaloniaLocalization.HasFilledPath(compiledBinding))
                {
                    name = BindingPathName.DeriveAvalonia(CompiledPathText.Get(compiledBinding.Path), out _);
                }

                return this.AddChild(compiledBinding);
            case ReflectionBinding reflectionBinding:
                if (!AvaloniaLocalization.HasFilledPath(reflectionBinding))
                {
                    name = BindingPathName.DeriveAvalonia(reflectionBinding.Path, out _);
                }

                return this.AddChild(reflectionBinding);
            case BindingBase binding:
                return this.AddChild(binding);
            default:
                return XamlValueSource.Constant(value);
        }
    }

    /// <inheritdoc/>
    protected override XamlValueSource? ReadCount(object count, out string? countName, out string? boundCountName)
    {
        countName = null;
        boundCountName = null;
        switch (count)
        {
            case string text when BindingPathName.IsIdentifier(text.Trim()):
                countName = text.Trim();
                return null;
            case string text when long.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number):
                return XamlValueSource.Constant(number);
            case string text:
                Trace.TraceWarning($"Sundew.GetText: {this.Usage} has Count='{text}', which is neither an argument name nor a whole number (SGT3011).");
                return null;
            default:
                return this.Read(count, out boundCountName);
        }
    }
}
