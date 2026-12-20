// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestBuildEngine.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.BuildTask.Tests.Infrastructure;

using System;
using System.Collections;
using System.Collections.Generic;
using Microsoft.Build.Framework;

/// <summary>
/// The MSBuild engine of a task under test: keeps what the task logs.
/// </summary>
public sealed class TestBuildEngine : IBuildEngine
{
    /// <summary>
    /// Gets the errors.
    /// </summary>
    public List<BuildErrorEventArgs> Errors { get; } = new();

    /// <summary>
    /// Gets the warnings.
    /// </summary>
    public List<BuildWarningEventArgs> Warnings { get; } = new();

    /// <summary>
    /// Gets the messages.
    /// </summary>
    public List<BuildMessageEventArgs> Messages { get; } = new();

    /// <inheritdoc />
    public bool ContinueOnError => false;

    /// <inheritdoc />
    public int LineNumberOfTaskNode => 0;

    /// <inheritdoc />
    public int ColumnNumberOfTaskNode => 0;

    /// <inheritdoc />
    public string ProjectFileOfTaskNode => "Test.csproj";

    /// <inheritdoc />
    public bool BuildProjectFile(string projectFileName, string[] targetNames, IDictionary globalProperties, IDictionary targetOutputs)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public void LogCustomEvent(CustomBuildEventArgs e)
    {
    }

    /// <inheritdoc />
    public void LogErrorEvent(BuildErrorEventArgs e)
    {
        this.Errors.Add(e);
    }

    /// <inheritdoc />
    public void LogMessageEvent(BuildMessageEventArgs e)
    {
        this.Messages.Add(e);
    }

    /// <inheritdoc />
    public void LogWarningEvent(BuildWarningEventArgs e)
    {
        this.Warnings.Add(e);
    }
}
