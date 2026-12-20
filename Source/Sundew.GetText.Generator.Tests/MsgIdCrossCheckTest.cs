// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MsgIdCrossCheckTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Sundew.GetText.Generator.Analysis;
using Sundew.GetText.Generator.Tests.Infrastructure;
using Sundew.GetText.Internal;
using TUnit.Core;

/// <summary>
/// Build time and run time agree on named msgids by construction: for many call shapes, the msgid shape computed from syntax (as the
/// extractor will), from the operation tree (as the analyzer does) and by the runtime's <c>LocalizeFormat</c> for the same call, run, are
/// the same: msgids, names, alignments and formats, expressions, argument sources and the holes named by their index.
/// </summary>
public class MsgIdCrossCheckTest
{
    private const string Cases = """"
        namespace Probe;

        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading.Tasks;
        using Sundew.GetText;
        using static Probe.Recorder;

        public enum Connection
        {
            Connected,
            Disconnected,
        }

        public static class Consts
        {
            public const string Files = "files";
            public const int Width = 6;
        }

        public sealed class User
        {
            public string Name { get; } = "Kim";
        }

        public static class Recorder
        {
            public static Dictionary<string, object[]> Calls { get; } = new Dictionary<string, object[]>();

            public static int T(string id, LocalizeFormat text)
            {
                Calls[id] = new object[] { text };
                return 0;
            }

            public static int P(string id, LocalizeFormat text, LocalizeFormat pluralText)
            {
                Calls[id] = new object[] { text, pluralText };
                return 0;
            }
        }

        public static class Generic
        {
            public static int Of<TValue>(TValue value) => T("generic-method", $"{value} value");

            public static async Task<int> Async<TValue>(TValue value)
            {
                await Task.Yield();
                return T("async", $"{value} after await");
            }

            public static IEnumerable<int> Iterate<TValue>(TValue value)
            {
                yield return T("iterator", $"{value} yielded");
            }

            public sealed class Box<TItem>
            {
                private readonly TItem item;

                public Box(TItem item) => this.item = item;

                public int Text() => T("generic-class", $"{this.item} boxed");
            }
        }

        public sealed partial class Cases
        {
            private static readonly int Field = T("static-field", $"{DateTime.MinValue.Year} in a field initializer");
            private readonly int total = 7;

            public static int Count => 4;

            public static void RunAll()
            {
                _ = Field;
                var cases = new Cases { Name = "p" };
                cases.Run(2);
                cases.FromA();
                cases.FromB();
                Generic.Of(1.5);
                new Generic.Box<string>("v").Text();
                Generic.Async(5).GetAwaiter().GetResult();
                Generic.Iterate(6).ToList();
            }

            private static int GetCount() => 3;

            private static TValue Get<TValue>() => default!;

            public void Run(int total)
            {
                int done = 2;
                long n = 3;
                var files = new List<int> { 1, 2 };
                List<int>? maybe = files;
                string? name = "Kim";
                var @event = "e";
                var flag = true;
                var items = new[] { 5, 6 };
                var user = new User();
                var t = TimeSpan.FromMinutes(75);
                var size = 10.55;
                var state = Connection.Disconnected;
                ReadOnlySpan<char> span = "sp".AsSpan();

                T("of", $"{done} of {total} files");
                T("spaces", $"{ done } spaces");
                T("parens", $"{(done)} parens");
                T("double-parens", $"{((done))} double parens");
                T("cast", $"{(int)n} cast");
                T("object-cast", $"{(object)done} object cast");
                T("member", $"{files.Count} member");
                T("this", $"{this.total} this");
                T("conditional-access", $"{maybe?.Count} conditional");
                T("bang", $"{name!} bang");
                T("verbatim-identifier", $"{@event} verbatim identifier");
                T("spaced-member", $"{files . Count} spaced member");
                T("multiline-member", $"{files.
                    Count} multiline member");
                T("comment", $"{done /* c */} comment");
                T("align-format", $"{done,5:N0} align format");
                T("spaced-align", $"{done , -5 :N0} spaced align");
                T("const-align", $"{done,Consts.Width} const align");
                T("negative-align", $"{done,-3}|");
                T("call", $"{GetCount()} call");
                T("call-comma", $"{Math.Max(done, total)} call with comma");
                T("ternary", $"{(flag ? done : total)} ternary");
                T("checked", $"{checked(done + 1)} checked");
                T("sum", $"{done + total} sum");
                T("indexer", $"{items[0]} indexer");
                T("path", $"{user.Name.Length} path");
                T("nameof", $"{nameof(done)} nameof {done}");
                T("literal", $"{"lit"} literal {done}");
                T("nested", $"{$"inner {done}"} nested");
                T("raw-dollar2", $$"""{ {{done}} } raw""");
                T("escaped-braces", $"{{x}} {done} escaped braces");
                T("verbatim", $@"a\b {done} verbatim");
                T("verbatim-braces", $@"{{x}} ""q"" {done}");
                T("global", $"{(global::System.Environment.ProcessorCount)} global");
                T("switch", $"{done switch { 1 => "a", _ => "b" }} switch");
                T("default", $"{default(int)} default {done}");
                T("int-literal", $"{1} int literal {done}");
                T("property", $"{Count} property");
                T("generic", $"{Get<int>()} generic");
                T("tuple", $"{("total", files.Count)} tuple");
                T("duplicate", $"{done} and {done} duplicate");
                T("same-name", $"{this.total} and {total} same name");
                T("unnamed-duplicate", $"{GetCount()} and {GetCount()} unnamed duplicate");
                T("this-vs-local", $"{total}/{this.total} this vs local");
                T("cast-and-plain", $"{(int)done}x and {done}");
                T("checked-duplicate", $"{checked(done)} and {done} checked duplicate");
                T("parens-bang", $"{(name!)} parens bang");
                T("unchecked", $"{unchecked((done))} unchecked");
                T("cast-of-parens", $"{(int)(done)} cast of parens");
                T("bang-and-plain", $"{name!} and {name}");
                T("conditional-and-member", $"{maybe?.Count} and {maybe.Count} and {maybe!.Count}");
                T("same-cast-twice", $"{(int)n} and {( int ) n} and {(int)(n)}");
                T("another-cast", $"{(int)n} and {(long)n} and {n} and {(long)n}");
                T("nested-casts", $"{(long)(int)n} and {(int)n} and {(long)(int)(n)}");
                T("this-cast", $"{(int)this.total} and {(int)total} and {this.total}");
                T("this-format", $"{this.total:N0} and {total} and {total:N0}");
                T("inner-comment", $"{done /* c */ + total} inner comment");
                T("leading-newline", $"{ files
                    .Count } leading newline");
                T("raw-braces-around", $$"""{{{done}}} raw with braces around""");
                T("raw-single", $"""{done} single-dollar raw""");
                T("raw-quotes", $"""{done} "of" {total}""");
                T("raw-dollar2-literal", $$"""{{{done}}} {literal} {{total}}""");
                T("raw-multiline", $"""
                    {done}
                      of {total}
                    """);
                T("format-escape", $"{t:hh\\:mm} left");
                T("verbatim-format-escape", $@"{t:hh\:mm} left");
                T("same-format-twice", $"{size:N1} and {size:N1}");
                T("another-format", $"{size} and {size:N1}");
                T("another-alignment", $"{size,8} and {size}");
                T("format-then-plain", $"{size:N1} MB, {size} raw, {size:N1} again");
                T("enum", $"{Connection.Disconnected} and {state}");
                T("span", $"{span} span");
                T("span-call", $"{name.AsSpan()} span call");
                T("string-hole", $"{name} string");
                T("adjacent", $"{done}{total}");
                T("escapes", $"\u00e9 {done} \t tab\nline");
                T("addition", $"{done} of {total} " + $"{Consts.Files}");
                T("joined", $"a" + $"b {done}");
                T("joined-three", $"{done} " + $"of " + $"{total}");
                T("parenthesized-text", ($"{done} in parentheses"));
                T("const-hole", $"{done} {Consts.Files}");
                T("const-only", $"{Consts.Files} only");
                T("nameof-only", $"{nameof(done)} only");
                T("plain", "Plain {text}");
                T("same-line-1", $"{done} of {total} files"); T("same-line-2", $"{done} of {total} files");
                Func<int> lambda = () => T("lambda", $"{done} in lambda");
                lambda();
                Func<int, int> staticLambda = static k => T("static-lambda", $"{k} in static lambda");
                staticLambda(3);
                int Local(int k) => T("local-function", $"{k} in local");
                Local(4);
                int LocalGeneric<TItem>(TItem item) => T("generic-local", $"{item} in generic local");
                LocalGeneric("s");

                P("p-count", $"{n} file", $"{n} files");
                P("p-name", $"{name} has one file", $"{name} has {n} files");
                P("p-const-singular", "One file", $"{n} files in {name}");
                P("p-order", $"one file for {name}", $"{n} files for {name}");
                P("p-singular-only", $"{name} file", $"{n} files");
                P("p-format", $"{n} file", $"{n:N0} files");
                P("p-named-const", "{name} file", $"{n} files in {name}");
                P("p-numbered-const", "{0} file", $"{GetCount()} files");
                P("p-cast", $"{(long)n} file", $"{n} files");
                P("p-rejected-const", "{x} file", $"{n} files");
                P("p-unnamed", $"{GetCount()} of {n} file", $"{GetCount()} of {n} files");
                P("p-collision", $"{this.total} file", $"{total} files");
                P("p-singular-unnamed", $"{done + 1} file", $"{n} files");
            }
        }
        """";

