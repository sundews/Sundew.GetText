// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AliasAnalyzerTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests;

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
/// The user's own wrapper methods, declared with <c>&lt;SundewGetTextAlias Include="Tr" As="L" /&gt;</c>: their bodies may pass their texts on,
/// and their calls are checked as those of the shorthand.
/// </summary>
public class AliasAnalyzerTest
{
    private const string AllAliases = "Tr=L||TrC=LC||TrN=LN||TrNC=LNC";

    private const string CallTemplate = """
        namespace Probe;

        using System;
        using System.Collections.Generic;
        using System.Runtime.CompilerServices;
        using Sundew.GetText;

        public static class Strings
        {
            public static LocalizedText Tr(LocalizeFormat text) => L(text);

            public static LocalizedText Tr(string text) => L(text);

            public static LocalizedText Tr(LocalizableText text) => L(text);

            public static LocalizedText Tr<T>(string text, T tag) => L(text);

            public static LocalizedText TrC(LocalizeFormat caption, string? menu = null) => LC(menu!, caption);

            public static LocalizedPlural TrN(LocalizeFormat one, LocalizeFormat many, long n, [CallerArgumentExpression(nameof(n))] string? e = null) => LocalizationManager.Current.Plural(Texts.Domain, one, many, n, e);

            public static LocalizedPlural TrN(string one, string many, long n) => LN(one, many, n);

            public static LocalizedPlural TrN(string one, LocalizeFormat many, long n) => LN(one, many, n);

            public static LocalizedPlural TrNC(LocalizeFormat many, LocalizeFormat one, string ctx, long n) => LNC(ctx, one, many, n);

            public static LocalizedPlural TrNC(LocalizeFormat many, LocalizeFormat one, string ctx, List<int> items) => LNC(ctx, one, many, items.Count);

            public static string Tr(ICatalog catalog, string text) => text;
        }

        public static class ShortStrings
        {
            public static string TrS(string text) => L(text).Text;

            public static LocalizedText Tx(this string text) => L(text);

            public static string TrArgs(ICatalog catalog, string one) => catalog.GetString(one);
        }

        public class Usage
        {
            private const string Constant = "Open";
            private readonly long n = 1;

            public object Run(string name, long count, bool flag, ICatalog catalog, List<int> items, int size)
            {
                BODY
            }
        }
        """;

    [Test]
    [Arguments("public static LocalizedText Tr(string text) => L(text);")]
    [Arguments("public static LocalizedText Tr(LocalizeFormat text) => L(text);")]
    [Arguments("public static string Tr(string text) => Texts.L(text).Text;")]
    [Arguments("public static LocalizedText Tr(string? text) { if (text is null) { throw new ArgumentNullException(nameof(text)); } return L(text!); }")]
    [Arguments("public static LocalizedText Tr(LocalizationManager manager, string text) => For(manager).L(text);")]
    [Arguments("public static LocalizedText Tr(this LocalizationManager manager, string text) => For(manager).L(text);")]
    [Arguments("public static LocalizedText Tr<T>(string text, T tag) => L(text);")]
    [Arguments("public static LocalizedText Tr(string text) { return Create(); LocalizedText Create() => L(text); }")]
    [Arguments("public static LocalizedText Tr(string text) { Func<LocalizedText> create = () => L(text); return create(); }")]
    [Arguments("public static LocalizedText Tr(string text) { return Create(text); static LocalizedText Create(string text) => L(text); }")]
    [Arguments("public static LocalizedText Outer() { return Tr(\"Open\"); static LocalizedText Tr(string text) => L(text); }")]
    [Arguments("public static LocalizedText TrC(string text, string context) => LC(context, text);")]
    [Arguments("public static LocalizedText TrC(string text, string? context = null) => context is not null ? LC(context, text) : L(text);")]
    [Arguments("public static LocalizedText TrC(string text, string? context = null) => context is null ? L(text) : LC(context, text);")]
    [Arguments("public static LocalizedText TrC(string text, string? context = null) { if (context is null) { return LocalizationManager.Current.Text(Texts.Domain, text); } return LC(context, text); }")]
    [Arguments("public static LocalizedText Tr(string text) => text.Length == 0 ? L(\"Empty\") : L(text);")]
    [Arguments("public static LocalizedText Tr(string text) => Tr(text, 1); public static LocalizedText Tr(string text, int x) => L(text);")]
    [Arguments("public static LocalizedText Tr(string text, int x) => L(text); public static LocalizedText Tr(int x, string text) => Tr(text, x);")]
    [Arguments("public static LocalizedText Tr(string text) => Tr(text, 1); public static LocalizedText Tr(string text, int x) => x == 0 ? Tr(text) : Tr(text, x, x); public static LocalizedText Tr(string text, int x, int y) => L(text);")]
    [Arguments("public static LocalizedText TrC(string text) => TrC(text, null); public static LocalizedText TrC(string text, string? context) => LC(context!, text);")]
    [Arguments("public static LocalizedPlural TrN(string one, string many, List<int> items) => TrN(many, items.Count, one); public static LocalizedPlural TrN(string many, long n, string one) => LN(one, many, n);")]
    [Arguments("public static LocalizedText TrC(string menu, LocalizeFormat caption) => LC(text: caption, context: menu);")]
    [Arguments("public static LocalizedPlural TrN(string one, LocalizeFormat many, int n) => LN(one, many, n);")]
    [Arguments("public static LocalizedPlural TrN(LocalizeFormat one, LocalizeFormat many, long n, [CallerArgumentExpression(nameof(n))] string? e = null) => LN(one, many, n, e);")]
    [Arguments("public static LocalizedPlural TrNC(string context, string one, string many, List<int> items) => LNC(context, one, many, items.Count);")]
    [Arguments("public static LocalizedText TrC(string context, string text) => LC(context, text); public static LocalizedText TrA(string category, string label) => TrC(category, label);")]
    public async Task Analyze_When_ADeclaredWrapperPassesItsTextsOn_Then_NothingIsReported(string members)
    {
        var project = CreateProject(Wrap(members));
        project.Properties["SundewGetTextAliases"] = AllAliases + "||TrA=LC";
        var withoutAliases = CreateProject(Wrap(members));
        withoutAliases.Properties.Remove("SundewGetTextAliases");

        (await AnalyzeAsync(project)).Should().BeEmpty();
        (await AnalyzeAsync(withoutAliases)).Select(x => x.Id).Should().NotBeEmpty().And.OnlyContain(x => x == "SGT0001");
    }

