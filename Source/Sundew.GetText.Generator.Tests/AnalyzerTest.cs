// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AnalyzerTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests;

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The analyzer rules SGT0001 to SGT0011: one or more positive and negative cases per rule; SGT0004, SGT0005, SGT0008 and
/// SGT0009 read the compiler's texts and apply the runtime's msgid rule.
/// </summary>
public class AnalyzerTest
{
    private const string Template = """
        namespace Probe;

        using System;
        using System.Collections.Generic;
        using System.Linq;
        using Sundew.GetText;

        public static class Usage
        {
            private const string Constant = "Open";

            public static object Run(string name, long n, bool flag, string[] keys, LocalizableText[] colors, int i, LocalizationManager manager, Catalog catalog, List<int> items)
            {
                BODY
            }
        }
        """;

    private const string MemberTemplate = """
        namespace Probe;

        using System.Collections.Generic;
        using Sundew.GetText;

        public class Base
        {
            public static int Shared => 1;

            public virtual string Name => "base";

            public virtual string Title => "title";

            public string Plain => "plain";
        }

        public class Holder : Base
        {
            private readonly long n = 3;
            private readonly int x = 1;
            private readonly List<int> items = new List<int>();

            public override string Name => "holder";

            public object Run(PARAMETERS)
            {
                BODY
            }
        }
        """;

    [Test]
    [Arguments("return L(name);", "SGT0001")]
    [Arguments("return L(name.Trim());", "SGT0001")]
    [Arguments("return L($\"Hello {name}\" + \"!\");", "SGT0001")]
    [Arguments("return L(flag ? \"a\" : \"b\");", "SGT0001")]
    [Arguments("return LC($\"Menu{n}\", \"Open\");", "SGT0001")]
    [Arguments("return LC(name, \"Open\");", "SGT0001")]
    [Arguments("LocalizeFormat format = $\"Hello {name}\"; return L(format);", "SGT0001")]
    [Arguments("return L(null!);", "SGT0001")]
    [Arguments("return Localizable(name);", "SGT0001")]
    [Arguments("return LN(name, $\"{n} files\", n);", "SGT0001")]
    [Arguments("return For(manager).L(name);", "SGT0001")]
    [Arguments("return Texts.L(name);", "SGT0001")]
    [Arguments("return L(\"Open\");", "")]
    [Arguments("return L(Constant);", "")]
    [Arguments("return L(\"Op\" + \"en\");", "")]
    [Arguments("return L($\"Nested {\"constant\"} text\");", "SGT0010")]
    [Arguments("return L($\"Hello {name}\");", "")]
    [Arguments("return L(colors[i]);", "")]
    [Arguments("return LC(\"Menu\", $\"Open {name}\");", "")]
    [Arguments("return For(manager).LC(\"Menu\", \"Open\");", "")]
    [Arguments("return manager.Text(\"Domain\", name);", "")]
    [Arguments("return manager.GetString(\"Domain\", name);", "")]
    [Arguments("return catalog.GetString(name);", "")]
    [Arguments("return keys.Select(L).ToList();", "SGT0002")]
    [Arguments("Func<string, LocalizedText> translate = L; return translate;", "SGT0002")]
    [Arguments("Func<string, LocalizableText> mark = Localizable; return mark;", "SGT0002")]
    [Arguments("Func<string, LocalizedText> translate = For(manager).L; return translate;", "SGT0002")]
    [Arguments("Func<string, string> translate = x => manager.GetString(\"Domain\", x); return translate;", "")]
    [Arguments("return LN(\"{0} of {1}\", \"{0} of {1}s\", n);", "SGT0003,SGT0003")]
    [Arguments("return LN(\"a {\", \"b\", n);", "SGT0003")]
    [Arguments("return LNC(\"Disk\", \"{1} file\", $\"{n} files\", n);", "SGT0003")]
    [Arguments("return L(\"Use {x}\");", "")]
    [Arguments("return LN(\"{0} file\", \"{0} files\", n);", "")]
    [Arguments("return LN(\"One file\", $\"{n} files in {name}\", n);", "")]
    [Arguments("return LN($\"{name} file\", $\"{name} files\", n);", "SGT0004")]
    [Arguments("return LN($\"{n} file\", $\"{n} files\", n);", "")]
    [Arguments("return LN($\"{n} file\", $\"{n} files\", (n));", "")]
    [Arguments("return LN($\"one file for {name}\", $\"{n} files for {name}\", n);", "")]
    [Arguments("return LN($\"{name} file\", $\"{n} files\", n);", "SGT0005")]
    [Arguments("return LN($\"{name} has one file\", $\"{name} has {n} files\", n);", "")]
    [Arguments("return For(manager).LN($\"{name} file\", $\"{name} files\", n);", "SGT0004")]
    [Arguments("return LN($\"{(n)} file\", $\"{(n)} files\", n);", "")]
    [Arguments("return LN($\"{(long)n} file\", $\"{(long)n} files\", n);", "")]
    [Arguments("return LN($\"{n} file\", $\"{n} files\", (long)n);", "")]
    [Arguments("return LN($\"{n + 0} file\", $\"{n + 0} files\", n);", "SGT0008,SGT0004")]
    [Arguments("return LN($\"{(double)n} file\", $\"{(double)n} files\", n);", "SGT0008,SGT0004")]
    [Arguments("return LN($\"{items.Count} file\", $\"{items . Count} files\", items.Count);", "")]
    [Arguments("return LN($\"{n} file\", $\"{n} of {n} files\", n);", "")]
    [Arguments("return LN($\"{name} file\", $\"{name} files\", n, \"name\");", "SGT0011")]
    [Arguments("return LN($\"{name} file\", $\"{name} files\", n, name);", "SGT0011")]
    [Arguments("return For(manager).LN($\"{n} file\", $\"{n} files\", n);", "")]
    [Arguments("return LN($\"{(name)} has one file\", $\"{name} has {n} files\", n);", "")]
    [Arguments("return LNC(\"Disk\", $\"{name} file\", $\"{name} files\", n);", "SGT0004")]
    [Arguments("return LN(\"One file\", $\"{n} files in {name}\", checked(n));", "")]
    [Arguments("return LN($\"{@n} file\", $\"{@n} files\", n);", "")]
    [Arguments("return LN($\"{n} file\", $\"{n} files\", @n);", "")]
    [Arguments("return LN($\"{- -n} file\", $\"{- -n} files\", --n);", "SGT0008,SGT0004")]
    [Arguments("return L($\"Hello {name}\" + name);", "SGT0001")]
    [Arguments("return L(name + $\"Hello {name}\");", "SGT0001")]
    [Arguments("return L(flag ? $\"{name} yes\" : $\"{n} no\");", "SGT0001")]
    [Arguments("return LC(\"Menu\", flag ? $\"{name} yes\" : $\"{n} no\");", "SGT0001")]
    [Arguments("return LN(\"One file\", $\"{n} files\" + name, n);", "SGT0001")]
    [Arguments("return LN(\"One file\", flag ? $\"{n} files\" : $\"{n} more files\", n);", "SGT0001")]
    [Arguments("return For(manager).L($\"Hello {name}\" + name);", "SGT0001")]
    [Arguments("return L($\"Hello {name}\" + $\"!\");", "")]
    [Arguments("return L(($\"Hello {name}\"));", "")]
    [Arguments("return L($\"{Constant} files\");", "SGT0010")]
    [Arguments("return L(\"Op\" + $\"en\");", "SGT0010")]
    [Arguments("return LC(\"Menu\", $\"{nameof(name)} files\");", "SGT0010")]
    [Arguments("return LC($\"{Constant}\", \"Open\");", "")]
    [Arguments("return LN(\"One file\", $\"{Constant} files\", n);", "SGT0010")]
    [Arguments("return For(manager).L($\"{Constant} files\");", "SGT0010")]
    [Arguments("return Localizable($\"{Constant} files\");", "")]
    [Arguments("return L($\"{name.Trim()} files\");", "SGT0008")]
    [Arguments("return L($\"{i + 1} of {n}\");", "SGT0008")]
    [Arguments("return L($\"{items[0]} items\");", "SGT0008")]
    [Arguments("return L($\"{(object)name} files\");", "SGT0008")]
    [Arguments("return L($\"{flag} and {default(int)}\");", "SGT0008")]
    [Arguments("return L($\"{i + 1} and {i + 1}\");", "SGT0008,SGT0008")]
    [Arguments("return L($\"{i++} then {i++}\");", "SGT0008,SGT0008")]
    [Arguments("return LN($\"{Math.Abs(n)} file\", $\"{Math.Abs(n)} files\", Math.Abs(n));", "SGT0008")]
    [Arguments("return For(manager).L($\"{i + 1} files\");", "SGT0008")]
    [Arguments("return LC(\"Menu\", $\"{i + 1} files\");", "SGT0008")]
    [Arguments("return L($\"{name.Length} and {i}\");", "")]
    [Arguments("return L($\"{name!} files\");", "")]
    [Arguments("return L($\"{(int)n} files\");", "")]
    [Arguments("return L($\"{items . Count} and {items.Count}\");", "")]
    [Arguments("return L($\"{i} and {@i}\");", "")]
    [Arguments("return L($\"{i} and {(int)i}\");", "SGT0009")]
    [Arguments("return L($\"{(int)i} and {(int)i}\");", "")]
    [Arguments("return LN($\"{(int)n} file\", $\"{n} files\", n);", "SGT0005,SGT0009")]
    [Arguments("return L($\"{i,5:N0} and {i,5:N0}\");", "")]
    [Arguments("return L($\"{i} and {i:N0}\");", "SGT0009")]
    [Arguments("return L($\"{i,5} and {i}\");", "SGT0009")]
    [Arguments("return L($\"{items?.Count} and {items.Count}\");", "")]
    [Arguments("return L($\"{name!} and {name} and {(name)}\");", "")]
    [Arguments("return L($\"{(int)i} and {(long)i}\");", "SGT0009")]
    [Arguments("return L($\"{(long)(int)i} and {(long)(int)i}\");", "")]
    [Arguments("return LN($\"{n!} file\", $\"{n} files\", n);", "")]
    [Arguments("return LN($\"{n} file\", $\"{n} files\", n!);", "")]
    [Arguments("return L($\"{i:N0} and {i} and {i}\");", "SGT0009")]
    [Arguments("return LN($\"{n} file\", $\"{n:N0} files\", n);", "SGT0005,SGT0009")]
    [Arguments("return LN($\"{name} has one file\", $\"{n} files of {name}\", n);", "")]
    [Arguments("return LN($\"{n} file for {name} and {name}\", $\"{n} files for {name}\", n);", "")]
    [Arguments("return LN($\"{i} file\", $\"{n} files\", n);", "SGT0005")]
    [Arguments("return LN(\"{name} has one file\", $\"{name} has {n} files\", n);", "")]
    [Arguments("return LN(\"{0} has one file\", $\"{name} has {n} files\", n);", "")]
    [Arguments("return LN(\"{1} has one file\", $\"{name} has {n} files\", n);", "")]
    [Arguments("return LN(\"{2} has one file\", $\"{name} has {n} files\", n);", "SGT0003")]
    [Arguments("return LN(\"{x} has one file\", $\"{name} has {n} files\", n);", "SGT0003")]
    [Arguments("return LN(\"{0} file\", $\"{i + 1} files\", n);", "SGT0008,SGT0004")]
    [Arguments("return LN(\"{1} file\", $\"{n} of {n} files\", n);", "SGT0003")]
    [Arguments("return LN($\"{n} of {i} file\", $\"{n} of {i} files\", n);", "")]
    [Arguments("return LN($\"{n} file\", $\"{n} files\", n + 0);", "SGT0004")]
    public async Task Analyze_When_Called_Then_ExpectedDiagnostics(string body, string expected)
    {
        var diagnostics = await AnalyzeAsync(Template.Replace("BODY", body));

        diagnostics.Select(x => x.Id).Should().Equal(expected.Length == 0 ? [] : expected.Split(','));
    }

