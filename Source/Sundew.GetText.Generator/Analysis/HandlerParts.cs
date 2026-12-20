// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HandlerParts.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Analysis;

using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using Sundew.GetText.Internal;

/// <summary>
/// Reads an interpolated string converted to <c>LocalizeFormat</c> from the operation tree: the literals and holes exactly as the compiler
/// passes them to <c>AppendLiteral</c> and <c>AppendFormatted</c> at run time (the literal values, the [CallerArgumentExpression] texts, the
/// alignments and the formats), so that <see cref="MsgIdShape"/> computes for the analyzer what it computes for the runtime.
/// </summary>
internal sealed class HandlerParts
{
    private const string ValueParameter = "value";
    private const string AlignmentParameter = "alignment";
    private const string FormatParameter = "format";

    private HandlerParts(List<MsgIdPart> parts, List<IInterpolatedStringAppendOperation> holes)
    {
        this.Parts = parts;
        this.Holes = holes;
    }

    /// <summary>
    /// Gets the parts, in the order the compiler appends them.
    /// </summary>
    public IReadOnlyList<MsgIdPart> Parts { get; }

    /// <summary>
    /// Gets the append operation of each hole, in order; its syntax is the hole's.
    /// </summary>
    public IReadOnlyList<IInterpolatedStringAppendOperation> Holes { get; }

    /// <summary>
    /// Reads the parts of an argument's value.
    /// </summary>
    /// <param name="value">The value of an argument.</param>
    /// <returns>The parts, or <see langword="null"/> when the value is not an interpolated string handler creation or a part cannot be read.</returns>
    public static HandlerParts? TryRead(IOperation value)
    {
        if (value is not IInterpolatedStringHandlerCreationOperation creation)
        {
            return null;
        }

        var parts = new List<MsgIdPart>();
        var holes = new List<IInterpolatedStringAppendOperation>();
        return TryAdd(creation.Content, parts, holes) ? new HandlerParts(parts, holes) : null;
    }

    /// <summary>
    /// Determines whether the value of a hole is a constant, such as a literal or <c>nameof(x)</c>.
    /// </summary>
    /// <param name="hole">The index of the hole.</param>
    /// <returns><see langword="true"/> when the value is a constant.</returns>
    public bool IsConstant(int hole)
    {
        return this.GetValue(hole)?.ConstantValue.HasValue == true;
    }

    /// <summary>
    /// Gets the source text of a hole's expression, as the compiler passes it through [CallerArgumentExpression].
    /// </summary>
    /// <param name="hole">The index of the hole.</param>
    /// <returns>The text, or <see langword="null"/> when the compiler passes none.</returns>
    public string? GetExpression(int hole)
    {
        var index = 0;
        foreach (var part in this.Parts)
        {
            if (part.IsHole && index++ == hole)
            {
                return part.Text;
            }
        }

        return null;
    }

    /// <summary>
    /// Gets the value of a hole as written: the operation passed as the value, without the implicit conversions the compiler adds to pass it.
    /// </summary>
    /// <param name="hole">The index of the hole.</param>
    /// <returns>The value, or <see langword="null"/> when it cannot be read, such as a <see langword="dynamic"/> value.</returns>
    public IOperation? GetValue(int hole)
    {
        if (this.Holes[hole].AppendCall is not IInvocationOperation call)
        {
            return null;
        }

        foreach (var argument in call.Arguments)
        {
            if (argument.Parameter?.Name == ValueParameter)
            {
                var value = argument.Value;
                while (value is IConversionOperation { IsImplicit: true } conversion)
                {
                    value = conversion.Operand;
                }

                return value;
            }
        }

        return null;
    }

    private static bool TryAdd(IOperation content, List<MsgIdPart> parts, List<IInterpolatedStringAppendOperation> holes)
    {
        switch (content)
        {
            case IInterpolatedStringAdditionOperation addition:
                return TryAdd(addition.Left, parts, holes) && TryAdd(addition.Right, parts, holes);
            case IInterpolatedStringOperation interpolatedString:
                foreach (var part in interpolatedString.Parts)
                {
                    if (part is IInterpolatedStringAppendOperation { Kind: OperationKind.InterpolatedStringAppendFormatted, AppendCall: IDynamicInvocationOperation dynamicCall } dynamicAppend)
                    {
                        // A dynamic value binds AppendFormatted at run time, where [CallerArgumentExpression] passes no text: the hole has no
                        // name, as at run time, and the other holes are still checked.
                        parts.Add(ReadDynamicHole(dynamicCall));
                        holes.Add(dynamicAppend);
                        continue;
                    }

                    if (part is not IInterpolatedStringAppendOperation { AppendCall: IInvocationOperation call } append)
                    {
                        return false;
                    }

                    switch (append.Kind)
                    {
                        case OperationKind.InterpolatedStringAppendLiteral:
                            if (call.Arguments.Length == 0 || call.Arguments[0].Value.ConstantValue is not { HasValue: true, Value: string literal })
                            {
                                return false;
                            }

                            parts.Add(MsgIdPart.Literal(literal));
                            break;
                        case OperationKind.InterpolatedStringAppendFormatted:
                            parts.Add(ReadHole(call));
                            holes.Add(append);
                            break;
                        default:
                            return false;
                    }
                }

                return true;
            default:
                return false;
        }
    }

    private static MsgIdPart ReadHole(IInvocationOperation call)
    {
        string? expression = null;
        string? format = null;
        var alignment = 0;
        foreach (var argument in call.Arguments)
        {
            var constant = argument.Value.ConstantValue;
            switch (argument.Parameter?.Name)
            {
                case ValueParameter:
                    break;
                case AlignmentParameter:
                    alignment = constant is { HasValue: true, Value: int value } ? value : 0;
                    break;
                case FormatParameter:
                    format = constant is { HasValue: true } ? constant.Value as string : null;
                    break;
                case LocalizationMethods.HoleExpressionParameter:
                    expression = constant is { HasValue: true } ? constant.Value as string : null;
                    break;
            }
        }

        return MsgIdPart.Hole(expression, alignment, format);
    }

    // The compiler passes the value, then the alignment and the format when written, as positional arguments.
    private static MsgIdPart ReadDynamicHole(IDynamicInvocationOperation call)
    {
        string? format = null;
        var alignment = 0;
        for (var i = 1; i < call.Arguments.Length; i++)
        {
            var constant = call.Arguments[i].ConstantValue;
            if (constant is { HasValue: true, Value: int value })
            {
                alignment = value;
            }
            else if (constant is { HasValue: true, Value: string text })
            {
                format = text;
            }
        }

        return MsgIdPart.Hole(null, alignment, format);
    }
}