    private const string PartA = """
        namespace Probe;

        using static Probe.Recorder;

        public sealed partial class Cases
        {
            public int Number { get; set; } = 3;

            public int FromA() => T("partial-a", $"{Number} from A");
        }
        """;

    private const string PartB = """
        namespace Probe;

        using static Probe.Recorder;

        public sealed partial class Cases
        {
            public string Name { get; set; } = string.Empty;

            public int FromB() => T("partial-b", $"{this.Name} from B");
        }
        """;

    private const string DynamicCases = """
        namespace Probe;

        using System.Collections.Generic;
        using Sundew.GetText;
        using static Probe.Recorder;

        public static class Recorder
        {
            public static Dictionary<string, object[]> Calls { get; } = new Dictionary<string, object[]>();

            public static int T(string id, LocalizeFormat text)
            {
                Calls[id] = new object[] { text };
                return 0;
            }

            public static int P(string id, LocalizeFormat text, LocalizeFormat pluralText)
            {
                Calls[id] = new object[] { text, pluralText };
                return 0;
            }
        }

        public sealed class Cases
        {
            private readonly int total = 7;

            public static void RunAll() => new Cases().Run(1);

            public void Run(int total)
            {
                dynamic d = 9.5;
                T("dynamic", $"{this.total} and {total} and {d}");
                T("dynamic-format", $"{d,5:N1} and {d:N1} and {d,-3} and {total,5:N1}");
                T("dynamic-twice", $"{d} and {d}");
                P("dynamic-plural", $"{d} file", $"{d,4} {total} files");
            }
        }
        """;