    [Test]
    public async Task Analyze_When_APluralHasAPlaceholderWithoutAValue_Then_ItIsAnErrorAndTheOtherRulesKeepTheirSeverity()
    {
        var diagnostics = await AnalyzeAsync(Template.Replace("BODY", "LN(\"{0} file\", \"{0} of {1} files\", n); LN(\"{x} file\", $\"{n} files\", n); L(name); L($\"{i + 1} files\"); return LN($\"{name} file\", $\"{n} files\", n);"));

        diagnostics.Select(x => x.Id + ":" + x.Severity + ":" + x.DefaultSeverity).Should().Equal(
            "SGT0003:Error:Error",
            "SGT0003:Error:Error",
            "SGT0001:Warning:Warning",
            "SGT0008:Warning:Warning",
            "SGT0005:Warning:Warning");
        diagnostics[0].GetMessage(CultureInfo.InvariantCulture).Should().Be("'pluralText' \"{0} of {1} files\" is always formatted with 1 argument(s): placeholder {1} has no argument");
    }

    [Test]
    [Arguments("{0} files")]
    [Arguments("{0,5} files")]
    [Arguments("{0, -5 :N0} files")]
    [Arguments("{0 } files")]
    [Arguments("{0:0;-0;none} files")]
    [Arguments("{0:N0}{0} {{0}} {{1}} {{x}} files")]
    [Arguments("{{{0}}} files")]
    [Arguments("{{{{1}}}} files")]
    [Arguments("{{1}} files")]
    [Arguments("many files")]
    [Arguments("")]
    [Arguments("{1} files")]
    [Arguments("{{{1}}} files")]
    [Arguments("{0} of {1:N0} files")]
    [Arguments("{n} files")]
    [Arguments("{} files")]
    [Arguments("{ 0} files")]
    [Arguments("{0 files")]
    [Arguments("0} files")]
    [Arguments("{0}} files")]
    [Arguments("{0,x} files")]
    [Arguments("{-1} files")]
    public async Task Analyze_When_APluralIsConstant_Then_Sgt0003IsReportedExactlyWhenTheRuntimeCannotFormatIt(string text)
    {
        var literal = SymbolDisplay.FormatLiteral(text, true);
        var canBeFormatted = true;
        try
        {
            _ = string.Format(CultureInfo.InvariantCulture, text, 2L);
        }
        catch (FormatException)
        {
            canBeFormatted = false;
        }

        var inCall = await AnalyzeAsync(Template.Replace("BODY", "return LN(\"One file\", " + literal + ", n);"));
        var inConstants = await AnalyzeAsync(Template.Replace("BODY", "const string One = " + literal + "; const string Many = \"\" + One; return LNC(\"Disk\", One, Many, n);"));

        var shown = new LocalizationManager(CultureInfo.InvariantCulture).Plural("Domain", "One file", text, 2).Text;
        shown.Should().Be(canBeFormatted ? string.Format(CultureInfo.InvariantCulture, text, 2L) : text);
        inCall.Select(x => x.Id).Should().Equal(canBeFormatted ? [] : ["SGT0003"]);
        inConstants.Select(x => x.Id).Should().Equal(canBeFormatted ? [] : ["SGT0003", "SGT0003"]);
    }

