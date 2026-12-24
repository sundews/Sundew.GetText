// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProjectNamespace.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Naming;

using System;

/// <summary>
/// Decides the namespace the generated classes go to: the project's root namespace, as the real build of the project sees it.
/// </summary>
/// <remarks>
/// Before its second markup pass, WPF compiles a temporary copy of the project, <c>&lt;Project&gt;_&lt;random&gt;_wpftmp</c>. That copy sets
/// RootNamespace to the real value before the SDK's props, so a Directory.Build.props that sets RootNamespace from MSBuildProjectName, and an
/// SDK whose WPF does not pass RootNamespace, give it the temporary name. The generated classes must land in the real namespace in both
/// builds, or the second markup pass cannot find the per-library {l:Localize} and the project's code cannot find its Texts.
/// </remarks>
internal static class ProjectNamespace
{
    /// <summary>The end of the name of WPF's temporary project.</summary>
    public const string WpfTemporarySuffix = "_wpftmp";

    /// <summary>
    /// Gets the sanitized namespace of the generated classes.
    /// </summary>
    /// <param name="rootNamespace">The RootNamespace property; empty when not set.</param>
    /// <param name="projectName">The MSBuildProjectName property; empty when not visible.</param>
    /// <param name="targetAssemblyProjectName">The _TargetAssemblyProjectName property, the real project name that WPF sets in its temporary project; empty when not visible.</param>
    /// <param name="assemblyName">The assembly name, used when there is no root namespace.</param>
    /// <returns>The namespace; empty for the global namespace.</returns>
    public static string Get(string rootNamespace, string projectName, string targetAssemblyProjectName, string assemblyName)
    {
        var suffix = GetWpfTemporarySuffix(projectName, targetAssemblyProjectName);
        if (suffix.Length != 0)
        {
            rootNamespace = rootNamespace.Replace(suffix, string.Empty);
        }

        return IdentifierSanitizer.SanitizeNamespace(rootNamespace.Length != 0 ? rootNamespace : assemblyName);
    }

    /// <summary>
    /// Determines whether the project is WPF's temporary project.
    /// </summary>
    /// <param name="projectName">The MSBuildProjectName property.</param>
    /// <returns><see langword="true"/> for <c>&lt;Project&gt;_&lt;random&gt;_wpftmp</c>.</returns>
    public static bool IsWpfTemporaryProject(string projectName)
    {
        return projectName.EndsWith(WpfTemporarySuffix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gets what WPF appended to the name of its temporary project: <c>_&lt;random&gt;_wpftmp</c>.
    /// </summary>
    /// <param name="projectName">The MSBuildProjectName property.</param>
    /// <param name="targetAssemblyProjectName">The _TargetAssemblyProjectName property; empty when not visible.</param>
    /// <returns>The suffix, or empty when the project is not WPF's temporary project.</returns>
    public static string GetWpfTemporarySuffix(string projectName, string targetAssemblyProjectName)
    {
        if (!IsWpfTemporaryProject(projectName))
        {
            return string.Empty;
        }

        if (targetAssemblyProjectName.Length != 0
            && projectName.Length > targetAssemblyProjectName.Length + WpfTemporarySuffix.Length
            && projectName.StartsWith(targetAssemblyProjectName, StringComparison.Ordinal)
            && projectName[targetAssemblyProjectName.Length] == '_')
        {
            return projectName.Substring(targetAssemblyProjectName.Length);
        }

        // The random part is a file name from Path.GetRandomFileName without its extension, which has no '_'.
        var end = projectName.Length - WpfTemporarySuffix.Length;
        var start = end > 0 ? projectName.LastIndexOf('_', end - 1) : -1;
        return projectName.Substring(start > 0 ? start : end);
    }
}