    private static readonly string[] ShapeProperties =
    {
        "MsgId", "PluralMsgId", "IndexedFormat", "PluralIndexedFormat", "Names", "Suffixes", "Expressions", "Sources", "HoleArguments", "SingularHoleArguments", "IsNumbered", "Fallbacks",
    };

    private static readonly string[] FallbackProperties = { "Hole", "IsInSingular", "Expression", "Argument", "Reason" };

    [Test]
    public void CrossCheck_When_EveryCallShapeRuns_Then_SyntaxOperationsAndRuntimeAgree()
    {
        var project = new TestProject(Cases, PartA, PartB);
        var result = GeneratorHarness.Run(project);
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        var runtime = Run(result);
        var mismatches = new List<string>();
        var seen = new List<string>();

        foreach (var (id, model, invocation) in FindCalls(result.OutputCompilation))
        {
            seen.Add(id);
            if (!runtime.TryGetValue(id, out var recorded))
            {
                mismatches.Add(id + ": not run");
                continue;
            }

            var expected = ViewRuntime(recorded);
            var fromSyntax = ViewSyntax(model, invocation);
            var fromOperations = ViewOperations(model, invocation);
            if (fromSyntax != expected)
            {
                mismatches.Add(id + " (syntax):\n  runtime " + expected + "\n  syntax  " + fromSyntax);
            }

            if (fromOperations != expected)
            {
                mismatches.Add(id + " (operations):\n  runtime    " + expected + "\n  operations " + fromOperations);
            }
        }

        mismatches.Should().BeEmpty(string.Join("\n", mismatches));
        seen.Should().OnlyHaveUniqueItems().And.BeEquivalentTo(runtime.Keys);
        seen.Count.Should().BeGreaterThan(100);
    }