    [Test]
    [Arguments("return LN($\"one {{x}} file\", $\"many {{x}} files\", n);", "SGT0010,SGT0010")]
    [Arguments("return LN($\"one {{x}} file\", $\"{n} files\", n);", "SGT0010")]
    [Arguments("return LN($\"{{1}} file\", $\"{{1}} of {n} files\", n);", "SGT0010")]
    [Arguments("return LN($\"{n} {{x}} file\", $\"{n} {{x}} files\", n);", "")]
    [Arguments("const string One = $\"one {{x}} file\"; return LN(One, $\"{n} files\", n);", "")]
    [Arguments("const string One = \"{x} file\"; return LN(One, $\"{n} files\", n);", "SGT0003")]
    [Arguments("LocalizeFormat many = $\"{name} has {n} files\"; return LN(\"{name} has one file\", many, n);", "SGT0001")]
    [Arguments("var many = \"{0} files\"; return LN(\"{name} has one file\", many, n);", "SGT0003,SGT0001")]
    [Arguments("return LN(\"{n,5:N0} file\", $\"{n,5:N0} files\", n);", "")]
    [Arguments("return LN(\"{0:N0} file\", $\"{n:N0} files\", n);", "")]
    [Arguments("return LN(\"{items.Count} file\", $\"{items.Count} files\", items.Count);", "")]
    [Arguments("dynamic d = 5; return LN(\"{0} file {n}\", $\"{d} files {n}\", n);", "")]
    [Arguments("return string.Format(LN(\"{0} of {1} file\", \"{0} of {1} files\", n), n, i);", "")]
    [Arguments("return string.Format(CultureInfo.InvariantCulture, LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text, n, i);", "")]
    [Arguments("return string.Format(LN(\"{0} of {1} file\", \"{0} of {1} files\", n).ToString(), n, i);", "")]
    [Arguments("var format = LN(\"{0} of {1} file\", \"{0} of {1} files\", n); return string.Format(format, n, i);", "")]
    [Arguments("string format = LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text; return string.Format(format, n, i);", "")]
    [Arguments("return LN(\"{name} has one file\", \"{name} has files\", n).Text.Replace(\"{name}\", name);", "")]
    [Arguments("var format = LN(\"{0} of {1} file\", \"{0} of {1} files\", n); return string.Format(\"{0}: {1}\", name, format);", "SGT0003,SGT0003")]
    [Arguments("return string.Concat(LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text, name);", "SGT0003,SGT0003")]
    [Arguments("string format; format = LN(\"{0} of {1} file\", \"{0} of {1} files\", n); return string.Format(format, n, i);", "")]
    [Arguments("string? format = null; if (flag) { format = LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text; } return string.Format(format ?? name, n, i);", "")]
    [Arguments("string? format = null; format ??= LN(\"{0} of {1} file\", \"{0} of {1} files\", n); return string.Format(format, n, i);", "")]
    [Arguments("string format; return string.Format(format = LN(\"{0} of {1} file\", \"{0} of {1} files\", n), n, i);", "")]
    [Arguments("var format = \"- \"; format += LN(\"{0} of {1} file\", \"{0} of {1} files\", n); return string.Format(format, n, i);", "")]
    [Arguments("var first = LN(\"{0} of {1} file\", \"{0} of {1} files\", n); var second = first.Text; var third = second; return string.Format(third, n, i);", "")]
    [Arguments("name = LN(\"{0} of {1} file\", \"{0} of {1} files\", n); return string.Format(name, n, i);", "")]
    [Arguments("return string.Format(i switch { 1 => LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text, _ => name }, n, i);", "")]
    [Arguments("return string.Format(flag ? LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text : name, n, i);", "")]
    [Arguments("return string.Format(LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text.Trim().ToUpperInvariant(), n, i);", "")]
    [Arguments("return string.Format(\"- \" + LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text, n, i);", "")]
    [Arguments("return string.Format($\"- {LN(\"{0} of {1} file\", \"{0} of {1} files\", n)}\", n, i);", "")]
    [Arguments("return string.Format(string.Concat(\"- \", LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text), n, i);", "")]
    [Arguments("return LN(\"{0} of {1} file\", \"{0} of {1} files\", n)?.Text?.Trim()?.Replace(\"{1}\", name)!;", "")]
    [Arguments("string Fill(string template, params object[] args) => string.Format(template, args); return Fill(LN(\"{0} of {1} file\", \"{0} of {1} files\", n), n, i);", "")]
    [Arguments("void Write(string template, params object[] args) => Console.WriteLine(template, args); Write(LN(\"{0} of {1} file\", \"{0} of {1} files\", n), n, i); return n;", "")]
    [Arguments("return System.Text.RegularExpressions.Regex.Replace(LN(\"{0} of {1} file\", \"{0} of {1} files\", n), @\"\\{1\\}\", name);", "")]
    [Arguments("return new System.Text.RegularExpressions.Regex(@\"\\{1\\}\").Replace(LN(\"{0} of {1} file\", \"{0} of {1} files\", n), name);", "")]
    [Arguments("return new System.Text.StringBuilder(LN(\"{0} of {1} file\", \"{0} of {1} files\", n)).Replace(\"{1}\", name).ToString();", "")]
    [Arguments("var builder = new System.Text.StringBuilder(LN(\"{0} of {1} file\", \"{0} of {1} files\", n)); builder.Replace(\"{1}\", name); return builder.ToString();", "")]
    [Arguments("var builder = new System.Text.StringBuilder(); builder.Append(\"- \").Append(LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text); builder.Replace(\"{1}\", name); return builder.ToString();", "")]
    [Arguments("string format; format = LN(\"{0} of {1} file\", \"{0} of {1} files\", n); return format;", "SGT0003,SGT0003")]
    [Arguments("string format; format = LN(\"{0} of {1} file\", \"{0} of {1} files\", n); format = format.Trim(); return format;", "SGT0003,SGT0003")]
    [Arguments("string format = LN(\"{0} of {1} file\", \"{0} of {1} files\", n); format = \"{0}\"; return format + name;", "SGT0003,SGT0003")]
    [Arguments("return LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text switch { \"\" => string.Format(\"{0}\", n), _ => name };", "SGT0003,SGT0003")]
    [Arguments("return string.Format(LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text.Length > 9 ? \"{0}\" : \"{0}!\", n);", "SGT0003,SGT0003")]
    [Arguments("return string.Format(\"{0}\", string.IsNullOrEmpty(LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text));", "SGT0003,SGT0003")]
    [Arguments("return LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text.Trim() + name.Replace(\"a\", \"b\");", "SGT0003,SGT0003")]
    [Arguments("return \"- \" + LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text;", "SGT0003,SGT0003")]
    [Arguments("return $\"- {LN(\"{0} of {1} file\", \"{0} of {1} files\", n)}\";", "SGT0003,SGT0003")]
    [Arguments("string Show(string text, int width) => text.PadLeft(width); return Show(LN(\"{0} of {1} file\", \"{0} of {1} files\", n), 9);", "SGT0003,SGT0003")]
    [Arguments("return System.Text.RegularExpressions.Regex.Replace(name, \"a\", LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text);", "SGT0003,SGT0003")]
    [Arguments("var builder = new System.Text.StringBuilder(); builder.Append(LN(\"{0} of {1} file\", \"{0} of {1} files\", n).Text); builder.Append(name); return builder.ToString();", "SGT0003,SGT0003")]
    public async Task Analyze_When_APluralMayBeRightAsItIs_Then_Sgt0003IsNotReported(string body, string expected)
    {
        var diagnostics = await AnalyzeAsync(Template.Replace("using System.Linq;", "using System.Linq;\n    using System.Globalization;").Replace("BODY", body));

        diagnostics.Select(x => x.Id).Should().Equal(expected.Length == 0 ? [] : expected.Split(','));
    }

