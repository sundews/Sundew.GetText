// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CountName.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

/// <summary>
/// The name of the argument a plural is counted by, written <c>Count=Total</c>; the value of a <see cref="ConstantBinding"/> for Count.
/// </summary>
/// <param name="Name">The argument name.</param>
internal sealed record CountName(string Name);