    [Test]
    [Arguments("of", "{done} of {total} files", "{0} of {1} files")]
    [Arguments("align-format", "{done} align format", "{0,5:N0} align format")]
    [Arguments("const-align", "{done} const align", "{0,6} const align")]
    [Arguments("this", "{total} this", "{0} this")]
    [Arguments("conditional-access", "{maybe.Count} conditional", "{0} conditional")]
    [Arguments("verbatim-identifier", "{event} verbatim identifier", "{0} verbatim identifier")]
    [Arguments("multiline-member", "{files.Count} multiline member", "{0} multiline member")]
    [Arguments("same-name", "{total} and {total} same name", "{0} and {0} same name")]
    [Arguments("this-vs-local", "{total}/{total} this vs local", "{0}/{0} this vs local")]
    [Arguments("bang-and-plain", "{name} and {name}", "{0} and {0}")]
    [Arguments("conditional-and-member", "{maybe.Count} and {maybe.Count} and {maybe.Count}", "{0} and {0} and {0}")]
    [Arguments("same-cast-twice", "{n} and {n} and {n}", "{0} and {0} and {0}")]
    [Arguments("another-cast", "{n} and {1} and {2} and {1}", "{0} and {1} and {2} and {1}")]
    [Arguments("nested-casts", "{n} and {1} and {n}", "{0} and {1} and {0}")]
    [Arguments("this-cast", "{total} and {total} and {1}", "{0} and {0} and {1}")]
    [Arguments("this-format", "{total} and {1} and {total}", "{0:N0} and {1} and {0:N0}")]
    [Arguments("cast-and-plain", "{done}x and {1}", "{0}x and {1}")]
    [Arguments("unnamed-duplicate", "{0} and {1} unnamed duplicate", "{0} and {1} unnamed duplicate")]
    [Arguments("raw-dollar2", "{{ {done} }} raw", "{{ {0} }} raw")]
    [Arguments("escaped-braces", "{{x}} {done} escaped braces", "{{x}} {0} escaped braces")]
    [Arguments("joined", "ab {done}", "ab {0}")]
    [Arguments("another-format", "{size} and {1}", "{0} and {1:N1}")]
    [Arguments("format-then-plain", "{size} MB, {1} raw, {size} again", "{0:N1} MB, {1} raw, {0:N1} again")]
    [Arguments("format-escape", "{t} left", "{0:hh\\:mm} left")]
    [Arguments("enum", "{Connection.Disconnected} and {state}", "{0} and {1}")]
    [Arguments("partial-b", "{Name} from B", "{0} from B")]
    [Arguments("generic-local", "{item} in generic local", "{0} in generic local")]
    [Arguments("const-only", "{Consts.Files} only", "{0} only")]
    [Arguments("nameof-only", "{0} only", "{0} only")]
    [Arguments("plain", "Plain {text}", null)]
    public void CrossCheck_When_ARecordedTextIsShaped_Then_TheRuntimesMsgIdIsTheNamedOne(string id, string expectedMsgId, string? expectedIndexedFormat)
    {
        var result = GeneratorHarness.Run(new TestProject(Cases, PartA, PartB));
        var recorded = Run(result)[id];

        var shape = GetRuntimeShape(recorded);

        if (expectedIndexedFormat is null)
        {
            shape.Should().BeNull();
            ((LocalizeFormat)recorded[0]).MsgId.Should().Be(expectedMsgId);
            return;
        }

        GetProperty(shape!, "MsgId").Should().Be(expectedMsgId);
        GetProperty(shape!, "IndexedFormat").Should().Be(expectedIndexedFormat);
        ((LocalizeFormat)recorded[0]).MsgId.Should().Be(expectedMsgId);
    }