    [Test]
    [Arguments(63, "")]
    [Arguments(64, "SGT0004")]
    public async Task Analyze_When_TheCountIsOnlyAnArgumentAfterOthers_Then_Sgt0004OnlyPastThe64thArgument(int holesBefore, string expected)
    {
        // LocalizedPlural.Count replaces only count arguments among the first 64, so a count that is only the 65th argument links nothing.
        // A hole written like an earlier one is the same argument, so the holes before the count are all different.
        var before = string.Concat(Enumerable.Range(0, holesBefore).Select(x => "{i + " + x.ToString(CultureInfo.InvariantCulture) + "}"));
        var body = "return LN($\"" + before + "{n} file\", $\"" + before + "{n} files\", n);";

        var diagnostics = await AnalyzeAsync(Template.Replace("BODY", body));

        diagnostics.Select(x => x.Id).Where(x => x != "SGT0008").Should().Equal(expected.Length == 0 ? [] : expected.Split(','));
        diagnostics.Count(x => x.Id == "SGT0008").Should().Be(holesBefore);
        if (expected.Length != 0)
        {
            // The count is written like a hole, so the message says that it is too late, not that it is missing.
            diagnostics.Single(x => x.Id == "SGT0004").GetMessage(CultureInfo.InvariantCulture).Should()
                .Be("'n' is written like the plural's argument 65, but only the first 64 arguments follow Count, so setting Count changes the form but not the number shown; write the count's hole among the first 64 distinct values");
        }
    }

    [Test]
    [Arguments("return L($\"{i + 1} of {n}\");", "SGT0008", "The hole {i + 1} is not a name path, so translators see it as {0} in the msgid \"{0} of {n}\";")]
    [Arguments("return LN($\"{n} of {Math.Abs(i)} file\", $\"{n} of {Math.Abs(i)} files\", n);", "SGT0008", "translators see it as {1} in the msgid \"{n} of {1} files\"")]
    [Arguments("return L($\"{i} and {i:N0}\");", "SGT0009", "The hole {i:N0} would be named 'i', but the earlier hole {i} has that name with another alignment or format, so translators see it as {1} in the msgid \"{i} and {1}\";")]
    [Arguments("return LN($\"{name} file\", $\"{n} files\", n);", "SGT0005", "The singular has {name}, which the plural [{n}] does not have")]
    [Arguments("return LN($\"{n} file\", $\"{n,3} files\", n);", "SGT0005", "The singular has {n}, which the plural [{n,3}] does not have")]
    [Arguments("return L($\"{Constant} files\");", "SGT0010", "'text' of 'L' is a constant interpolated string, which binds the string overload: its msgid is the constant \"Open files\"")]
    [Arguments("return L($\"{nameof(name)} and {i}\");", "SGT0008", "The hole {nameof(name)} is not a name path, so translators see it as {0} in the msgid \"{0} and {i}\"; it is a constant: write its text in the string")]
    [Arguments("return L($$\"\"\"{{i + 1}} files\"\"\");", "SGT0008", "The hole {i + 1} is not a name path, so translators see it as {0} in the msgid \"{0} files\"; assign the value to a local variable")]
    [Arguments("return L($\"{i} and {(int)i}\");", "SGT0009", "The hole {(int)i} would be named 'i', but the earlier hole {i} has that name without the cast (int), which can give another value than 'i', so translators see it as {1} in the msgid \"{i} and {1}\"; assign the cast value to a local variable with a meaningful name and write that in the text")]
    [Arguments("return L($\"{(int)i} and {i}\");", "SGT0009", "The hole {i} would be named 'i', but the earlier hole {(int)i} has that name with the cast (int), which can give another value than 'i', so translators see it as {1}")]
    [Arguments("return L($\"{(int)i} and {(long)i}\");", "SGT0009", "has that name with the cast (int) instead of (long), and a cast can give another value than 'i'")]
    [Arguments("return L($\"{i,5} and {i,5:N0}\");", "SGT0009", "The hole {i,5:N0} would be named 'i', but the earlier hole {i,5} has that name with another alignment or format")]
    [Arguments("return LN($\"{name} file\", $\"{name} files\", n);", "SGT0004", "'n' is not written like any hole of the plural")]
    [Arguments("return LN(\"{x} file\", $\"{n} files in {name}\", n);", "SGT0003", "'text' \"{x} file\" is always formatted with 2 argument(s): it has malformed braces or a hole that is not one of the plural's arguments (n, name)")]
    public async Task Analyze_When_Reported_Then_TheMessageShowsTheRuntimesNames(string body, string id, string expectedPart)
    {
        var diagnostics = await AnalyzeAsync(Template.Replace("BODY", body));

        diagnostics.Where(x => x.Id == id).Select(x => x.GetMessage(CultureInfo.InvariantCulture)).Should().ContainSingle().Which.Should().Contain(expectedPart);
    }

