// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ValuePath.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Analysis;

using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

/// <summary>
/// The symbols a name path binds, read from the operation tree: its local, parameter or receiver, then each field, property or event, so
/// the analyzer can tell holes that the runtime joins by their text (<see cref="Sundew.GetText.Internal.MsgIdShape"/>) but that are
/// different values, such as <c>this.n</c> and a parameter <c>n</c>, or <c>base.Name</c> and the override <c>Name</c>.
/// </summary>
/// <remarks>
/// Conversions, <c>?.</c> against <c>.</c>, <c>!</c>, parentheses and <c>this.</c> or <c>this?.</c> against an implicit receiver do not
/// matter. A member read through <c>base.</c> is another value than the same member read through <c>this</c> when it can be overridden
/// (virtual, abstract or an override that is not sealed), because <c>base.</c> reads it without virtual dispatch, unless the type that
/// reads it is sealed (or a struct) and does not override it.
/// </remarks>
internal sealed class ValuePath
{
    private static readonly object BaseReceiver = new object();

    private readonly List<object> steps;

    private ValuePath(List<object> steps)
    {
        this.steps = steps;
    }

    /// <summary>
    /// Reads the path of a value.
    /// </summary>
    /// <param name="value">The value, such as a hole's or the count's.</param>
    /// <returns>The path, or <see langword="null"/> when the value is not a name path of locals, parameters, fields, properties and events.</returns>
    public static ValuePath? TryRead(IOperation? value)
    {
        var steps = new List<object>();
        return TryAdd(value, steps) && steps.Count > 0 ? new ValuePath(steps) : null;
    }

    /// <summary>
    /// Determines whether two paths bind the same value.
    /// </summary>
    /// <param name="other">The other path.</param>
    /// <returns><see langword="true"/> when both have the same symbols and receivers.</returns>
    public bool IsSameValue(ValuePath other)
    {
        if (this.steps.Count != other.steps.Count)
        {
            return false;
        }

        for (var i = 0; i < this.steps.Count; i++)
        {
            if (!AreSame(this.steps[i], other.steps[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Describes how this path differs from another, such as <c>the parameter 'n', not the field 'Holder.n'</c>.
    /// </summary>
    /// <param name="other">The other path, such as the earlier hole's.</param>
    /// <returns>The description.</returns>
    public string DescribeDifference(ValuePath other)
    {
        var symbols = this.steps.OfType<ISymbol>().ToList();
        var otherSymbols = other.steps.OfType<ISymbol>().ToList();
        for (var i = 0; i < symbols.Count && i < otherSymbols.Count; i++)
        {
            if (!SymbolEqualityComparer.Default.Equals(symbols[i], otherSymbols[i]))
            {
                return Describe(symbols[i]) + ", not " + Describe(otherSymbols[i]);
            }
        }

        if (symbols.Count == otherSymbols.Count)
        {
            return "base. reads " + Describe(symbols[symbols.Count - 1]) + " without virtual dispatch, so an override can give another value";
        }

        return Describe(symbols[symbols.Count - 1]) + ", not " + Describe(otherSymbols[otherSymbols.Count - 1]);
    }

    private static bool AreSame(object step, object otherStep)
    {
        return step is ISymbol symbol && otherStep is ISymbol otherSymbol ? SymbolEqualityComparer.Default.Equals(symbol, otherSymbol) : ReferenceEquals(step, otherStep);
    }

    private static string Describe(ISymbol symbol)
    {
        switch (symbol)
        {
            case ILocalSymbol:
                return "the local '" + symbol.Name + "'";
            case IParameterSymbol:
                return "the parameter '" + symbol.Name + "'";
            case IFieldSymbol:
                return "the field '" + symbol.ContainingType.Name + "." + symbol.Name + "'";
            case IPropertySymbol:
                return "the property '" + symbol.ContainingType.Name + "." + symbol.Name + "'";
            default:
                return "the member '" + symbol.ContainingType?.Name + "." + symbol.Name + "'";
        }
    }

    private static bool TryAdd(IOperation? operation, List<object> steps)
    {
        switch (operation)
        {
            case IConversionOperation conversion:
                return TryAdd(conversion.Operand, steps);
            case ILocalReferenceOperation local:
                steps.Add(local.Local);
                return true;
            case IParameterReferenceOperation parameter:
                steps.Add(parameter.Parameter);
                return true;
            case IFieldReferenceOperation field:
                return TryAddMember(field.Instance, field.Field, steps);
            case IPropertyReferenceOperation property when property.Arguments.Length == 0:
                return TryAddMember(property.Instance, property.Property, steps);
            case IEventReferenceOperation eventReference:
                return TryAddMember(eventReference.Instance, eventReference.Event, steps);
            case IConditionalAccessOperation access:
                return TryAdd(access.Operation, steps) && TryAdd(access.WhenNotNull, steps);
            case IConditionalAccessInstanceOperation:
                // The receiver of ?., added from the conditional access's operation.
                return true;
            case IInstanceReferenceOperation:
                // this?.x: this adds no step, as in this.x and x (base?. is not C#).
                return true;
            default:
                return false;
        }
    }

    private static bool TryAddMember(IOperation? instance, ISymbol member, List<object> steps)
    {
        switch (instance)
        {
            case null:
                // A static member, written with its type or without.
                break;
            case IInstanceReferenceOperation receiver:
                // this.x and x read the same member; base.x reads an overridable member without virtual dispatch.
                if (receiver.Syntax is BaseExpressionSyntax && CanBeOverriddenBelowBase(receiver, member))
                {
                    steps.Add(BaseReceiver);
                }

                break;
            default:
                if (!TryAdd(instance, steps))
                {
                    return false;
                }

                break;
        }

        steps.Add(member);
        return true;
    }

    // Whether this.x can read another implementation than base.x: x can be overridden, and the type that has the code overrides it or is not
    // sealed (a derived type may override it). In a sealed type (or a struct) that does not override x, both read the base's implementation.
    private static bool CanBeOverriddenBelowBase(IInstanceReferenceOperation receiver, ISymbol member)
    {
        if (!(member.IsVirtual || member.IsAbstract || (member.IsOverride && !member.IsSealed)))
        {
            return false;
        }

        var enclosing = receiver.SemanticModel?.GetEnclosingSymbol(receiver.Syntax.SpanStart);
        var type = enclosing as INamedTypeSymbol ?? enclosing?.ContainingType;
        if (type is null || !(type.IsSealed || type.IsValueType))
        {
            return true;
        }

        return type.GetMembers(member.Name).Any(x => x.IsOverride && Overrides(x, member));
    }

    private static bool Overrides(ISymbol symbol, ISymbol member)
    {
        for (var overridden = GetOverridden(symbol); overridden is not null; overridden = GetOverridden(overridden))
        {
            if (SymbolEqualityComparer.Default.Equals(overridden, member))
            {
                return true;
            }
        }

        return false;
    }

    private static ISymbol? GetOverridden(ISymbol symbol)
    {
        switch (symbol)
        {
            case IPropertySymbol property:
                return property.OverriddenProperty;
            case IEventSymbol eventSymbol:
                return eventSymbol.OverriddenEvent;
            default:
                return null;
        }
    }
}
