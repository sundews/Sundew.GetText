// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProjectEvaluator.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Inputs;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Sundew.GetText.Extractor.Gettext;

/// <summary>
/// Asks MSBuild for the values sgx reads from a project: <c>dotnet msbuild &lt;project&gt; -getProperty:... -getItem:...</c> (.NET 8 SDK
/// or later), run in the project's folder so its global.json picks the SDK, for several projects at a time. A project with
/// <c>TargetFrameworks</c> that uses Sundew.GetText is evaluated again for each target framework, as the build compiles it, so values set
/// under a <c>TargetFramework</c> condition are seen.
/// </summary>
internal static class ProjectEvaluator
{
    /// <summary>The properties sgx reads.</summary>
    public static readonly IReadOnlyList<string> Properties = new[]
    {
        "AssemblyName",
        "RootNamespace",
        "OutputType",
        "UseWPF",
        "UseWinUI",
        "IsTestProject",
        "NoWarn",
        "SundewGetTextExtract",
        "SundewGetTextXaml",
        "SundewGetTextXamlExtensions",
        "UseSundewGetTextGenerator",
        "UseSundewGetTextWpfGenerator",
        "UseSundewGetTextWinUIGenerator",
        "UseSundewGetTextAvaloniaGenerator",
        "TargetFramework",
        "TargetFrameworks",
    };

    /// <summary>The item types sgx reads.</summary>
    public static readonly IReadOnlyList<string> Items = new[] { "PackageReference", "ProjectReference", "SundewGetTextCatalog", "SundewGetTextPo", "SundewGetTextAlias" };

    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(2);

    // MSBuild variables of a build that runs sgx point at that build's SDK; the project's own global.json decides here.
    private static readonly IReadOnlyDictionary<string, string?> Variables = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
    {
        ["MSBUILD_EXE_PATH"] = null,
        ["MSBuildExtensionsPath"] = null,
        ["MSBuildSDKsPath"] = null,
        ["DOTNET_NOLOGO"] = "1",
    };

    /// <summary>
    /// Evaluates projects, several at a time.
    /// </summary>
    /// <param name="projects">The full paths of the projects, each with the full path of the solution it came from, or <see langword="null"/>.</param>
    /// <param name="environment">The environment, whose process runner runs dotnet.</param>
    /// <returns>The result of each project, by path.</returns>
    public static async Task<Dictionary<string, ProjectEvaluationResult>> EvaluateAsync(IReadOnlyList<(string Path, string? Solution)> projects, SgxEnvironment environment)
    {
        var dotnet = GetDotnet(environment);
        using var gate = new SemaphoreSlim(Math.Clamp(Environment.ProcessorCount, 1, 16));
        var tasks = projects.Select(x => EvaluateProjectAsync(x.Path, GetSolutionProperties(x.Solution), dotnet, environment.ProcessRunner, gate)).ToList();
        var results = await Task.WhenAll(tasks).ConfigureAwait(false);
        var byPath = new Dictionary<string, ProjectEvaluationResult>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < projects.Count; index++)
        {
            byPath[projects[index].Path] = results[index];
        }