    [Test]
    [Arguments("long n", "return L($\"{this.n} and {n}\");", "SGT0009", "The hole {n} has the name 'n' of the earlier hole {this.n} but refers to another value (the parameter 'n', not the field 'Holder.n'), so it shows the earlier hole's value as the one argument {n} in the msgid \"{n} and {n}\"; assign one of the values to a local variable with a name of its own and write that in the text")]
    [Arguments("", "var x = 2; return L($\"{x} and {this.x} and {this.x!}\");", "SGT0009", "The hole {this.x} has the name 'x' of the earlier hole {x} but refers to another value (the field 'Holder.x', not the local 'x')")]
    [Arguments("", "return L($\"{base.Name} and {Name}\");", "SGT0009", "The hole {Name} has the name 'Name' of the earlier hole {base.Name} but refers to another value (the property 'Holder.Name', not the property 'Base.Name')")]
    [Arguments("", "return L($\"{Title} and {base.Title}\");", "SGT0009", "(base. reads the property 'Base.Title' without virtual dispatch, so an override can give another value)")]
    [Arguments("long n", "return LN($\"{this.n} file\", $\"{this.n} files\", n);", "SGT0004", "'n' is written like the hole {this.n} but refers to another value (the parameter 'n', not the field 'Holder.n'), so the form follows the count while the text shows the hole's value until Count is set")]
    [Arguments("long n", "return LN($\"{this.n} file\", $\"{n} files\", n);", "SGT0009", "The hole {this.n} has the name 'n' of the earlier hole {n} but refers to another value (the field 'Holder.n', not the parameter 'n'), so it shows the earlier hole's value as the one argument {n} in the msgid \"{n} file\"")]
    [Arguments("", "var x = 2; return L($\"{this?.x} and {x}\");", "SGT0009", "The hole {x} has the name 'x' of the earlier hole {this?.x} but refers to another value (the local 'x', not the field 'Holder.x')")]
    [Arguments("long n", "return LN($\"{this?.n} file\", $\"{this?.n} files\", n);", "SGT0004", "'n' is written like the hole {this?.n} but refers to another value (the parameter 'n', not the field 'Holder.n')")]
    [Arguments("long n", "dynamic d = new { n = 9 }; return L($\"{this.n} and {n} and {d.n}\");", "SGT0009", "The hole {n} has the name 'n' of the earlier hole {this.n} but refers to another value (the parameter 'n', not the field 'Holder.n'), so it shows the earlier hole's value as the one argument {n} in the msgid \"{n} and {n} and {1}\"")]
    [Arguments("long n", "dynamic d = 9; return LN($\"{this.n} file\", $\"{d,5:N0} {this.n} files\", n);", "SGT0004", "'n' is written like the hole {this.n} but refers to another value (the parameter 'n', not the field 'Holder.n')")]
    public async Task Analyze_When_HolesJoinedByNameBindDifferentValues_Then_TheyAreReported(string parameters, string body, string id, string expectedPart)
    {
        // The runtime joins holes, and the count, by name; the analyzer checks that they bind the same value.
        var diagnostics = await AnalyzeAsync(MemberTemplate.Replace("PARAMETERS", parameters).Replace("BODY", body));

        diagnostics.Select(x => x.Id).Should().Equal(id);
        diagnostics[0].GetMessage(CultureInfo.InvariantCulture).Should().Contain(expectedPart);
    }

    [Test]
    [Arguments("", "return L($\"{this.x} and {x}\");")]
    [Arguments("", "return L($\"{this.x} and {x!} and {(x)}\");")]
    [Arguments("", "return L($\"{this.items?.Count} and {items.Count}\");")]
    [Arguments("", "return L($\"{base.Plain} and {this.Plain} and {Plain}\");")]
    [Arguments("", "return L($\"{Base.Shared} and {Shared}\");")]
    [Arguments("", "return L($\"{this.Name} and {Name}\");")]
    [Arguments("", "return LN($\"{this.n} file\", $\"{this.n} files\", n);")]
    [Arguments("", "return LN($\"{n} file\", $\"{this.n} files\", (int)this.n);")]
    [Arguments("long n", "return LN($\"{n} file\", $\"{n} files\", n);")]
    [Arguments("", "return L($\"{this?.x} and {x}\");")]
    [Arguments("", "return LN($\"{this?.n} file\", $\"{this?.n} files\", n);")]
    [Arguments("", "dynamic d = 1; return L($\"{this.x} and {x} and {d,5:N0}\");")]
    public async Task Analyze_When_HolesJoinedByNameBindTheSameValue_Then_NothingIsReported(string parameters, string body)
    {
        var diagnostics = await AnalyzeAsync(MemberTemplate.Replace("PARAMETERS", parameters).Replace("BODY", body));

        diagnostics.Should().BeEmpty();
    }

    [Test]
    [Arguments("sealed", "", "return L($\"{base.Name} and {Name} and {base.Title} and {this.Title}\");", "")]
    [Arguments("", "", "return L($\"{base.Title} and {Title}\");", "SGT0009")]
    [Arguments("sealed", "public override string Title => \"sealed\";", "return L($\"{base.Title} and {Title}\");", "SGT0009")]
    [Arguments("sealed", "public override string Name => \"sealed\";", "return L($\"{base.Title} and {Title} and {Name} and {base.Name}\");", "SGT0009")]
    public async Task Analyze_When_BaseIsReadInASealedType_Then_ItIsAnotherValueOnlyWhenTheTypeOverridesTheMember(string modifier, string members, string body, string expected)
    {
        // base.x reads x without virtual dispatch, but in a sealed type that does not override x, this.x reads the same implementation.
        var source = $$"""
            namespace Probe;

            using Sundew.GetText;

            public class Base
            {
                public virtual string Name => "base";

                public virtual string Title => "title";
            }

            public class Middle : Base
            {
                public override string Title => "middle";
            }

            public {{modifier}} class Leaf : Middle
            {
                {{members}}

                public object Run()
                {
                    {{body}}
                }
            }
            """;

        var diagnostics = await AnalyzeAsync(source);

        diagnostics.Select(x => x.Id).Should().Equal(expected.Length == 0 ? [] : expected.Split(','));
    }