    [Test]
    [Arguments("public static LocalizedText Tr(string text, string other) => text.Length > 1 ? L(text) : L(other);", "other")]
    [Arguments("public static LocalizedText Tr(string text) => L(text.Trim());", "text.Trim()")]
    [Arguments("public static LocalizedText Tr(string text) { text = text.Trim(); return L(text); }", "text")]
    [Arguments("public static LocalizedText Tr(string text) { return Create(text); static LocalizedText Create(string value) => L(value); }", "value")]
    [Arguments("public static LocalizedText Tr(string text) => LC(\"Menu\", text);", "text")]
    [Arguments("public static LocalizedText TrC(string text) => LC(\"Menu\", text);", "text")]
    [Arguments("public static LocalizedText Tr(string context, string text) => LC(context, text);", "context,text")]
    [Arguments("public static LocalizedText TrC(string context, string text, bool flag) => flag ? LC(context, text) : LC(\"Menu\", text);", "text")]
    [Arguments("public static LocalizedText TrC(string context, string text, bool flag) => flag ? LC(context, text) : L(context);", "context")]
    [Arguments("public static LocalizedText TrN(string one, string many, long n) => n == 1 ? L(one) : L(many);", "one,many")]
    [Arguments("public static LocalizedText TrC(string text) => TrC(\"Menu\", text); public static LocalizedText TrC(string context, string text) => LC(context, text);", "text")]
    [Arguments("public static LocalizedText Tr(string text) => Tr(text.Trim(), 1); public static LocalizedText Tr(string text, int x) => L(text);", "text.Trim()")]
    [Arguments("public static LocalizedText Other(string text) => L(text);", "text")]
    [Arguments("public static Func<string, LocalizedText> Tr => text => L(text);", "text")]
    public async Task Analyze_When_ABodyLooksUpWhatItsCallsDoNotSay_Then_Sgt0001Stays(string members, string expectedArguments)
    {
        var diagnostics = await AnalyzeAsync(CreateProject(Wrap(members)));

        diagnostics.Select(x => x.Id).Distinct().Should().Equal("SGT0001");
        diagnostics.Select(GetSource).Should().Equal(expectedArguments.Split(','));
    }

    [Test]
    [Arguments("return Strings.Tr(\"Open\");", "")]
    [Arguments("return Strings.Tr(Constant);", "")]
    [Arguments("return Strings.Tr($\"Hello {name}\");", "")]
    [Arguments("return Strings.Tr(Localizable(\"Open\"));", "")]
    [Arguments("return Strings.Tr(\"Open\", name);", "")]
    [Arguments("return Strings.Tr(catalog, name);", "")]
    [Arguments("return \"Open\".Tx();", "")]
    [Arguments("return Strings.TrC(\"Open\");", "")]
    [Arguments("return Strings.TrC(\"Open\", null);", "")]
    [Arguments("return Strings.TrC($\"Hello {name}\", \"Menu\");", "")]
    [Arguments("return Strings.TrN(\"One file\", \"{0} files\", count);", "")]
    [Arguments("return Strings.TrN($\"{count} file\", $\"{count} files\", count);", "")]
    [Arguments("return Strings.TrNC(many: $\"{count} files\", one: $\"{count} file\", ctx: \"Disk\", n: count);", "")]
    [Arguments("return Strings.TrNC($\"{items.Count} files\", $\"{items.Count} file\", \"Disk\", items);", "")]
    [Arguments("return Strings.Tr(name);", "SGT0001:name")]
    [Arguments("return Strings.Tr(flag ? \"a\" : \"b\");", "SGT0001:flag ? \"a\" : \"b\"")]
    [Arguments("return Strings.Tr($\"Hello {name}\" + name);", "SGT0001:$\"Hello {name}\" + name")]
    [Arguments("return Strings.Tr(name, 5);", "SGT0001:name")]
    [Arguments("return ShortStrings.TrS(name);", "SGT0001:name")]
    [Arguments("return ShortStrings.TrS($\"Hello {name}\");", "SGT0001:$\"Hello {name}\"")]
    [Arguments("return name.Tx();", "SGT0001:name")]
    [Arguments("return ShortStrings.Tx(name);", "SGT0001:name")]
    [Arguments("return Strings.TrC(name, \"Menu\");", "SGT0001:name")]
    [Arguments("return Strings.TrC(menu: name, caption: \"Open\");", "SGT0001:menu: name")]
    [Arguments("return Strings.TrN(name, \"{0} files\", count);", "SGT0001:name")]
    [Arguments("return Strings.TrNC(name, \"One file\", \"Disk\", count);", "SGT0001:name")]
    [Arguments("return (Func<string, LocalizedText>)Strings.Tr;", "SGT0002:Strings.Tr")]
    [Arguments("return (Func<string, string>)ShortStrings.TrS;", "SGT0002:ShortStrings.TrS")]
    [Arguments("return Strings.TrN(\"One file\", \"{0} of {1} files\", count);", "SGT0003:\"{0} of {1} files\"")]
    [Arguments("return Strings.TrN(\"{name} file\", $\"{count} files\", count);", "SGT0003:\"{name} file\"")]
    [Arguments("return Strings.TrN($\"{count} file\", $\"{count} files\", size);", "SGT0004:size")]
    [Arguments("return Strings.TrN($\"{n} file\", $\"{n} files\", n: this.n);", "")]
    [Arguments("return Strings.TrNC($\"{count} files\", $\"{count} file\", \"Disk\", size);", "SGT0004:size")]
    [Arguments("return Strings.TrN($\"{name} file\", $\"{count} files\", count);", "SGT0005:$\"{name} file\"")]
    [Arguments("return Strings.TrNC($\"{items.Count} files\", $\"{name} file\", \"Disk\", items);", "SGT0005:$\"{name} file\"")]
    [Arguments("return Strings.Tr($\"Hello {name.Trim()}\");", "SGT0008:{name.Trim()}")]
    [Arguments("return Strings.TrC($\"{size} and {size:N1}\");", "SGT0009:{size:N1}")]
    [Arguments("return ShortStrings.TrS($\"Hello {Constant}\");", "SGT0010:$\"Hello {Constant}\"")]
    [Arguments("return Strings.TrN($\"{count} file\", $\"{count} files\", count, \"count\");", "SGT0011:\"count\"")]
    [Arguments("return (Func<LocalizeFormat, LocalizeFormat, long, string?, LocalizedPlural>)Strings.TrN;", "SGT0002:Strings.TrN,SGT0011:Strings.TrN")]
    public async Task Analyze_When_AnAliasIsCalled_Then_ItIsCheckedLikeItsShorthand(string body, string expected)
    {
        var project = CreateProject(CallTemplate.Replace("BODY", body));
        project.Properties["SundewGetTextAliases"] = AllAliases + "||TrS=L||Tx=L";

        var diagnostics = await AnalyzeAsync(project);

        string.Join(",", diagnostics.Select(x => x.Id + ":" + GetSource(x))).Should().Be(expected);
    }

