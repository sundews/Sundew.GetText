// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WriterMatchesMsgcatTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Po;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Extraction;
using Sundew.GetText.Extractor.Gettext;
using Sundew.GetText.Extractor.Po;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// sgx's writer and msgcat of GNU gettext write the same bytes for 500 generated entries that mix characters of many line break classes;
/// a difference names the first entry that differs, which names the class to fix.
/// </summary>
public class WriterMatchesMsgcatTest
{
    private static readonly string[] Pieces =
    {
        "Open", "file", "the", "Gemte", "ændringer", "på", "Größe", "überall", "straße", "漢字", "かな", "カタカナ", "한국어", "문서", "😀", "🚀",
        "e\u0301", "a\u0308b", "value-5", "a-b", "path/to/file", "Why?", "Stop!", "x:y", "a;b", "a,b", "end.", "(group)", "[list]", "{name}",
        "{0}", "{0:N2}", "{count,5}", "{{literal}}", "tab\there", "quote\"d", "back\\slash", "line\nbreak", "\u00A0nbsp", "soft\u00ADhyphen",
        "em\u2014dash", "zw\u200Bsp", "、", "。", "「引用」", "ellipsis\u2026", "±1", "50%", "$5", "naïve", "Supercalifragilisticexpialidocious",
        "averyveryveryveryveryveryveryveryveryveryverylongwordwithoutanybreakopportunityatall", "  ", " ", "-", "/",
        "{0:yyyy-MM-dd HH:mm}", "{0: d}", "{x[0]}", "{0:>5}", "{a.b}", "{0,-5:a b}", "{", "}", "{0:dN}", "{ab!r}", "{0:{1}}",
        "«citat»", "« spaced »", "“quote”", "‘single’", "„low“", "👍🏽", "👩🏽\u200D💻", "a\u2013b", "\u2013", "\u02C8stress", "ｶﾀｶﾅ", "№5",
        "\u22125", "zw\u200B sp", "nel\u0085x", "ls\u2028x", "ps\u2029x", "cr\rx", "bell\a", "「」", "（括弧）", "¥100", "€5",
    };

    [Test]
    [RequiresGettext]
    public async Task Write_When_GeneratedEntries_Then_MsgcatWritesTheSameBytes()
    {
        // SGX_WRITER_FUZZ_SEED runs another seed, to look for differences beyond the fixed one.
        var seed = int.TryParse(Environment.GetEnvironmentVariable("SGX_WRITER_FUZZ_SEED"), out var value) ? value : 20261219;

        await CompareWithMsgcatAsync(Generate(new Random(seed), 500));
    }

    [Test]
    [RequiresGettext]
    public async Task Write_When_ALineBreakEndsALineOfAnyLength_Then_MsgcatWritesTheSameBytes()
    {
        var file = new PoFile(CatalogBuilder.CreateHeader("Ends", "2026-12-19 10:00+0000"));
        foreach (var end in new[] { "x", ";", ");", "!", "-", " ", ".", ",", "%", "/", "\"", "\\", "}", "\u6F22", "\u3002", "\t", "\u2026" })
        {
            foreach (var length in Enumerable.Range(66, 14))
            {
                var text = new string('a', length - 40) + " " + new string('b', 38) + " c" + end + "\n";
                var entry = new PoEntry(null, text, null);
                entry.Translations.Add(text + "\n" + text);
                file.Entries.Add(entry);
            }
        }

        await CompareWithMsgcatAsync(file);
    }