    [Test]
    [Arguments("return LN($\"{n} file\", $\"{n} files\", n, \"n\");", "SGT0011")]
    [Arguments("return LN($\"{n} file\", $\"{n} files\", n, null);", "SGT0011")]
    [Arguments("return LN($\"{n} file\", $\"{n} files\", n, default);", "SGT0011")]
    [Arguments("return LN($\"{n} file\", $\"{n} files\", n, nameof(n));", "SGT0011")]
    [Arguments("return LN($\"{n} file\", $\"{n} files\", n, countExpression: \"n\");", "SGT0011")]
    [Arguments("return LN($\"{n} file\", $\"{n} files\", countExpression: \"n\", count: n);", "SGT0011")]
    [Arguments("return LN($\"{n} file\", $\"{n} files\", n, name);", "SGT0011")]
    [Arguments("string? text = \"n\"; return LN($\"{n} file\", $\"{n} files\", n, text);", "SGT0011")]
    [Arguments("return LN(\"One file\", \"{0} files\", n, \"n\");", "SGT0011")]
    [Arguments("return LN(\"One file\", $\"{n} files\", n, \"n\");", "SGT0011")]
    [Arguments("return LNC(\"Disk\", $\"{n} file\", $\"{n} files\", n, \"n\");", "SGT0011")]
    [Arguments("return LNC(\"Disk\", \"One file\", \"{0} files\", n, null);", "SGT0011")]
    [Arguments("return LNC(\"Disk\", \"One file\", $\"{n} files\", n, \"n\");", "SGT0011")]
    [Arguments("return Texts.LN($\"{n} file\", $\"{n} files\", n, \"n\");", "SGT0011")]
    [Arguments("return For(manager).LN($\"{n} file\", $\"{n} files\", n, \"n\");", "SGT0011")]
    [Arguments("return For(manager).LN(\"One file\", \"{0} files\", n, null);", "SGT0011")]
    [Arguments("return For(manager).LNC(\"Disk\", $\"{n} file\", $\"{n} files\", n, null);", "SGT0011")]
    [Arguments("return manager.Plural(\"Domain\", $\"{n} file\", $\"{n} files\", n, \"n\");", "SGT0011")]
    [Arguments("return manager.Plural(\"Domain\", \"One file\", \"{0} files\", n, null);", "SGT0011")]
    [Arguments("return manager.Plural(\"Domain\", \"One file\", $\"{n} files\", n, \"n\");", "SGT0011")]
    [Arguments("return manager.ParticularPlural(\"Domain\", \"Disk\", $\"{n} file\", $\"{n} files\", n, countExpression: null);", "SGT0011")]
    [Arguments("return manager.ParticularPlural(\"Domain\", \"Disk\", \"One file\", \"{0} files\", n, \"n\");", "SGT0011")]
    [Arguments("return LN($\"{n} file\", $\"{n} files\", n);", "")]
    [Arguments("return LN(\"One file\", \"{0} files\", n);", "")]
    [Arguments("return For(manager).LNC(\"Disk\", $\"{n} file\", $\"{n} files\", n);", "")]
    [Arguments("return manager.Plural(\"Domain\", $\"{n} file\", $\"{n} files\", n);", "")]
    [Arguments("return manager.ParticularPlural(\"Domain\", \"Disk\", \"One file\", \"{0} files\", n);", "")]
    public async Task Analyze_When_TheCountTextIsWritten_Then_Sgt0011(string body, string expected)
    {
        // The count text is the compiler's; writing it, null included, is wrong use.
        var diagnostics = await AnalyzeAsync(Template.Replace("BODY", body));

        diagnostics.Select(x => x.Id).Should().Equal(expected.Length == 0 ? [] : expected.Split(','));
    }

    [Test]
    [Arguments("LN", "return LN($\"{n} file\", $\"{n} files\", n, countExpression: \"n\");", "countExpression: \"n\"")]
    [Arguments("LNC", "return LNC(\"Disk\", $\"{name} file\", $\"{name} files\", n, null);", "null")]
    [Arguments("Plural", "return manager.Plural(\"Domain\", \"One file\", \"{0} files\", n, name);", "name")]
    public async Task Analyze_When_TheCountTextIsWritten_Then_ItIsAnErrorAtTheArgument(string method, string body, string expectedArgument)
    {
        var source = Template.Replace("BODY", body);

        var diagnostics = await AnalyzeAsync(source);

        // Only SGT0011: a written count text is not matched against the holes, so LNC's {name} is not reported as SGT0004 too.
        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("SGT0011");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Be("'countExpression' of '" + method + "' is filled in by the compiler with the source text of the count; remove the argument");
        var span = diagnostic.Location.SourceSpan;
        source.Substring(span.Start, span.Length).Should().Be(expectedArgument);
    }

    [Test]
    public void SupportedDiagnostics_When_Sgt0011_Then_ItIsAnErrorEnabledByDefault()
    {
        var descriptor = new LocalizationAnalyzer().SupportedDiagnostics.Single(x => x.Id == "SGT0011");

        descriptor.DefaultSeverity.Should().Be(DiagnosticSeverity.Error);
        descriptor.IsEnabledByDefault.Should().BeTrue();
    }