    [Test]
    public async Task Analyze_When_AnAliasCallIsReported_Then_TheMessageNamesTheWrapperAndItsParameter()
    {
        var project = CreateProject(CallTemplate.Replace("BODY", "return Strings.TrC(name);"));
        project.Properties["SundewGetTextAliases"] = AllAliases + "||TrS=L||Tx=L";

        var diagnostics = await AnalyzeAsync(project);

        diagnostics.Single().GetMessage(CultureInfo.InvariantCulture).Should().StartWith("'caption' of 'TrC' is not a constant string");
    }

    [Test]
    [Arguments("public static LocalizedText Tr(string text) => LC(\"Menu\", text);", "return Tr(name);")]
    [Arguments("public static string Tr(string text) => text;", "return Tr(name);")]
    [Arguments("public static LocalizedText Tr(string text) => L(text); private static string Tr(int id, string text) => text;", "return Tr(1, name);")]
    public async Task Analyze_When_TheMethodCannotSayWhatItLooksUpOrWrapsNothing_Then_ItsCallsAreNotReported(string members, string body)
    {
        // sgx reports the calls of an alias that fixes a part (SGX0008); in the body, SGT0001 stays.
        var diagnostics = await AnalyzeAsync(CreateProject(Wrap(members + " public static object Run(string name) { " + body + " }")));

        diagnostics.Should().NotContain(x => GetSource(x) == "name");
    }

    [Test]
    [Arguments("public static LocalizedText Tr(string text) => Tr(text, 1); public static LocalizedText Tr(string text, int x) => L(text);", "Tr(name)")]
    [Arguments("public class Base { public virtual LocalizedText Tr(string text) => L(text); } public class Derived : Base { public override LocalizedText Tr(string text) => base.Tr(text); }", "new Derived().Tr(name)")]
    [Arguments("public abstract class Base { public abstract LocalizedText Tr(string text); } public class Middle : Base { public override LocalizedText Tr(string text) => L(text); } public class Derived : Middle { public override LocalizedText Tr(string text) => base.Tr(text); }", "((Base)new Derived()).Tr(name)")]
    [Arguments("public static LocalizedText Tr(string text) => Tr(text, 1); public static LocalizedText Tr(string text, int x) => TrA(text); public static LocalizedText TrA(string label) => TrA(label, 1); public static LocalizedText TrA(string label, int x) => L(label);", "Tr(name)")]
    [Arguments("public static string Tr(string text) => Tr(CatalogOf(), text); public static string Tr(ICatalog catalog, string text) => catalog.GetString(text); private static ICatalog CatalogOf() => throw new NotSupportedException();", "")]
    public async Task Analyze_When_AWrapperCallsAnotherOfItsName_Then_ItsBodyIsNotReportedAndItsCallsAreChecked(string members, string call)
    {
        var project = CreateProject(Wrap(members + (call.Length == 0 ? string.Empty : " public static object Run(string name) => " + call + ";")).Replace("public static class Strings", "public partial class Strings"));
        project.Properties["SundewGetTextAliases"] = AllAliases + "||TrA=L";

        var diagnostics = await AnalyzeAsync(project);

        diagnostics.Select(x => x.Id + ":" + GetSource(x)).Should().Equal(call.Length == 0 ? [] : ["SGT0001:name"]);
    }

    [Test]
    public void Analyze_When_ManyOverloadsCallEachOther_Then_ItEnds()
    {
        // No overload reaches the shorthand, so every one is looked at, but not every way through them: there are more than 24! ways.
        const int count = 24;
        var body = "{ " + string.Concat(Enumerable.Range(0, count).Select(x => "Tr(text" + string.Concat(Enumerable.Repeat(", 0", x)) + "); ")) + "return null!; }\n";
        var members = string.Concat(Enumerable.Range(0, count)
            .Select(x => "public static LocalizedText Tr(string text" + string.Concat(Enumerable.Range(0, x).Select(y => ", int p" + y.ToString(CultureInfo.InvariantCulture))) + ") " + body));

        var analysis = Task.Run(() => AnalyzeAsync(CreateProject(Wrap(members))));

        analysis.Wait(System.TimeSpan.FromSeconds(60)).Should().BeTrue();
        analysis.Result.Should().BeEmpty();
    }

