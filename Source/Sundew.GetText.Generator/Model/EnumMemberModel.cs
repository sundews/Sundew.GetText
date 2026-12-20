// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EnumMemberModel.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Model;

/// <summary>
/// One switch arm of a localized enum: a member and its msgid.
/// </summary>
/// <param name="Member">The arm's pattern: the fully qualified member, such as <c>global::LibA.Status.Idle</c>, or for an [Obsolete] member a cast constant, such as <c>(global::LibA.Status)(3)</c>.</param>
/// <param name="Text">The msgid: the [Localized] text or the member name.</param>
internal sealed record EnumMemberModel(string Member, string Text);