    [Test]
    [Arguments("p-count", "{n} file", "{n} files", "n")]
    [Arguments("p-order", "one file for {name}", "{n} files for {name}", "n|name")]
    [Arguments("p-singular-only", "{name} file", "{n} files", "n|name")]
    [Arguments("p-format", "{1} file", "{n} files", "n|1")]
    [Arguments("p-collision", "{total} file", "{total} files", "total")]
    [Arguments("p-cast", "{1} file", "{n} files", "n|1")]
    [Arguments("p-unnamed", "{0} of {n} file", "{0} of {n} files", "0|n")]
    public void CrossCheck_When_ARecordedPluralIsShaped_Then_ThePluralsNamesComeFirst(string id, string expectedMsgId, string expectedPluralMsgId, string expectedNames)
    {
        var result = GeneratorHarness.Run(new TestProject(Cases, PartA, PartB));

        var shape = GetRuntimeShape(Run(result)[id])!;

        GetProperty(shape, "MsgId").Should().Be(expectedMsgId);
        GetProperty(shape, "PluralMsgId").Should().Be(expectedPluralMsgId);
        string.Join("|", (string[])GetProperty(shape, "Names")!).Should().Be(expectedNames);
    }

    [Test]
    public void CrossCheck_When_AHoleIsDynamic_Then_OperationsAndRuntimeAgree()
    {
        // A dynamic value binds AppendFormatted at run time, without a [CallerArgumentExpression] text, so the hole is named by its index;
        // the analyzer reads the other holes (and the dynamic hole's alignment and format) as the runtime does. The syntax alone cannot tell
        // that a value is dynamic, so the extractor's view is not compared.
        var result = GeneratorHarness.Run(new TestProject(DynamicCases));
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        var runtime = Run(result);
        var mismatches = new List<string>();

        foreach (var (id, model, invocation) in FindCalls(result.OutputCompilation))
        {
            var expected = ViewRuntime(runtime[id]);
            var fromOperations = ViewOperations(model, invocation);
            if (fromOperations != expected)
            {
                mismatches.Add(id + ":\n  runtime    " + expected + "\n  operations " + fromOperations);
            }
        }

        mismatches.Should().BeEmpty(string.Join("\n", mismatches));
        runtime.Keys.Should().BeEquivalentTo("dynamic", "dynamic-format", "dynamic-twice", "dynamic-plural");
        GetProperty(GetRuntimeShape(runtime["dynamic-format"])!, "IndexedFormat").Should().Be("{0,5:N1} and {1:N1} and {2,-3} and {3,5:N1}");
    }

    [Test]
    [Arguments("$\"{size,Width} MB\"", "{size} MB")]
    [Arguments("$\"{size,Width} and {size,Width}\"", "{size} and {size}")]
    [Arguments("$\"{size,Width} and {size, Width }\"", "{size} and {size}")]
    [Arguments("$\"{size,-Width:N1} and {size,-Width:N1}\"", "{size} and {size}")]
    [Arguments("$\"{size,Width} and {size,Other}\"", "{size} and {1}")]
    [Arguments("$\"{size,Width} and {size,5}\"", "{size} and {1}")]
    public void TryGetParts_When_AnAlignmentIsANamedConstantWithoutASemanticModel_Then_TheMsgIdIsStillRead(string text, string expectedMsgId)
    {
        // Review finding: without an evaluator (the extractor has no semantic model), a named-constant alignment made the text unreadable.
        var parts = SyntaxParts.TryGetParts(SyntaxFactory.ParseExpression(text), null, null);

        parts.Should().NotBeNull();
        MsgIdShape.Create(parts!).MsgId.Should().Be(expectedMsgId);
    }

    private static Dictionary<string, object[]> Run(HarnessResult result)
    {
        var context = new AssemblyLoadContext(result.Project.AssemblyName, isCollectible: true);
        try
        {
            var assembly = result.LoadInto(context);
            assembly.GetType("Probe.Cases", true)!.GetMethod("RunAll")!.Invoke(null, null);
            var calls = (Dictionary<string, object[]>)assembly.GetType("Probe.Recorder", true)!.GetProperty("Calls")!.GetValue(null)!;
            return new Dictionary<string, object[]>(calls);
        }
        finally
        {
            context.Unload();
        }
    }

    private static IEnumerable<(string Id, SemanticModel Model, InvocationExpressionSyntax Invocation)> FindCalls(Compilation compilation)
    {
        foreach (var tree in compilation.SyntaxTrees)
        {
            var model = compilation.GetSemanticModel(tree);
            foreach (var invocation in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                if (invocation.Expression is IdentifierNameSyntax { Identifier.ValueText: "T" or "P" }
                    && invocation.ArgumentList.Arguments.Count >= 2
                    && invocation.ArgumentList.Arguments[0].Expression is LiteralExpressionSyntax { Token.Value: string id })
                {
                    yield return (id, model, invocation);
                }
            }
        }
    }