    [Test]
    [Arguments("static string Tr(string key, System.Resources.ResourceManager r) => r.GetString(key)!;", "Tr(name, (System.Resources.ResourceManager)null!)")]
    [Arguments("static string Tr(string message, object arg) => string.Format(message, arg);", "Tr(name, (object)5)")]
    [Arguments("static string Tr(string message, object arg) => String.Format(message, arg);", "Tr(name, (object)5)")]
    [Arguments("static string Tr(string message, int x) { Console.Write(message); return message; }", "Tr(name, 5)")]
    [Arguments("static string Tr(string message, int x) => L(message, x); static string L(string a, int b) => a + b;", "Tr(name, 5)")]
    public async Task Analyze_When_AnUnrelatedMethodOfTheNameCallsALikeNamedMethod_Then_ItsCallsAreNotChecked(string member, string call)
    {
        var project = CreateProject(
            Wrap("public static LocalizedText Tr(string text) => L(text); public static LocalizedText Write(string text) => L(text);"),
            "namespace Probe; using System; public static class Other { " + member + " public static object Run(string name) => " + call + "; }");
        project.Properties["SundewGetTextAliases"] = AllAliases + "||Write=L";

        (await AnalyzeAsync(project)).Should().BeEmpty();
    }

    [Test]
    public async Task Analyze_When_TheWrapperCallsACatalogOfItsOwn_Then_ItsCallsAreChecked()
    {
        var project = CreateProject(Wrap("public static string Tr(string text, Catalog catalog) => catalog.GetString(text); public static object Run(string name, Catalog catalog) => Tr(name, catalog);"));

        (await AnalyzeAsync(project)).Select(x => x.Id + ":" + GetSource(x)).Should().Equal("SGT0001:name");
    }

    [Test]
    public async Task Analyze_When_ACatalogWrapperFormatsWithItsOwnArguments_Then_OnlyItsTextsMustBeConstant()
    {
        var project = CreateProject(Wrap("""
            public static string TrN(string one, string many, long n, params object[] args) => CatalogOf().GetPluralString(one, many, n, args);

            private static ICatalog CatalogOf() => throw new NotSupportedException();

            public static object Run(string name, long n) => new object[] { TrN("One file in {1}", "{0} files in {1}", n, n, name), TrN("One file", name, n) };
            """));

        var diagnostics = await AnalyzeAsync(project);

        diagnostics.Select(x => x.Id + ":" + GetSource(x)).Should().Equal("SGT0001:name");
    }

    [Test]
    [Arguments("public static LocalizedPlural TrN(string one, string many, long n) => LN(one, many, n);", true)]
    [Arguments("public static string TrN(string one, string many, long n) => Texts.LN(one!, (many), n).Text;", true)]
    [Arguments("public static string TrN(string one, string many, long n) => LocalizationManager.Current.GetPluralString(Texts.Domain, one, many, n);", true)]
    [Arguments("public static LocalizedPlural TrN(string one, string many, long n) => LocalizationManager.Current.Plural(Texts.Domain, text: one, pluralText: many, count: n);", true)]
    [Arguments("public static LocalizedPlural TrN(string one, string many, long n) { ArgumentException.ThrowIfNullOrEmpty(one); if (many is null || many.Length == 0) { throw new ArgumentException(many, nameof(many)); } return LN(one, many, n); }", true)]
    [Arguments("public static LocalizedPlural TrN(string one, string many, long n) { return Create(one, many); LocalizedPlural Create(string one, string many) => LN(one, many, n); }", true)]
    [Arguments("public static LocalizedPlural TrN(string one, string many, long n) => TrN(one, many, n, 0); public static LocalizedPlural TrN(string one, string many, long n, int x) => LN(one, many, n);", true)]
    [Arguments("public static LocalizedPlural TrN(string one, string many, long n) { var plural = LN(one, many, n); plural.Count = n; return plural; }", true)]
    [Arguments("public static string TrN(string one, string many, long n, params object[] args) => string.Format(LN(one, many, n), args);", false)]
    [Arguments("public static string TrN(string one, string many, long n, params object[] args) { var format = LN(one, many, n).Text; return string.Format(format, args); }", false)]
    [Arguments("public static string TrN(string one, string many, long n, params object[] args) => args.Length == 0 ? LN(one, many, n) : LocalizationManager.Current.GetFormattedPluralString(Texts.Domain, null, one, many, n, args);", false)]
    [Arguments("public static string TrN(string one, string many, long n, params object[] args) => args.Length == 0 ? LN(one, many, n) : string.Format(n == 1 ? one : many, args);", false)]
    [Arguments("public static string TrN(string one, string many, long n) => n == 1 ? L(one) : LN(one, many, n);", false)]
    [Arguments("public static string TrN(string one, string many, long n) => TrN(one, many, n, n); public static string TrN(string one, string many, long n, params object[] args) => string.Format(LN(one, many, n), args);", false)]
    [Arguments("public static string TrN(string one, string many, long n) => LN(one, many, n).Text.Replace(\"{1}\", \"all\");", false)]
    [Arguments("public static string TrN(string one, string many, long n, params object[] args) { string format; if (args.Length == 0) { format = LN(one, many, n); } else { format = LN(one, many, n).Text.Trim(); } return string.Format(format, args); }", false)]
    [Arguments("public static string TrN(string one, string many, long n, params object[] args) => string.Format(args.Length switch { 0 => LN(one, many, n).Text, _ => \"- \" + LN(one, many, n).Text }, args);", false)]
    [Arguments("public static string TrN(string one, string many, long n, params object[] args) => Fill(LN(one, many, n), args); private static string Fill(string template, params object[] args) => string.Format(template, args);", false)]
    [Arguments("public static string TrN(string one, string many, long n, params object[] args) => LN(one, many, n).Text.Trim().Replace(\"{1}\", \"all\");", false)]
    [Arguments("public static string TrN(string one, string many, long n, params object[] args) => System.Text.RegularExpressions.Regex.Replace(LN(one, many, n), \"[{]1[}]\", \"all\");", false)]
    [Arguments("public static string TrN(string one, string many, long n) { string text; text = LN(one, many, n).Text.Trim(); return \"- \" + text; }", true)]
    public async Task Analyze_When_AWrapperOfPluralsMayFormatItsTextsItself_Then_APlaceholderWithoutAValueIsNotReported(string members, bool isReported)
    {
        var project = CreateProject(Wrap(members + " public static object Run(long n) => TrN(\"One file\", \"{0} of {1} files\", n);"));

        var diagnostics = await AnalyzeAsync(project);

        diagnostics.Where(x => x.Id != "SGT0001").Select(x => x.Id + ":" + x.Severity + ":" + GetSource(x)).Should().Equal(isReported ? ["SGT0003:Error:\"{0} of {1} files\""] : []);
    }

