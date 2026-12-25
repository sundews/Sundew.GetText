// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SundewGetTextMsgfmt.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.BuildTask;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Text;
using Microsoft.Build.Framework;
using Sundew.GetText.Shared;

/// <summary>
/// Compiles a .po catalog with msgfmt -c and LC_ALL=C, reading the .po from stdin and writing the .mo to stdout, so no path reaches msgfmt's
/// command line (the Windows build reads its arguments in the ANSI code page, which cannot hold every folder name). Its "&lt;stdin&gt;:line: message"
/// lines become errors SGT2004 at the .po's file and line (a message split over two lines, "...", is one error); its warnings (such as missing
/// header fields) are low-importance messages. The .mo is written only when the check passes, and an older one is deleted when it fails, so
/// the next build checks the .po again. A .po that does not exist, is a folder or cannot be read is error SGT2009, and msgfmt is not started.
/// A cancelled build stops msgfmt.
/// </summary>
/// <remarks>
/// A translation may write .NET formats in its placeholders, which msgfmt -c rejects in an entry with python-brace-format. Such a .po is checked
/// as a copy without them (<see cref="TranslationFormats"/>), whose lines keep their numbers, and msgfmt without -c makes the .mo from the .po
/// itself. A format that looks like Python's, or a width that is not a number, is warning SGT2010.
/// </remarks>
public sealed class SundewGetTextMsgfmt : Microsoft.Build.Utilities.Task, ICancelableTask
{
    private const int DefaultTimeout = 300000;
    private const int StreamsTimeout = 5000;
    private const string CheckArguments = "-c -o - -";
    private const string CompileArguments = "-o - -";
    private const string FormatCode = "SGT2010";
    private const string ByteOrderMarkHint = " (the file starts with a UTF-8 byte order mark, which msgfmt rejects; save it as UTF-8 without one)";
    private static readonly object ConsoleInputEncodingLock = new();
    private readonly object processLock = new();
    private Process? process;
    private bool isCancelled;

