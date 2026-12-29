// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Program.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor;

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Sundew.Base;
using Sundew.CommandLine;
using Sundew.GetText.Extractor.CommandLine;

/// <summary>
/// sgx: extracts the texts of Sundew.GetText into .pot templates, starts new languages, and keeps the .po and .mo files in step with GNU
/// gettext.
/// </summary>
public static class Program
{
    private const string VersionOption = "--version";

    /// <summary>
    /// The entry point.
    /// </summary>
    /// <param name="args">The arguments.</param>
    /// <returns>The exit code.</returns>
    public static Task<int> Main(string[] args)
    {
        // Ctrl+C stops sgx; the temporary folders of a tool run that was going on are deleted first.
        Console.CancelKeyPress += (_, _) => Gettext.TemporaryFolders.DeleteAll();
        return RunAsync(args, SgxEnvironment.Default);
    }

    /// <summary>
    /// Runs sgx in-process.
    /// </summary>
    /// <param name="args">The arguments.</param>
    /// <param name="environment">The environment.</param>
    /// <returns>The exit code.</returns>
    internal static async Task<int> RunAsync(IReadOnlyList<string> args, SgxEnvironment environment)
    {
        if (args is [VersionOption])
        {
            environment.Output.WriteLine(typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown");
            return ExitCodes.Success;
        }

        var parser = new CommandLineParser<int, string>();
        parser.AddVerb(new ExtractVerb(), verb => RunSafeAsync(() => ExtractCommand.RunAsync(verb, WithInputs(environment, verb.NoMsBuild)), environment));
        parser.AddVerb(new AddVerb(), verb => RunSafeAsync(() => AddCommand.RunAsync(verb, WithInputs(environment, verb.NoMsBuild)), environment));
        parser.AddVerb(new UpdateVerb(), verb => RunSafeAsync(() => UpdateCommand.RunAsync(verb, WithInputs(environment, verb.NoMsBuild)), environment));
        parser.AddVerb(new ExportVerb(), verb => RunSafeAsync(() => ExportCommand.RunAsync(verb, WithInputs(environment, verb.NoMsBuild)), environment));
        parser.AddVerb(new ImportVerb(), verb => RunSafeAsync(() => ImportCommand.RunAsync(verb, environment), environment));
        parser.AddVerb(new StatsVerb(), verb => RunSafeAsync(() => StatsCommand.RunAsync(verb, WithInputs(environment, verb.NoMsBuild)), environment));
        parser.AddVerb(new CompileVerb(), verb => RunSafeAsync(() => CompileCommand.RunAsync(verb, WithInputs(environment, verb.NoMsBuild)), environment));
        var result = await parser.ParseAsync(RepeatedListOptions.Merge(args)).ConfigureAwait(false);
        if (result.IsSuccess)
        {
            return result.Value;
        }

        if (result.Error.Type == ParserErrorType.HelpRequested)
        {
            environment.Output.WriteLine(result.Error);
            return ExitCodes.Success;
        }

        environment.Error.WriteLine(result.Error);
        return ExitCodes.Usage;
    }

    private static SgxEnvironment WithInputs(SgxEnvironment environment, bool noMsBuild)
    {
        // --no-msbuild: each .csproj is read as XML instead of asking MSBuild for its values.
        return noMsBuild ? environment.WithoutEvaluation() : environment;
    }

    private static async ValueTask<R<int, ParserError<string>>> RunSafeAsync(Func<Task<int>> command, SgxEnvironment environment)
    {
        try
        {
            return R.Success(await command().ConfigureAwait(false));
        }
        catch (SgxInputException exception)
        {
            environment.Error.WriteLine("sgx: " + exception.Message);
            return R.Success(ExitCodes.Usage);
        }
        catch (Exception exception) when (exception is System.IO.IOException or UnauthorizedAccessException)
        {
            // A file sgx did not expect to fail (a locked file, a missing drive): an input error with a message, not a stack trace.
            environment.Error.WriteLine("sgx: " + exception.Message);
            return R.Success(ExitCodes.Usage);
        }
    }
}
