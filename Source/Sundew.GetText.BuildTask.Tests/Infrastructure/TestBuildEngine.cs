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
public sealed class TestBuildEngine : IBuildEngine8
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

    /// <summary>
    /// Gets the codes of the warnings the build treats as errors.
    /// </summary>
    public List<string> WarningsAsErrors { get; } = new();

    /// <inheritdoc />
    public bool AllowFailureWithoutError { get; set; }

    /// <inheritdoc />
    public bool IsRunningMultipleNodes => false;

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
    public bool BuildProjectFile(string projectFileName, string[] targetNames, IDictionary globalProperties, IDictionary targetOutputs, string toolsVersion)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public bool BuildProjectFilesInParallel(string[] projectFileNames, string[] targetNames, IDictionary[] globalProperties, IDictionary[] targetOutputsPerProject, string[] toolsVersion, bool useResultsCache, bool unloadProjectsOnCompletion)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public BuildEngineResult BuildProjectFilesInParallel(string[] projectFileNames, string[] targetNames, IDictionary[] globalProperties, IList<string>[] removeGlobalProperties, string[] toolsVersion, bool returnTargetOutputs)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<string, string> GetGlobalProperties()
    {
        return new Dictionary<string, string>();
    }

    /// <inheritdoc />
    public object? GetRegisteredTaskObject(object key, RegisteredTaskObjectLifetime lifetime)
    {
        return null;
    }

    /// <inheritdoc />
    public void RegisterTaskObject(object key, object obj, RegisteredTaskObjectLifetime lifetime, bool allowEarlyCollection)
    {
    }

    /// <inheritdoc />
    public object? UnregisterTaskObject(object key, RegisteredTaskObjectLifetime lifetime)
    {
        return null;
    }

    /// <inheritdoc />
    public void LogTelemetry(string eventName, IDictionary<string, string> properties)
    {
    }

    /// <inheritdoc />
    public void Reacquire()
    {
    }

    /// <inheritdoc />
    public void Yield()
    {
    }

    /// <inheritdoc />
    public bool ShouldTreatWarningAsError(string warningCode)
    {
        return this.WarningsAsErrors.Contains(warningCode);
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