    [Test]
    [Arguments("public class Second : IStrings { public string TrN(string one, string many, long n) => LN(one, many, n); }", true)]
    [Arguments("public class Second : IStrings { public string TrN(string one, string many, long n) => many; }", true)]
    [Arguments("public class Second : IStrings { public string TrN(string one, string many, long n) => string.Format(LN(one, many, n), n, 5); }", false)]
    public async Task Analyze_When_AnImplementationFormatsItsPluralsItself_Then_TheCallsThroughTheInterfaceAreNotReported(string second, bool isReported)
    {
        var project = CreateProject("namespace Probe; using Sundew.GetText; public interface IStrings { string TrN(string one, string many, long n); } public class First : IStrings { public string TrN(string one, string many, long n) => LN(one, many, n); } "
            + second + " public static class Usage { public static object Run(IStrings strings, long n) => strings.TrN(\"One file\", \"{0} of {1} files\", n); }");

        (await AnalyzeAsync(project)).Select(x => x.Id).Should().Equal(isReported ? ["SGT0003"] : []);
    }

    [Test]
    [Arguments("public static LocalizedPlural TrN(string one, string many, long n) => TrB(one, many, n);", "public static LocalizedPlural TrB(string one, string many, long n) => LN(one, many, n);", true)]
    [Arguments("public static string TrN(string one, string many, long n) => TrB(one, many, n);", "public static string TrB(string one, string many, long n) => string.Format(LN(one, many, n), n, n);", false)]
    [Arguments("public static LocalizedPlural TrN(string one, string many, long n) => TrN(one, many, n, 0);", "public static LocalizedPlural TrN(string one, string many, long n, int x) => LN(one, many, n);", true)]
    [Arguments("public static string TrN(string one, string many, long n) => TrN(one, many, n, 0);", "public static string TrN(string one, string many, long n, int x) => string.Format(LN(one, many, n), n, x);", false)]
    [Arguments("public static LocalizedPlural TrN(string one, string many, long n) => TrB(one, many, n); public static LocalizedPlural TrB(string one, string many, long n) => TrN(one, many, n, 0);", "public static LocalizedPlural TrN(string one, string many, long n, int x) => LN(one, many, n);", true)]
    public async Task Analyze_When_AWrapperCallsAnotherInAnotherFile_Then_ItsCallsAreCheckedAsInOneFile(string wrapper, string target, bool isReported)
    {
        static string Part(string members) => Wrap(members).Replace("static class", "static partial class");
        var project = CreateProject(Part(wrapper), Part(target), Part("public static object Run(long n) => TrN(\"One file\", \"{0} of {1} files\", n);"));
        project.Properties["SundewGetTextAliases"] = "TrN=LN||TrB=LN";

        (await AnalyzeAsync(project)).Select(x => x.Id).Should().Equal(isReported ? ["SGT0003"] : []);
    }

    [Test]
    public async Task Analyze_When_TwoAliasesCallEachOther_Then_TheCallsAreCheckedWhicheverIsReadFirst()
    {
        // The analyzer reads the wrappers in the order in which it comes across their calls, which differs from run to run.
        const string Usings = "namespace Probe; using Sundew.GetText; ";
        string[] sources =
        [
            Usings + "public static class First { public static LocalizedPlural TrN(string one, string many, long n) => Second.TrB(n, many, one); public static LocalizedPlural TrN(string one, string many, long n, int x) => LN(one, many, n); }",
            Usings + "public static class Second { public static LocalizedPlural TrB(long n, string many, string one) => First.TrN(one, many, n, 0); }",
            Usings + "public static class UsesTrN { public static object Run(long n) => First.TrN(\"One file\", \"{0} of {1} files\", n); }",
            Usings + "public static class UsesTrB { public static object Run(long n) => Second.TrB(n, \"{0} of {1} files\", \"One file\"); }",
        ];
        for (var run = 0; run < 24; run++)
        {
            var project = CreateProject([.. sources.Skip(run % 4), .. sources.Take(run % 4)]);
            project.Properties["SundewGetTextAliases"] = "TrN=LN||TrB=LN";

            (await AnalyzeAsync(project)).Select(x => x.Id + ":" + GetSource(x)).Should().Equal(["SGT0003:\"{0} of {1} files\"", "SGT0003:\"{0} of {1} files\""], "of run {0}", run);
        }
    }

    [Test]
    public async Task Analyze_When_AnOverrideCallsItsBaseInAnotherFile_Then_ItsCallsAreChecked()
    {
        const string Usings = "namespace Probe; using Sundew.GetText; ";
        var project = CreateProject(
            Usings + "public class Special : General { public override LocalizedPlural TrN(string one, string many, long n) => base.TrN(one, many, n); }",
            Usings + "public class General { public virtual LocalizedPlural TrN(string one, string many, long n) => LN(one, many, n); }",
            Usings + "public static class Usage { public static object Run(Special special, long n) => special.TrN(\"One file\", \"{0} of {1} files\", n); }");

        (await AnalyzeAsync(project)).Select(x => x.Id).Should().Equal("SGT0003");
    }

