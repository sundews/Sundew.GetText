// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MsgfmtOutput.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.BuildTask;

using System;
using System.Collections.Generic;

/// <summary>
/// What msgfmt -c wrote to stderr while it read the .po from stdin: the errors and warnings at a line of the .po, and the rest.
/// </summary>
internal sealed class MsgfmtOutput
{
    private const string Stdin = "<stdin>:";

    private MsgfmtOutput(IReadOnlyList<MsgfmtMessage> errors, IReadOnlyList<MsgfmtMessage> warnings, IReadOnlyList<string> unlocated)
    {
        this.Errors = errors;
        this.Warnings = warnings;
        this.Unlocated = unlocated;
    }

    /// <summary>
    /// Gets the errors at a line of the .po, in the order msgfmt wrote them; a message split over two lines is one error.
    /// </summary>
    public IReadOnlyList<MsgfmtMessage> Errors { get; }

    /// <summary>
    /// Gets the warnings at a line of the .po, such as missing header fields; their text starts with "warning: ".
    /// </summary>
    public IReadOnlyList<MsgfmtMessage> Warnings { get; }

    /// <summary>
    /// Gets the lines without a line of the .po, without the tool's name and "&lt;stdin&gt;: ", and without its "found n fatal errors".
    /// </summary>
    public IReadOnlyList<string> Unlocated { get; }

    /// <summary>
    /// Reads the lines msgfmt wrote to stderr.
    /// </summary>
    /// <param name="lines">The lines.</param>
    /// <returns>The errors, warnings and other lines.</returns>
    public static MsgfmtOutput Parse(IEnumerable<string> lines)
    {
        // "<stdin>:<line>[:<column>]: <message>"; msgfmt splits some errors in two: "nplurals = 3..." and "...but some messages have only 2".
        var located = new List<MsgfmtMessage>();
        var warnings = new List<MsgfmtMessage>();
        var unlocated = new List<string>();
        foreach (var line in lines)
        {
            var rest = line.StartsWith(Stdin, StringComparison.Ordinal) ? line.Substring(Stdin.Length) : null;
            var end = rest == null ? -1 : rest.IndexOf(": ", StringComparison.Ordinal);
            if (rest != null && end > 0 && int.TryParse(rest.Substring(0, end).Split(':')[0], out var number))
            {
                var message = rest.Substring(end + 2);
                if (message.StartsWith("warning: ", StringComparison.Ordinal))
                {
                    warnings.Add(new MsgfmtMessage(number, message));
                }
                else
                {
                    located.Add(new MsgfmtMessage(number, message));
                }

                continue;
            }

            // "<msgfmt>: <stdin>: message", its indented continuation lines, and "<msgfmt>: found 1 fatal error".
            var text = line.Trim();
            var tool = text.IndexOf("msgfmt.exe: ", StringComparison.OrdinalIgnoreCase);
            var toolLength = "msgfmt.exe: ".Length;
            if (tool < 0)
            {
                tool = text.IndexOf("msgfmt: ", StringComparison.OrdinalIgnoreCase);
                toolLength = "msgfmt: ".Length;
            }

            text = tool >= 0 ? text.Substring(tool + toolLength) : text;
            text = text.StartsWith("<stdin>: ", StringComparison.Ordinal) ? text.Substring("<stdin>: ".Length) : text;
            if (text.Length > 0 && !(text.StartsWith("found ", StringComparison.Ordinal) && text.Contains("fatal error")))
            {
                unlocated.Add(text);
            }
        }

        var errors = new List<MsgfmtMessage>();
        for (var index = 0; index < located.Count; index++)
        {
            var number = located[index].Line;
            var message = located[index].Text;
            if (message.EndsWith("...", StringComparison.Ordinal) && index + 1 < located.Count && located[index + 1].Text.StartsWith("...", StringComparison.Ordinal))
            {
                // One error, at the later line (the entry, not the header; the duplicate, not the first definition).
                var other = located[++index].Line;
                message = message + " " + located[index].Text + " (see also line " + Math.Min(number, other) + ")";
                number = Math.Max(number, other);
            }

            errors.Add(new MsgfmtMessage(number, message));
        }

        return new MsgfmtOutput(errors, warnings, unlocated);
    }
}