        return byPath;
    }

    /// <summary>
    /// Gets the dotnet that runs MSBuild: <c>DOTNET_HOST_PATH</c> (set by the dotnet that runs sgx as a tool, or by a build that runs it), else
    /// dotnet from <c>PATH</c>, else from <c>DOTNET_ROOT</c>, else that of the runtime sgx runs on.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The full path of dotnet, or <c>dotnet</c> when none is found.</returns>
    internal static string GetDotnet(SgxEnvironment environment)
    {
        var host = environment.GetVariable("DOTNET_HOST_PATH");
        if (!string.IsNullOrEmpty(host) && File.Exists(host))
        {
            return host;
        }

        var fileName = environment.IsWindows ? "dotnet.exe" : "dotnet";
        var folders = (environment.GetVariable("PATH") ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Append(environment.GetVariable("DOTNET_ROOT") ?? string.Empty)
            .Append(GetRuntimeRoot() ?? string.Empty);
        foreach (var folder in folders)
        {
            if (folder.Length == 0)
            {
                continue;
            }

            try
            {
                var path = Path.Combine(folder.Trim('"'), fileName);
                if (File.Exists(path))
                {
                    return path;
                }
            }
            catch (ArgumentException)
            {
                // A PATH entry with characters a path cannot hold.
            }
        }

        return "dotnet";
    }

    private static string? GetRuntimeRoot()
    {
        // The runtime folder is <root>/shared/Microsoft.NETCore.App/<version>/.
        var runtime = RuntimeEnvironment.GetRuntimeDirectory().TrimEnd('\\', '/');
        var shared = Path.GetDirectoryName(Path.GetDirectoryName(runtime));
        return string.IsNullOrEmpty(shared) || !string.Equals(Path.GetFileName(shared), "shared", StringComparison.OrdinalIgnoreCase) ? null : Path.GetDirectoryName(shared);
    }

    private static IReadOnlyList<string> GetSolutionProperties(string? solution)
    {
        // As MSBuild sets them when it builds a project of a solution, so an import such as $(SolutionDir)build\common.props is found.
        if (solution is null)
        {
            return Array.Empty<string>();
        }

        var folder = Path.GetDirectoryName(solution)!;
        return new[]
        {
            Property("SolutionDir", folder.EndsWith(Path.DirectorySeparatorChar) ? folder : folder + Path.DirectorySeparatorChar),
            Property("SolutionPath", solution),
            Property("SolutionName", Path.GetFileNameWithoutExtension(solution)),
            Property("SolutionFileName", Path.GetFileName(solution)),
            Property("SolutionExt", Path.GetExtension(solution)),
        };

        static string Property(string name, string value) => "-property:" + name + "=" + value.Replace("%", "%25", StringComparison.Ordinal).Replace(";", "%3B", StringComparison.Ordinal);
    }

    private static async Task<ProjectEvaluationResult> EvaluateProjectAsync(string path, IReadOnlyList<string> globalProperties, string dotnet, IProcessRunner processRunner, SemaphoreSlim gate)
    {
        var outer = await RunAsync(path, null, globalProperties, dotnet, processRunner, gate).ConfigureAwait(false);
        if (outer.Evaluation is null)
        {
            return outer;
        }

        var evaluation = outer.Evaluation;
        var targetFrameworks = (evaluation.GetProperty("TargetFrameworks") ?? string.Empty)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Without TargetFramework, a reference under a TargetFramework condition is not evaluated; the .csproj read as XML, with conditions
        // taken as true, still shows it.
        if (targetFrameworks.Count == 0 || evaluation.GetProperty("TargetFramework") != null || (!ProjectFile.MayUseSundewGetText(evaluation) && !ProjectFile.Read(path).UsesSundewGetText))
        {
            return outer;
        }

        // As the build: each target framework is a build of its own, with TargetFramework set.
        var inner = await Task.WhenAll(targetFrameworks.Select(x => RunAsync(path, x, globalProperties, dotnet, processRunner, gate))).ConfigureAwait(false);
        var evaluated = inner.Select(x => x.Evaluation).OfType<ProjectEvaluation>().ToList();

        // A target framework that cannot be evaluated alone (a workload that is not installed): the evaluation without one still holds
        // what every target framework shares.
        return evaluated.Count == targetFrameworks.Count ? new ProjectEvaluationResult(ProjectEvaluation.Join(evaluated, targetFrameworks), null) : outer;
    }

    private static async Task<ProjectEvaluationResult> RunAsync(string path, string? targetFramework, IReadOnlyList<string> globalProperties, string dotnet, IProcessRunner processRunner, SemaphoreSlim gate)
    {
        // -noAutoResponse: a Directory.Build.rsp of the build, such as -bl or -t:Build, must not write files or run targets here.
        var arguments = new List<string> { "msbuild", path, "-nologo", "-noAutoResponse" };
        arguments.AddRange(Properties.Select(x => "-getProperty:" + x));
        arguments.AddRange(Items.Select(x => "-getItem:" + x));
        arguments.AddRange(globalProperties);
        if (targetFramework != null)
        {
            arguments.Add("-property:TargetFramework=" + targetFramework);
        }

        ProcessResult result;
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            result = await processRunner.RunAsync(dotnet, arguments, Path.GetDirectoryName(path)!, Variables, Timeout).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException)
        {
            return new ProjectEvaluationResult(null, "dotnet could not be started: " + exception.Message);
        }
        finally
        {
            gate.Release();
        }

        if (result.TimedOut)
        {
            return new ProjectEvaluationResult(null, "dotnet msbuild did not end within " + Timeout.TotalSeconds + " seconds");
        }

        if (result.ExitCode != 0)
        {
            return new ProjectEvaluationResult(null, GetProblem(result));
        }

        var evaluation = ProjectEvaluation.Parse(result.Output);
        return evaluation is null ? new ProjectEvaluationResult(null, "the output of dotnet msbuild could not be read") : new ProjectEvaluationResult(evaluation, null);
    }

    private static string GetProblem(ProcessResult result)
    {
        // The first error MSBuild wrote, else an SDK that global.json asks for and that is not installed (said on the error stream, while
        // the installed SDKs go to the output), else the first line of the error stream, else that of the output.
        static string[] Lines(string text) => text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var errorLines = Lines(result.Error);
        var lines = Lines(result.Output).Concat(errorLines).ToList();
        var sdkNotFound = errorLines.FirstOrDefault(x => x.StartsWith("A compatible .NET SDK was not found", StringComparison.OrdinalIgnoreCase));
        var line = lines.FirstOrDefault(x => x.Contains(": error ", StringComparison.OrdinalIgnoreCase)) ?? sdkNotFound ?? errorLines.FirstOrDefault() ?? lines.FirstOrDefault();
        if (line is null)
        {
            return "dotnet msbuild exited with " + result.ExitCode;
        }

        var requested = errorLines.FirstOrDefault(x => x.StartsWith("Requested SDK version", StringComparison.OrdinalIgnoreCase));
        if (line == sdkNotFound && requested != null)
        {
            line = line + " " + requested;
        }

        if (line.Contains("MSB1001", StringComparison.Ordinal))
        {
            // -getProperty is unknown to the SDKs before .NET 8.
            line = line.TrimEnd('.') + "; sgx needs the .NET 8 SDK or later";
        }

        return line.Length > 300 ? line.Substring(0, 300) + "..." : line;
    }
}