    [Test]
    [Arguments("TrN=LN", "public static string Own(long n) => TrN(\"One file\", \"{0} of {1} files\", n);", "SGT0012:TrN(\"One file\", \"{0} of {1} files\", n)")]
    [Arguments("TrN=LN||TrOwn=LN", "public static LocalizedPlural TrOwn(string one, string many, long n) => TrN(one, many, n); public static object Run(long n) => TrOwn(\"One file\", \"{0} of {1} files\", n);", "SGT0012:TrN(one, many, n)")]
    [Arguments("TrN=LN||TrOwn=LN", "public static LocalizedPlural TrOwn(string one, string many, long n) => Library.Other.TrN(one, many, n); public static LocalizedPlural TrN(string one, string many, long n) => LN(one, many, n); public static object Run(long n) => TrOwn(\"One file\", \"{0} of {1} files\", n);", "SGT0012:Library.Other.TrN(one, many, n)")]
    public async Task Analyze_When_AWrapperOfAnotherProjectGetsThePlural_Then_ItsPlaceholdersAreNotReported(string aliases, string members, string expected)
    {
        // Its body is not seen, so it may format the texts with more values.
        var library = new TestProject("namespace Library; using Sundew.GetText; public static class Other { public static LocalizedPlural TrN(string one, string many, long n) => LN(\"One\", $\"{n}\", n); }") { AssemblyName = "Library" + System.Guid.NewGuid().ToString("N") };
        library.Properties["RootNamespace"] = "Library";
        using var stream = new MemoryStream();
        GeneratorHarness.Run(library).OutputCompilation.Emit(stream).Success.Should().BeTrue();
        var project = CreateProject(Wrap(members).Replace("using Sundew.GetText;", "using Sundew.GetText; using static Library.Other;"));
        project.Properties["SundewGetTextAliases"] = aliases;
        project.References.Add(MetadataReference.CreateFromImage(stream.ToArray()));

        (await AnalyzeAsync(project)).Select(x => x.Id + ":" + GetSource(x)).Should().Equal(expected);
    }

    [Test]
    public async Task Analyze_When_TheWrapperIsPartial_Then_ItsImplementationIsRead()
    {
        var project = CreateProject(
            "namespace Probe; using Sundew.GetText; public static partial class Strings { public static partial LocalizedText TrC(string text, string? context = null); }",
            "namespace Probe; using Sundew.GetText; public static partial class Strings { public static partial LocalizedText TrC(string text, string? context) => LC(context!, text); }",
            "namespace Probe; public static class Usage { public static object Run(string name) => new object[] { Strings.TrC(\"Open\"), Strings.TrC(\"Open\", name), Strings.TrC(name + 1) }; }");

        var diagnostics = await AnalyzeAsync(project);

        diagnostics.Select(x => x.Id + ":" + GetSource(x)).Should().BeEquivalentTo("SGT0001:name", "SGT0001:name + 1");
    }

    [Test]
    [Arguments("public interface IStrings { LocalizedText TrC(string context, string text); } public class Strings : IStrings { public LocalizedText TrC(string context, string text) => LC(context, text); }")]
    [Arguments("public interface IStrings { LocalizedText TrC(string context, string text); } public class Strings : IStrings { LocalizedText IStrings.TrC(string context, string text) => LC(context, text); }")]
    [Arguments("public interface IBase<T> { LocalizedText TrC(string context, T text); } public interface IStrings : IBase<string> { } public class Strings : IStrings { public LocalizedText TrC(string context, string text) => LC(context, text); }")]
    [Arguments("public abstract class IStrings { public abstract LocalizedText TrC(string context, string text); } public class Strings : IStrings { public override LocalizedText TrC(string context, string text) => LC(context, text); }")]
    public async Task Analyze_When_TheWrapperIsCalledThroughAnInterfaceOrABaseClass_Then_ItsImplementationIsRead(string declarations)
    {
        var project = CreateProject("namespace Probe; using Sundew.GetText; " + declarations + " public static class Usage { public static object Run(IStrings strings, string name) => new object[] { strings.TrC(\"Menu\", \"Open\"), strings.TrC(\"Menu\", name) }; }");

        var diagnostics = await AnalyzeAsync(project);

        diagnostics.Select(x => x.Id + ":" + GetSource(x)).Should().Equal("SGT0001:name");
    }

    [Test]
    public async Task Analyze_When_ImplementationsUseTheParametersDifferently_Then_TheCallsThroughTheInterfaceAreNotChecked()
    {
        var project = CreateProject("""
            namespace Probe;
            using Sundew.GetText;
            public interface IStrings { LocalizedText TrC(string a, string b); }
            public class First : IStrings { public LocalizedText TrC(string a, string b) => LC(a, b); }
            public class Second : IStrings { public LocalizedText TrC(string a, string b) => LC(b, a); }
            public static class Usage { public static object Run(IStrings strings, string name) => strings.TrC("Menu", name); }
            """);

        (await AnalyzeAsync(project)).Should().BeEmpty();
    }

    [Test]
    [Arguments("public class Second : IStrings { public LocalizedText Tr(string text) => throw new System.NotSupportedException(); }", "SGT0001:name")]
    [Arguments("public class Second : IStrings { public LocalizedText Tr(string text) => null!; }", "SGT0001:name")]
    [Arguments("public class Second(IStrings inner) : IStrings { public LocalizedText Tr(string text) => inner.Tr(text); }", "SGT0001:name")]
    [Arguments("public class Second : IStrings { public LocalizedText Tr(string text) => LC(\"Menu\", text); }", "SGT0001:text")]
    public async Task Analyze_When_OneImplementationWrapsNothingOrPassesTheTextToAnother_Then_TheCallsThroughTheInterfaceAreStillChecked(string second, string expected)
    {
        var project = CreateProject("namespace Probe; using Sundew.GetText; public interface IStrings { LocalizedText Tr(string text); } public class First : IStrings { public LocalizedText Tr(string text) => L(text); } "
            + second + " public static class Usage { public static object Run(IStrings strings, string name) => strings.Tr(name); }");

        (await AnalyzeAsync(project)).Select(x => x.Id + ":" + GetSource(x)).Should().Equal(expected);
    }

