// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MsgfmtMessage.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.BuildTask;

/// <summary>
/// A message of msgfmt at a line of the .po.
/// </summary>
/// <param name="Line">The line of the .po.</param>
/// <param name="Text">The message, without "&lt;stdin&gt;:line: ".</param>
internal sealed record MsgfmtMessage(int Line, string Text);