    [Test]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? countExpression = null) => this.manager.Plural(\"Domain\", text, pluralText, count, countExpression);", "")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? countExpression = null) => this.manager.Plural(\"Domain\", text, pluralText, count, countExpression: countExpression);", "")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? countExpression = null) => this.manager.Plural(\"Domain\", text, pluralText, count, countExpression!);", "")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? countExpression = null) => this.manager.Plural(\"Domain\", text, pluralText, count, (string?)countExpression);", "")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, int count, [CallerArgumentExpression(\"count\")] string? e = null) => this.manager.Plural(\"Domain\", text, pluralText, (long)count, e);", "")]
    [Arguments("public LocalizedPlural Files(string text, string pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null) => this.manager.ParticularPlural(\"Domain\", \"Disk\", text, pluralText, count, e);", "")]
    [Arguments("public LocalizedPlural Files(string text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null) => this.manager.Plural(\"Domain\", text, pluralText, count, e);", "")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null) { var copy = e; return this.manager.Plural(\"Domain\", text, pluralText, count, e); }", "")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count) { return Local(text, pluralText, count); LocalizedPlural Local(LocalizeFormat t, LocalizeFormat p, long c, [CallerArgumentExpression(\"c\")] string? e = null) => this.manager.Plural(\"Domain\", t, p, c, e); }", "")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null) => LN(text, pluralText, count, e);", "SGT0001,SGT0001")]
    [Arguments("public LocalizedPlural Files(long count, [CallerArgumentExpression(\"count\")] string? countExpression = null) => LN($\"{count} file\", $\"{count} files\", count, countExpression);", "SGT0011")]
    [Arguments("public LocalizedPlural Files(long count, [CallerArgumentExpression(\"count\")] string? text = null) => LN(\"One file\", \"{0} files\", count, text);", "SGT0011")]
    [Arguments("public LocalizedPlural Files(long count, [CallerArgumentExpression(\"count\")] string? text = null) => LNC(\"Disk\", $\"{count} file\", $\"{count} files\", count, text);", "SGT0011")]
    [Arguments("public LocalizedPlural Files(long count, [CallerArgumentExpression(\"count\")] string? text = null) => For(this.manager).LN($\"{count} file\", $\"{count} files\", count, text);", "SGT0011")]
    [Arguments("public LocalizedPlural Files(long count, [CallerArgumentExpression(\"count\")] string? text = null) => this.manager.Plural(\"Domain\", $\"{count} file\", $\"{count} files\", count, text);", "SGT0011")]
    [Arguments("public LocalizedPlural Files(long count, [CallerArgumentExpression(\"count\")] string? text = null) => this.manager.ParticularPlural(\"Domain\", \"Disk\", \"One file\", \"{0} files\", count, text);", "SGT0011")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, long count, [CallerArgumentExpression(\"count\")] string? e = null) => this.manager.Plural(\"Domain\", text, $\"{count} files\", count, e);", "SGT0011")]
    [Arguments("public LocalizedPlural Files(long count) { return Local(count); LocalizedPlural Local(long c, [CallerArgumentExpression(\"c\")] string? e = null) => LN($\"{c} file\", $\"{c} files\", c, e); }", "SGT0011")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count) { return Local(count); LocalizedPlural Local(long c, [CallerArgumentExpression(\"c\")] string? e = null) => this.manager.Plural(\"Domain\", text, pluralText, c, e); }", "SGT0011")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, string label = \"\", [CallerArgumentExpression(\"label\")] string? e = null) => this.manager.Plural(\"Domain\", text, pluralText, count, e);", "SGT0011")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null) => this.manager.Plural(\"Domain\", text, pluralText, count + 1, e);", "SGT0011")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"nope\")] string? e = null) => this.manager.Plural(\"Domain\", text, pluralText, count, e);", "SGT0011")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"e\")] string? e = null) => this.manager.Plural(\"Domain\", text, pluralText, count, e);", "SGT0011")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null) { e = \"label\"; return this.manager.Plural(\"Domain\", text, pluralText, count, e); }", "SGT0011")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null) { e += \"\"; return this.manager.Plural(\"Domain\", text, pluralText, count, e); }", "SGT0011")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null) { e ??= \"label\"; return this.manager.Plural(\"Domain\", text, pluralText, count, e); }", "SGT0011")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null) { (e, _) = (\"label\", 1); return this.manager.Plural(\"Domain\", text, pluralText, count, e); }", "SGT0011")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null) { ref var alias = ref e; alias = \"label\"; return this.manager.Plural(\"Domain\", text, pluralText, count, e); }", "SGT0011")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null) { Change(ref e); return this.manager.Plural(\"Domain\", text, pluralText, count, e); } private static void Change(ref string? value) => value = \"label\";", "SGT0011")]
    [Arguments("public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null) { Action change = () => e = \"label\"; change(); return this.manager.Plural(\"Domain\", text, pluralText, count, e); }", "SGT0011")]
    [Arguments("public Func<string, string, long, string?, LocalizedPlural> Files => (string text, string pluralText, long c, [CallerArgumentExpression(\"c\")] string? e = null) => this.manager.Plural(\"Domain\", text, pluralText, c, e);", "SGT0011")]
    [Arguments("public LocalizedPlural Files(long count, string? countExpression = null) => LN($\"{count} file\", $\"{count} files\", count, countExpression);", "SGT0011")]
    [Arguments("public LocalizedPlural Files(long count, [CallerArgumentExpression(\"count\")] string? countExpression = null) => LN($\"{count} file\", $\"{count} files\", count, countExpression ?? \"count\");", "SGT0011")]
    [Arguments("public LocalizedPlural Files(long count, [CallerArgumentExpression(\"count\")] string? countExpression = null) => this.manager.Plural(\"Domain\", \"One file\", \"{0} files\", count, countExpression + \"\");", "SGT0011")]
    [Arguments("public Func<long, string?, LocalizedPlural> Files => (c, e) => LN($\"{c} file\", $\"{c} files\", c, e);", "SGT0011")]
    public async Task Analyze_When_AMethodPassesOnACountText_Then_OnlyItsOwnCallerArgumentExpressionIsAllowed(string member, string expected)
    {
        // A method of your own may take the texts, the count and a [CallerArgumentExpression] parameter for it and pass all three on, as
        // DomainTexts and the generated Texts do. Any other value, a plain parameter included, is a text the compiler did not fill in, and so
        // is a parameter passed on with texts written in the call (the caller's count text cannot name their holes), one filled in with
        // another argument's text or not at all (a lambda, a name that is not another parameter), and one the method assigns. A wrapper of
        // LN itself also gets SGT0001, since its texts are not constants.
        var diagnostics = await AnalyzeAsync($$"""
            namespace Probe;

            using System;
            using System.Runtime.CompilerServices;
            using Sundew.GetText;

            public class Wrapper
            {
                private readonly LocalizationManager manager;

                public Wrapper(LocalizationManager manager)
                {
                    this.manager = manager;
                }

                {{member}}
            }
            """);

        diagnostics.Select(x => x.Id).Should().Equal(expected.Length == 0 ? [] : expected.Split(','));
    }

    [Test]
    [Arguments(
        "public static partial class Wrapper { public static partial LocalizedPlural Files(LocalizationManager manager, LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null); }",
        "public static partial class Wrapper { public static partial LocalizedPlural Files(LocalizationManager manager, LocalizeFormat text, LocalizeFormat pluralText, long count, string? e) => manager.Plural(\"Domain\", text, pluralText, count, e); }",
        "")]
    [Arguments(
        "public static partial class Wrapper { public static partial LocalizedPlural Files(LocalizationManager manager, LocalizeFormat text, LocalizeFormat pluralText, long count, string? e = null); }",
        "public static partial class Wrapper { public static partial LocalizedPlural Files(LocalizationManager manager, LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null) => manager.Plural(\"Domain\", text, pluralText, count, e); }",
        "SGT0011")]
    [Arguments(
        "public interface IFiles { LocalizedPlural Files(LocalizationManager manager, LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null); }",
        "public class Wrapper : IFiles { LocalizedPlural IFiles.Files(LocalizationManager manager, LocalizeFormat text, LocalizeFormat pluralText, long count, string? e) => manager.Plural(\"Domain\", text, pluralText, count, e); }",
        "")]
    [Arguments(
        "public interface IFiles { LocalizedPlural Files(LocalizationManager manager, LocalizeFormat text, LocalizeFormat pluralText, long count, string? e = null); }",
        "public class Wrapper : IFiles { LocalizedPlural IFiles.Files(LocalizationManager manager, LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null) => manager.Plural(\"Domain\", text, pluralText, count, e); }",
        "SGT0011")]
    [Arguments(
        "public class Wrapper(LocalizationManager manager) { public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null) => manager.Plural(\"Domain\", text, pluralText, count, e); }",
        "",
        "")]
    public async Task Analyze_When_ADeclarationDecidesWhetherTheCompilerFillsInTheParameterPassedOn_Then_ItIsChecked(string declaration, string implementation, string expected)
    {
        // The compiler ignores [CallerArgumentExpression] on the implementing part of a partial method and on an explicit interface
        // implementation (CS8966); the callers of an explicit implementation get the interface's attribute.
        var diagnostics = await AnalyzeAsync($$"""
            namespace Probe;

            using System.Runtime.CompilerServices;
            using Sundew.GetText;

            {{declaration}}

            {{implementation}}
            """);

        diagnostics.Select(x => x.Id).Should().Equal(expected.Length == 0 ? [] : expected.Split(','));
    }

    [Test]
    [Arguments("Func<string, string, string, long, string?, LocalizedPlural> plural = manager.Plural; return plural;", "SGT0011")]
    [Arguments("Func<string, string, string, string, long, string?, LocalizedPlural> plural = manager.ParticularPlural; return plural;", "SGT0011")]
    [Arguments("Func<string, string, long, string?, LocalizedPlural> plural = LN; return plural;", "SGT0002,SGT0011")]
    [Arguments("Func<string, string, string, long, string?, LocalizedPlural> plural = For(manager).LNC; return plural;", "SGT0002,SGT0011")]
    [Arguments("Func<string, string, LocalizedText> text = manager.Text; return text;", "")]
    public async Task Analyze_When_APluralIsMadeADelegate_Then_Sgt0011(string body, string expected)
    {
        var diagnostics = await AnalyzeAsync(Template.Replace("BODY", body));

        diagnostics.Select(x => x.Id).Should().Equal(expected.Length == 0 ? [] : expected.Split(','));
    }

    [Test]
    [Arguments(
        "public LocalizedPlural Files(long count, [CallerArgumentExpression(\"count\")] string? e = null) => this.manager.Plural(\"Domain\", $\"{count} file\", $\"{count} files\", count, e);",
        "'countExpression' of 'Plural' is filled in by the compiler with the source text of the count; remove the argument: the parameter 'e' passed on holds the count text of its own caller, whose holes are not the 'text' of this call; pass the texts on as parameters too, or leave the argument out so that the compiler fills in the count text of this call")]
    [Arguments(
        "public Func<string, string, long, string?, LocalizedPlural> Files => (string text, string pluralText, long c, [CallerArgumentExpression(\"c\")] string? e = null) => this.manager.Plural(\"Domain\", text, pluralText, c, e);",
        "'countExpression' of 'Plural' is filled in by the compiler with the source text of the count; remove the argument: the parameter 'e' passed on belongs to a lambda, and the compiler fills in no [CallerArgumentExpression] of a lambda's parameter")]
    [Arguments(
        "public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, string label = \"\", [CallerArgumentExpression(\"label\")] string? e = null) => this.manager.Plural(\"Domain\", text, pluralText, count, e);",
        "'countExpression' of 'Plural' is filled in by the compiler with the source text of the count; remove the argument: the parameter 'e' passed on is filled in with the text of 'label', which is not the count passed here")]
    [Arguments(
        "public LocalizedPlural Files(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression(\"count\")] string? e = null) { e = \"label\"; return this.manager.Plural(\"Domain\", text, pluralText, count, e); }",
        "'countExpression' of 'Plural' is filled in by the compiler with the source text of the count; remove the argument: the parameter 'e' passed on is assigned or taken by reference at 'e = \"label\"', so it may not hold the text the compiler filled in")]
    [Arguments(
        "public Func<string, string, string, long, string?, LocalizedPlural> Plural => this.manager.Plural;",
        "'countExpression' of 'Plural' is filled in by the compiler with the source text of the count; call 'Plural' directly instead of making a delegate of it: a delegate passes no count text, so every call through it writes one")]
    public async Task Analyze_When_ACountTextIsPassedOnWrongly_Then_TheMessageSaysWhy(string member, string expectedMessage)
    {
        var diagnostics = await AnalyzeAsync($$"""
            namespace Probe;

            using System;
            using System.Runtime.CompilerServices;
            using Sundew.GetText;

            public class Wrapper
            {
                private readonly LocalizationManager manager;

                public Wrapper(LocalizationManager manager)
                {
                    this.manager = manager;
                }

                {{member}}
            }
            """);

        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("SGT0011");
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Be(expectedMessage);
    }

    [Test]
    public async Task Analyze_When_TheGeneratedTextsIsAnalyzedAsUserCode_Then_ItsCountTextsAreForwardedWithoutSgt0011()
    {
        // The analyzer skips generated code, but the generated plurals would pass anyway: they pass their own [CallerArgumentExpression]
        // parameter on to the manager. Without the generated markers and with the generator's Texts turned off, the emitted Texts is user code.
        var texts = GeneratorHarness.Run(new TestProject("namespace Probe;")).Sources["Texts.g.cs"];
        var lines = texts.Split("\r\n", StringSplitOptions.None).Where(x => !x.Contains("<auto-generated/>") && !x.Contains("GeneratedCode")).ToArray();
        var userTexts = string.Join("\r\n", lines);
        userTexts.Should().Contain("Plural(Domain, text, pluralText, count, countExpression)").And.Contain("ParticularPlural(Domain, context, text, pluralText, count, countExpression)");
        var project = new TestProject(userTexts);
        project.Properties["SundewGetTextTexts"] = "false";

        var diagnostics = await AnalyzeAsync(project);

        diagnostics.Should().BeEmpty();
    }

    [Test]
    public async Task Analyze_When_TheHoleIsUnnamed_Then_TheLocationIsTheHole()
    {
        var source = Template.Replace("BODY", "return L($\"{name} has {i + 1} files\");");

        var diagnostics = await AnalyzeAsync(source);

        diagnostics.Should().ContainSingle();
        var span = diagnostics[0].Location.SourceSpan;
        source.Substring(span.Start, span.Length).Should().Be("{i + 1}");
    }

    [Test]
    public async Task Analyze_When_StaticMembersHoldLiveTranslations_Then_Sgt0006()
    {
        var diagnostics = await AnalyzeAsync("""
            namespace Probe;

            using Sundew.GetText;

            public class Holder
            {
                public static readonly LocalizedText Title = L("Open");
                public static readonly LocalizableText Marked = Localizable("Open");
                private readonly LocalizedText instance = L("Open");

                public static LocalizedPlural Files { get; } = LN("{0} file", "{0} files", 2);

                public static ILocalized Computed => L("Open");

                public string Instance => this.instance;
            }
            """);

        diagnostics.Select(x => (x.Id, x.GetMessage(CultureInfo.InvariantCulture).Split(' ')[1])).Should().BeEquivalentTo(new[] { ("SGT0006", "'Title'"), ("SGT0006", "'Files'") });
    }

    [Test]
    public async Task Analyze_When_AnotherAssemblysTextsIsImportedWithUsingStatic_Then_Sgt0007()
    {
        var consumer = new TestProject("""
            namespace Probe
            {
                using static Other.Texts;

                public static class Usage
                {
                    public static string Run() => L("Open");
                }
            }
            """);
        var other = new TestProject("[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"" + consumer.AssemblyName + "\")]") { AssemblyName = "OtherLib" };
        other.Properties["RootNamespace"] = "Other";
        consumer.References.Add(Emit(GeneratorHarness.Run(other)));

        var result = GeneratorHarness.Run(consumer);
        var diagnostics = await result.GetAnalyzerDiagnosticsAsync();

        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        diagnostics.Select(x => x.Id).Should().Equal("SGT0007");
        diagnostics[0].GetMessage(CultureInfo.InvariantCulture).Should().Contain("'OtherLib'");
    }

    private static Task<Diagnostic[]> AnalyzeAsync(string source)
    {
        return AnalyzeAsync(new TestProject(source));
    }

    private static async Task<Diagnostic[]> AnalyzeAsync(TestProject project)
    {
        var result = GeneratorHarness.Run(project);
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        return (await result.GetAnalyzerDiagnosticsAsync()).OrderBy(x => x.Location.SourceSpan.Start).ToArray();
    }

    private static MetadataReference Emit(HarnessResult result)
    {
        using var stream = new MemoryStream();
        result.OutputCompilation.Emit(stream).Success.Should().BeTrue();
        return MetadataReference.CreateFromImage(stream.ToArray());
    }
}