    /// <summary>
    /// Gets or sets the full path of msgfmt.
    /// </summary>
    [Required]
    public string Msgfmt { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the .po catalog to compile.
    /// </summary>
    [Required]
    public string PoFile { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the .mo catalog to write.
    /// </summary>
    [Required]
    public string MoFile { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the milliseconds msgfmt may take, from its start until it exits, before it is stopped and the .po fails with SGT2004.
    /// </summary>
    internal int Timeout { get; set; } = DefaultTimeout;

    private bool IsCancelled
    {
        get
        {
            lock (this.processLock)
            {
                return this.isCancelled;
            }
        }
    }

    /// <summary>
    /// Compiles the .po.
    /// </summary>
    /// <returns><see langword="true"/> when msgfmt -c accepted the .po and the .mo was written.</returns>
    public override bool Execute()
    {
        var lines = new List<string>();
        var output = new MemoryStream();
        var exitCode = 0;

        // The .po is read before msgfmt starts: msgfmt waits on stdin until it is closed, so a .po that cannot be read must never start it.
        var bytes = this.ReadPo();
        var problems = new List<KeyValuePair<int, string>>();
        if (bytes != null)
        {
            var copy = TranslationFormats.RemoveFromPo(bytes, problems);
            exitCode = this.Run(copy ?? bytes, CheckArguments, lines, output);
            if (copy != null && exitCode == 0 && !this.IsCancelled && !this.Log.HasLoggedErrors)
            {
                output.SetLength(0);
                exitCode = this.Run(bytes, CompileArguments, lines, output);
            }
        }

        // MSBuild reports the cancellation itself; the .mo is left out as on a failure.
        var isCancelled = this.IsCancelled;
        if (!isCancelled && !this.Log.HasLoggedErrors)
        {
            this.Report(MsgfmtOutput.Parse(lines), exitCode, StartsWithByteOrderMark(bytes));
            this.ReportFormats(problems);
        }

        if (isCancelled || this.Log.HasLoggedErrors)
        {
            if (File.Exists(this.MoFile))
            {
                File.Delete(this.MoFile);
            }

            return false;
        }

        File.WriteAllBytes(this.MoFile, output.ToArray());
        return true;
    }

    /// <summary>
    /// Stops msgfmt when it runs, or keeps it from starting.
    /// </summary>
    public void Cancel()
    {
        lock (this.processLock)
        {
            this.isCancelled = true;
            if (this.process != null)
            {
                Stop(this.process);
            }
        }
    }

    /// <summary>
    /// Gets the encoding that keeps .NET Framework (Visual Studio's MSBuild) from writing a preamble to a redirected stdin: it writes the
    /// preamble of Console.InputEncoding as the process starts, so in a UTF-8 console (chcp 65001) msgfmt read EF BB BF before the .po and
    /// failed with "syntax error" at line 1. The code page stays as it is; only the preamble goes. .NET has no preamble there.
    /// </summary>
    /// <param name="encoding">The console's input encoding.</param>
    /// <returns>UTF-8 without a preamble when <paramref name="encoding"/> is UTF-8 with one, otherwise <see langword="null"/> (keep it).</returns>
    internal static Encoding? GetInputEncodingWithoutPreamble(Encoding encoding)
    {
        return encoding.CodePage == 65001 && encoding.GetPreamble().Length > 0 ? new UTF8Encoding(false) : null;
    }

    private static bool StartsWithByteOrderMark(byte[]? bytes)
    {
        return bytes != null && bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
    }

    /// <summary>
    /// Starts msgfmt with Console.InputEncoding set to <see cref="GetInputEncodingWithoutPreamble"/> only while the process starts (when its
    /// stdin writer is created and flushed), so no other task in the same MSBuild node sees the change.
    /// </summary>
    private static Process Start(ProcessStartInfo start)
    {
        lock (ConsoleInputEncodingLock)
        {
            var original = TrySetConsoleInputEncoding(GetInputEncodingWithoutPreamble);
            try
            {
                return Process.Start(start)!;
            }
            finally
            {
                if (original != null)
                {
                    TrySetConsoleInputEncoding(_ => original);
                }
            }
        }
    }

    /// <summary>
    /// Sets Console.InputEncoding to the encoding <paramref name="getEncoding"/> gives for the current one.
    /// </summary>
    /// <returns>The encoding it replaced, or <see langword="null"/> when it was kept or the console refused.</returns>
    private static Encoding? TrySetConsoleInputEncoding(Func<Encoding, Encoding?> getEncoding)
    {
        try
        {
            var current = Console.InputEncoding;
            var encoding = getEncoding(current);
            if (encoding == null)
            {
                return null;
            }

            Console.InputEncoding = encoding;
            return current;
        }
        catch (Exception exception) when (exception is IOException || exception is SecurityException || exception is ArgumentException)
        {
            // The console refused; msgfmt then reports the preamble as a syntax error at line 1 (SGT2004).
            return null;
        }
    }

    private static void Stop(Process process)
    {
        try
        {
            process.Kill();
        }
        catch (Exception exception) when (exception is InvalidOperationException || exception is Win32Exception)
        {
            // msgfmt has exited, or is exiting, in the meantime.
        }
    }

    private static void WriteStandardInput(StreamWriter input, byte[] bytes)
    {
        try
        {
            input.BaseStream.Write(bytes, 0, bytes.Length);
        }
        catch (Exception exception) when (exception is IOException || exception is ObjectDisposedException)
        {
            // msgfmt stopped reading, or was stopped; its exit code and messages say why.
        }
        finally
        {
            try
            {
                input.Close();
            }
            catch (Exception exception) when (exception is IOException || exception is ObjectDisposedException)
            {
                // msgfmt has already exited.
            }
        }
    }

    private static void ReadStandardOutput(StreamReader standardOutput, MemoryStream output)
    {
        try
        {
            standardOutput.BaseStream.CopyTo(output);
        }
        catch (Exception exception) when (exception is IOException || exception is ObjectDisposedException)
        {
            // msgfmt was stopped; its output is not used.
        }
    }

    private static void WaitForStreams(System.Threading.Tasks.Task write, System.Threading.Tasks.Task copy)
    {
        // Both end with msgfmt's pipes; a child process that inherited them could keep them open, so the wait is bounded.
        System.Threading.Tasks.Task.WaitAll([write, copy], StreamsTimeout);
    }

    private byte[]? ReadPo()
    {
        if (Directory.Exists(this.PoFile))
        {
            // Reading a folder fails as access denied, which would point at permissions.
            this.Log.LogError(null, "SGT2009", null, this.PoFile, 0, 0, 0, 0, "The catalog '" + this.PoFile + "' is a folder, not a .po file; check the SundewGetTextPo item that lists it.");
            return null;
        }

        try
        {
            return File.ReadAllBytes(this.PoFile);
        }
        catch (Exception exception) when (exception is FileNotFoundException || exception is DirectoryNotFoundException)
        {
            this.Log.LogError(null, "SGT2009", null, this.PoFile, 0, 0, 0, 0, "The catalog '" + this.PoFile + "' does not exist; check the SundewGetTextPo item that lists it.");
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is SecurityException || exception is NotSupportedException || exception is ArgumentException)
        {
            this.Log.LogError(null, "SGT2009", null, this.PoFile, 0, 0, 0, 0, "The catalog '" + this.PoFile + "' cannot be read: " + exception.Message);
        }

        return null;
    }

    private int Run(byte[] bytes, string arguments, List<string> lines, MemoryStream output)
    {
        var start = new ProcessStartInfo(this.Msgfmt)
        {
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            StandardErrorEncoding = Encoding.UTF8,
            CreateNoWindow = true,
        };
        start.Environment["LC_ALL"] = "C";
        start.Environment.Remove("LANGUAGE");
        Process process;
        try
        {
            lock (this.processLock)
            {
                if (this.isCancelled)
                {
                    return 0;
                }

                process = Start(start);
                this.process = process;
            }
        }
        catch (Win32Exception exception)
        {
            this.Log.LogError(null, "SGT2003", null, this.PoFile, 0, 0, 0, 0, "msgfmt (GNU gettext) could not be started from '" + this.Msgfmt + "' (" + exception.Message + ").");
            return 0;
        }

        try
        {
            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data != null)
                {
                    lock (lines)
                    {
                        lines.Add(e.Data);
                    }
                }
            };
            process.BeginErrorReadLine();
            var standardOutput = process.StandardOutput;
            var standardInput = process.StandardInput;
            var copy = System.Threading.Tasks.Task.Run(() => ReadStandardOutput(standardOutput, output));

            // Written in the background, so the timeout also covers a msgfmt that stops reading stdin without exiting.
            var write = System.Threading.Tasks.Task.Run(() => WriteStandardInput(standardInput, bytes));
            if (!process.WaitForExit(this.Timeout))
            {
                Stop(process);
                WaitForStreams(write, copy);
                if (!this.IsCancelled)
                {
                    this.Log.LogError(null, "SGT2004", null, this.PoFile, 0, 0, 0, 0, "msgfmt -c did not finish within " + (this.Timeout / 1000) + " seconds (" + this.Msgfmt + ").");
                }

                return 0;
            }

            if (this.IsCancelled)
            {
                WaitForStreams(write, copy);
                return 0;
            }

            process.WaitForExit();
            write.Wait();
            copy.Wait();
            return process.ExitCode;
        }
        finally
        {
            lock (this.processLock)
            {
                this.process = null;
            }

            process.Dispose();
        }
    }

    private void Report(MsgfmtOutput output, int exitCode, bool startsWithByteOrderMark)
    {
        foreach (var warning in output.Warnings)
        {
            this.Log.LogMessage(MessageImportance.Low, this.PoFile + "(" + warning.Line + "): msgfmt -c " + warning.Text);
        }

        foreach (var error in output.Errors)
        {
            var hint = startsWithByteOrderMark && error.Line == 1 ? ByteOrderMarkHint : string.Empty;
            this.Log.LogError(null, "SGT2004", null, this.PoFile, error.Line, 0, 0, 0, "msgfmt -c: " + error.Text + hint);
        }

        if (exitCode != 0 && output.Errors.Count == 0)
        {
            this.Log.LogError(null, "SGT2004", null, this.PoFile, 0, 0, 0, 0, "msgfmt -c failed with exit code " + exitCode + (output.Unlocated.Count > 0 ? ": " + string.Join("; ", output.Unlocated) : "."));
        }
        else
        {
            foreach (var text in output.Unlocated)
            {
                this.Log.LogMessage(MessageImportance.Low, this.PoFile + ": msgfmt -c " + text);
            }
        }
    }

    private void ReportFormats(List<KeyValuePair<int, string>> problems)
    {
        // An error where the project treats the warning as one, so the .mo is not written and the next build reports it again. For -warnaserror on
        // the command line MSBuild answers false in an SDK project and makes the warning an error itself, after which the .mo exists.
        var isError = problems.Count > 0 && this.BuildEngine is IBuildEngine8 engine && engine.ShouldTreatWarningAsError(FormatCode);
        foreach (var problem in problems)
        {
            if (isError)
            {
                this.Log.LogError(null, FormatCode, null, this.PoFile, problem.Key, 0, 0, 0, problem.Value);
            }
            else
            {
                this.Log.LogWarning(null, FormatCode, null, this.PoFile, problem.Key, 0, 0, 0, problem.Value);
            }
        }
    }
}