    [Test]
    [Arguments("public static object Run(string name, int n) { Console.Write(name); Console.Write($\"Progress {n}\"); return new List<string>(); }", "")]
    [Arguments("public static void Run(List<string> list) => list.ForEach(Console.Write);", "")]
    [Arguments("public static object Run(string name) => Library.Strings.Write(name);", "SGT0012:Library.Strings.Write(name)")]
    [Arguments("public static LocalizedText Write(string text) => Library.Strings.Write(text); public static object Run(string name) => new object[] { Write(name), Library.Strings.Write(name + 1) };", "SGT0012:Library.Strings.Write(text),SGT0001:name,SGT0012:Library.Strings.Write(name + 1)")]
    [Arguments("public class Own : Library.Service { public override LocalizedText WriteC(string caption, string category) => base.WriteC(caption, category); } public static object Run(string name) => new Own().WriteC(\"Open\", name);", "SGT0001:name")]
    [Arguments("public static LocalizedText Write(string caption) => Library.StringExtensions.Write(caption, 1); public static LocalizedText Write(int x, string caption) => caption.Write(x); public static object Run(string name) => Write(1, name);", "SGT0012:Library.StringExtensions.Write(caption, 1),SGT0012:caption.Write(x),SGT0001:name")]
    public async Task Analyze_When_TheProjectDoesNotDeclareTheWrapper_Then_OnlyAssembliesThatUseSundewGetTextHaveOne(string members, string expected)
    {
        var library = new TestProject("""
            namespace Library;
            using Sundew.GetText;
            public static class Strings
            {
                public static LocalizedText Write(string text) => L("Library");
            }
            public static class StringExtensions
            {
                public static LocalizedText Write(this string text, int x) => L("Library");
            }
            public class Service
            {
                public virtual LocalizedText WriteC(string text, string context) => L("Library");
            }
            """) { AssemblyName = "Library" + System.Guid.NewGuid().ToString("N") };
        library.Properties["RootNamespace"] = "Library";
        using var stream = new MemoryStream();
        GeneratorHarness.Run(library).OutputCompilation.Emit(stream).Success.Should().BeTrue();
        var project = CreateProject(Wrap(members).Replace("using Sundew.GetText;", "using Sundew.GetText; using Library;"));
        project.Properties["SundewGetTextAliases"] = "Write=L||WriteC=LC";
        project.References.Add(MetadataReference.CreateFromImage(stream.ToArray()));

        var diagnostics = await AnalyzeAsync(project);

        string.Join(",", diagnostics.Select(x => x.Id + ":" + GetSource(x))).Should().Be(expected);
    }

    [Test]
    [Arguments("Tr=L", "Strings.Tr(name)", "SGT0012:Strings.Tr(name)")]
    [Arguments("Tr=L", "Strings.Tr(\"Open\")", "SGT0012:Strings.Tr(\"Open\")")]
    [Arguments("TrS=L", "Strings.TrS(name)", "SGT0012:Strings.TrS(name)")]
    [Arguments("Show=L", "Strings.Show(name)", "SGT0001:name")]
    [Arguments("TrC=LC", "Strings.TrC(name, \"Menu\")", "SGT0012:Strings.TrC(name, \"Menu\")")]
    [Arguments("TrN=LN", "Strings.TrN(\"One file in {1}\", \"{0} files in {1}\", 2, name)", "SGT0012:Strings.TrN(\"One file in {1}\", \"{0} files in {1}\", 2, name)")]
    [Arguments("TrN=LN", "Strings.TrN(name, \"{0} files\", 2)", "SGT0012:Strings.TrN(name, \"{0} files\", 2)")]
    [Arguments("Count=L", "Strings.Count(5)", "")]
    [Arguments("", "Strings.Tr(name)", "")]
    public async Task Analyze_When_TheWrapperIsInAReferencedAssembly_Then_ItsCallsAreReadByTheShapeOfTheAlias(string aliases, string call, string expected)
    {
        var library = new TestProject("""
            namespace Library;
            using Sundew.GetText;
            public static class Strings
            {
                public static LocalizedText Tr(string caption) => L("Library");
                public static LocalizedText TrC(string text, string context) => L("Library");
                public static LocalizedText TrN(string one, string many, long n, params object[] args) => L("Library");
                public static string TrS(string text) => L("Library");
                public static object Show(string text) => text;
                public static int Count(int n) => n;
            }
            """) { AssemblyName = "Library" + System.Guid.NewGuid().ToString("N") };
        library.Properties["RootNamespace"] = "Library";
        using var stream = new MemoryStream();
        GeneratorHarness.Run(library).OutputCompilation.Emit(stream).Success.Should().BeTrue();
        var project = CreateProject("namespace Probe; using Library; public static class Usage { public static object Run(string name) => " + call + "; }");
        project.Properties["SundewGetTextAliases"] = aliases;
        project.References.Add(MetadataReference.CreateFromImage(stream.ToArray()));

        var diagnostics = await AnalyzeAsync(project);

        string.Join(",", diagnostics.Select(x => x.Id + ":" + GetSource(x))).Should().Be(expected);
    }

    [Test]
    public async Task Analyze_When_TheProjectDeclaresTheWrapper_Then_AMethodOfAnotherAssemblyWithItsNameIsNotChecked()
    {
        var project = CreateProject(Wrap("public static LocalizedText Write(string text) => L(text); public static void Run(string name) { Console.Write(name); Write(name + 1); }"));
        project.Properties["SundewGetTextAliases"] = "Write=L";

        var diagnostics = await AnalyzeAsync(project);

        diagnostics.Select(x => x.Id + ":" + GetSource(x)).Should().Equal("SGT0001:name + 1");
    }