    private static async Task CompareWithMsgcatAsync(PoFile file)
    {
        var tools = RequiresGettextAttribute.Locate() ?? throw new InvalidOperationException("GNU gettext was not found.");
        using var folder = new TempFolder();
        var input = folder.GetPath("in.po");
        var output = folder.GetPath("out.po");
        File.WriteAllBytes(input, PoWriter.GetBytes(file));

        var result = await tools.RunAsync(new ProcessRunner(), "msgcat", new[] { "-o", "out.po", "in.po" }, folder.Path);

        result.ExitCode.Should().Be(0, result.Error);
        var expected = File.ReadAllText(output, new UTF8Encoding(false));
        var actual = File.ReadAllText(input, new UTF8Encoding(false));
        if (actual != expected)
        {
            var expectedEntries = expected.Split("\n\n");
            var actualEntries = actual.Split("\n\n");
            var index = Enumerable.Range(0, Math.Min(expectedEntries.Length, actualEntries.Length)).FirstOrDefault(x => expectedEntries[x] != actualEntries[x]);
            var report = Path.Combine(Path.GetTempPath(), "sgx-tests", "msgcat-mismatch.txt");
            File.WriteAllText(report, "sgx:\n" + actualEntries[index] + "\n\nmsgcat:\n" + expectedEntries[index] + "\n", new UTF8Encoding(false));
            actualEntries[index].Should().Be(expectedEntries[index], "entry " + index + " differs (both are in " + report + ")");
        }

        actual.Should().Be(expected);
    }

    private static PoFile Generate(Random random, int count)
    {
        var file = new PoFile(CatalogBuilder.CreateHeader("Fuzz", "2026-12-19 10:00+0000"));
        var keys = new HashSet<PoKey>();
        while (file.Entries.Count < count)
        {
            var context = random.Next(5) == 0 ? Text(random, 1, 4) : null;
            var id = Text(random, 1, 40);
            if (!keys.Add(new PoKey(context, id)))
            {
                continue;
            }

            var isPlural = random.Next(6) == 0;
            var entry = new PoEntry(context, id, isPlural ? Text(random, 1, 40) : null);
            if (random.Next(4) == 0)
            {
                entry.ExtractedComments.Add("TRANSLATORS: " + Text(random, 1, 30).Replace("\n", " ", StringComparison.Ordinal));
            }

            if (random.Next(2) == 0)
            {
                // Paths with spaces are wrapped in U+2068 and U+2069; lines are filled by UTF-8 bytes.
                var folderName = random.Next(4) switch { 0 => "Sub Folder", 1 => "Écrans", 2 => "表示", _ => "Views" };
                entry.References.Add("../" + folderName + "/View" + random.Next(100) + ".xaml:" + random.Next(1, 999));
            }

            if (random.Next(3) == 0)
            {
                entry.Flags.Add(random.Next(2) == 0 ? PoFlags.PythonBraceFormat : PoFlags.CSharpFormat);
                if (random.Next(4) == 0)
                {
                    // Both flags: gettext wraps by the first in its order (python-brace).
                    entry.Flags.Add(entry.Flags[entry.Flags.Count - 1] == PoFlags.CSharpFormat ? PoFlags.PythonBraceFormat : PoFlags.CSharpFormat);
                }
            }

            var translated = random.Next(2) == 0;
            for (var form = 0; form < (isPlural ? 2 : 1); form++)
            {
                entry.Translations.Add(translated ? Text(random, 1, 40) : string.Empty);
            }

            if (translated && random.Next(4) == 0)
            {
                entry.Flags.Insert(0, PoEntry.FuzzyFlag);
                entry.PreviousId = Text(random, 1, 20);
            }

            entry.IsObsolete = random.Next(15) == 0;
            file.Entries.Add(entry);
        }

        // Obsolete entries come last, as msgcat writes them.
        var ordered = file.Entries.OrderBy(x => x.IsObsolete).ToList();
        file.Entries.Clear();
        file.Entries.AddRange(ordered);
        return file;
    }

    private static string Text(Random random, int minimum, int maximum)
    {
        var count = random.Next(minimum, maximum + 1);
        var builder = new StringBuilder();
        for (var index = 0; index < count; index++)
        {
            if (index > 0)
            {
                builder.Append(random.Next(8) == 0 ? string.Empty : " ");
            }

            builder.Append(Pieces[random.Next(Pieces.Length)]);
        }

        return builder.ToString();
    }
}