    // The runtime: the shape LocalizeFormat and the localization manager use (MessageShapeCache), read by reflection from the core.
    private static object? GetRuntimeShape(object[] recorded)
    {
        object? messageShape;
        if (recorded.Length == 1)
        {
            messageShape = typeof(LocalizeFormat).GetMethod("GetShape", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(recorded[0], null);
        }
        else
        {
            var cache = typeof(LocalizeFormat).Assembly.GetType("Sundew.GetText.Internal.MessageShapeCache", true)!;
            messageShape = cache.GetMethod("GetPlural", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, new[] { recorded[1], recorded[0] });
        }

        return messageShape?.GetType().GetProperty("Shape")!.GetValue(messageShape);
    }

    private static string ViewRuntime(object[] recorded)
    {
        var shape = GetRuntimeShape(recorded);
        return shape is null ? Plain(((LocalizeFormat)recorded[0]).MsgId) : View(shape);
    }

    // The extractor's view: syntax alone, with the semantic model only for a named alignment. T and P take LocalizeFormat only, so even a
    // constant interpolated string is converted by the handler (only a string overload, as L has, makes it a plain constant: SGT0010).
    private static string ViewSyntax(SemanticModel model, InvocationExpressionSyntax invocation)
    {
        var arguments = invocation.ArgumentList.Arguments;
        var text = arguments[1].Expression;
        int? EvaluateAlignment(ExpressionSyntax expression) => model.GetConstantValue(expression) is { HasValue: true, Value: int value } ? value : null;
        var parts = SyntaxParts.TryGetParts(text, EvaluateAlignment, null);
        if (arguments.Count == 2)
        {
            return parts is null ? Plain(((LiteralExpressionSyntax)text).Token.ValueText) : View(MsgIdShape.Create(parts));
        }

        var pluralParts = SyntaxParts.TryGetParts(arguments[2].Expression, EvaluateAlignment, null)!;
        return View(parts is null
            ? MsgIdShape.CreatePlural(pluralParts, ((LiteralExpressionSyntax)text).Token.ValueText)
            : MsgIdShape.CreatePlural(pluralParts, parts));
    }

    // The analyzer's view: the operation tree, as the compiler passes the parts to LocalizeFormat.
    private static string ViewOperations(SemanticModel model, InvocationExpressionSyntax invocation)
    {
        var operation = (IInvocationOperation)model.GetOperation(invocation)!;
        var text = operation.Arguments.Single(x => x.Parameter!.Name == "text").Value;
        var pluralText = operation.Arguments.SingleOrDefault(x => x.Parameter!.Name == "pluralText")?.Value;
        string? GetConstant(IOperation value) => (value is IConversionOperation conversion ? conversion.Operand : value).ConstantValue is { HasValue: true, Value: string constant } ? constant : null;
        if (pluralText is null)
        {
            return GetConstant(text) is { } constant ? Plain(constant) : View(MsgIdShape.Create(HandlerParts.TryRead(text)!.Parts));
        }

        var pluralParts = HandlerParts.TryRead(pluralText)!.Parts;
        return View(GetConstant(text) is { } singular
            ? MsgIdShape.CreatePlural(pluralParts, singular)
            : MsgIdShape.CreatePlural(pluralParts, HandlerParts.TryRead(text)!.Parts));
    }

    private static string Plain(string msgId) => "plain " + Format(msgId);

    private static string View(object shape)
    {
        var fallbacks = ((Array)GetProperty(shape, "Fallbacks")!).Cast<object>().Select(x => "(" + string.Join(" ", FallbackProperties.Select(p => Format(GetProperty(x, p)))) + ")");
        return string.Join("; ", ShapeProperties.Where(x => x != "Fallbacks").Select(x => x + "=" + Format(GetProperty(shape, x)))) + "; Fallbacks=[" + string.Join(", ", fallbacks) + "]";
    }

    private static object? GetProperty(object instance, string name) => instance.GetType().GetProperty(name)!.GetValue(instance);

    private static string Format(object? value) => value switch
    {
        null => "<null>",
        string text => "\"" + text.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t") + "\"",
        Array array => "[" + string.Join(", ", array.Cast<object?>().Select(Format)) + "]",
        _ => Convert.ToString(value, CultureInfo.InvariantCulture)!,
    };
}