    [Test]
    [Arguments("Tr=")]
    [Arguments("Tr=X")]
    [Arguments("Tr=l")]
    [Arguments("Tr")]
    [Arguments("=L")]
    [Arguments("")]
    [Arguments("L=L||Bad(x)=L||||==")]
    [Arguments("L=LC||LC=L||Tr=Tr||X=Tr||L=Text||Localizable=L||L=")]
    public async Task Analyze_When_AnAliasCannotBeUsed_Then_ItIsIgnoredAndOnlyTheBodyIsReported(string aliases)
    {
        // sgx reports the item (SGX0021), so the analyzer does not report it again.
        var project = CreateProject(Wrap("public static LocalizedText Tr(string text) => L(text); public static object Run(string name) => Tr(name);"));
        project.Properties["SundewGetTextAliases"] = aliases;

        var diagnostics = await AnalyzeAsync(project);

        diagnostics.Select(x => x.Id + ":" + GetSource(x)).Should().Equal("SGT0001:text");
    }

    [Test]
    [Arguments("L=Tr")]
    [Arguments(" L = Tr ")]
    [Arguments("L=Tr||L=Translate||Tr=L")]
    [Arguments("L=LC||L=Text||L=||X=Tr||L=Tr;Translate||L=Tr")]
    public async Task Analyze_When_TheShapeOfAnAliasIsWrittenFirst_Then_ItIsTheSameAlias(string aliases)
    {
        var project = CreateProject(Wrap("public static LocalizedText Tr(string text) => L(text); public static object Run(string name) => Tr(name);"));
        project.Properties["SundewGetTextAliases"] = aliases;

        var diagnostics = await AnalyzeAsync(project);

        diagnostics.Select(x => x.Id + ":" + GetSource(x)).Should().Equal("SGT0001:name");
    }

    [Test]
    public async Task Analyze_When_SeveralAliasesHaveTheSameShapeFirst_Then_AllCount()
    {
        var project = CreateProject(Wrap("""
            public static LocalizedText Tr(string text) => L(text);
            public static LocalizedText Translate(string text) => L(text);
            public static LocalizedText Menu(string context, string text) => LC(context, text);
            public static LocalizedPlural Many(string one, string many, long n) => LN(one, many, n);
            public static LocalizedPlural ManyIn(string context, string one, string many, long n) => LNC(context, one, many, n);
            public static object Run(string name) => new object[] { Tr(name), Translate(name), Menu("Menu", name), Many(name, "{0} files", 2), ManyIn("Disk", name, "{0} files", 2) };
            """));
        project.Properties["SundewGetTextAliases"] = "L=Tr||L=Translate||LC=Menu||LN=Many||LNC=ManyIn";

        var diagnostics = await AnalyzeAsync(project);

        diagnostics.Select(x => x.Id + ":" + GetSource(x)).Should().Equal(Enumerable.Repeat("SGT0001:name", 5));
    }

    [Test]
    public async Task Analyze_When_AnAliasIsGivenTwice_Then_TheFirstThatCanBeUsedWins()
    {
        var project = CreateProject(Wrap("public static LocalizedText Tr(string text) => L(text);"));
        project.Properties["SundewGetTextAliases"] = "Tr=X|| Tr =   L  ||Tr=LC";

        (await AnalyzeAsync(project)).Should().BeEmpty();
    }

    [Test]
    public async Task Analyze_When_AliasesCallEachOther_Then_ItEnds()
    {
        var project = CreateProject(Wrap("public static LocalizedText Tr(string text, int depth) => TrB(text, depth); public static LocalizedText TrB(string text, int depth) => depth == 0 ? L(text) : Tr(text, depth - 1);"));
        project.Properties["SundewGetTextAliases"] = "Tr=L||TrB=L";

        (await AnalyzeAsync(project)).Should().BeEmpty();
    }

    [Test]
    public void Run_When_TheAliasesChange_Then_TheGeneratorsStepsAreUnchanged()
    {
        var project = CreateProject(Wrap("public static LocalizedText Tr(string text) => L(text);"));
        var result = GeneratorHarness.Run(project);
        var options = project.Properties.ToDictionary(x => "build_property." + x.Key, x => x.Value);
        options["build_property.SundewGetTextAliases"] = "Tr=L||Other=LC";

        var driver = result.Driver.WithUpdatedAnalyzerConfigOptions(new TestAnalyzerConfigOptionsProvider(options)).RunGenerators(result.InputCompilation);

        var run = driver.GetRunResult().Results.Single(x => x.Generator.GetGeneratorType() == typeof(LocalizationGenerator));
        run.TrackedSteps[LocalizationGenerator.ProjectStep].SelectMany(x => x.Outputs).Select(x => x.Reason)
            .Should().NotBeEmpty().And.OnlyContain(x => x == IncrementalStepRunReason.Cached || x == IncrementalStepRunReason.Unchanged);
        run.TrackedOutputSteps.SelectMany(x => x.Value).SelectMany(x => x.Outputs).Select(x => x.Reason)
            .Should().NotBeEmpty().And.OnlyContain(x => x == IncrementalStepRunReason.Cached || x == IncrementalStepRunReason.Unchanged);
    }

    private static TestProject CreateProject(params string[] sources)
    {
        var project = new TestProject(sources);
        project.Properties["SundewGetTextAliases"] = AllAliases;
        return project;
    }

    private static string Wrap(string members)
    {
        return "namespace Probe;\nusing System;\nusing System.Collections.Generic;\nusing System.Runtime.CompilerServices;\nusing Sundew.GetText;\npublic static class Strings\n{\n" + members + "\n}\n";
    }

    private static string GetSource(Diagnostic diagnostic)
    {
        return diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan);
    }

    private static async Task<Diagnostic[]> AnalyzeAsync(TestProject project)
    {
        var result = GeneratorHarness.Run(project);
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        return (await result.GetAnalyzerDiagnosticsAsync()).OrderBy(x => x.Location.SourceSpan.Start).ThenBy(x => x.Id, System.StringComparer.Ordinal).ToArray();
    }
}
