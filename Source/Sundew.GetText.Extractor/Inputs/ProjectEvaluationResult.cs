// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProjectEvaluationResult.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Inputs;

/// <summary>
/// What MSBuild said about a project: its evaluation, or why there is none.
/// </summary>
/// <param name="Evaluation">The evaluation, or <see langword="null"/> when it failed.</param>
/// <param name="Problem">Why the evaluation failed, or <see langword="null"/>.</param>
internal sealed record ProjectEvaluationResult(ProjectEvaluation? Evaluation, string? Problem);
