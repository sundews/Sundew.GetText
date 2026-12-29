// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ValueConverterAnalyzerTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests;

using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Sundew.GetText.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// SGT0013: a value converter that returns a translated string, which a plain binding does not translate again after a language change.
/// </summary>
public class ValueConverterAnalyzerTest
{
    private const string Frameworks = """
        namespace Avalonia.Data.Converters
        {
            using System;
            using System.Collections.Generic;
            using System.Globalization;

            public interface IValueConverter
            {
                object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture);

                object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture);
            }

            public interface IMultiValueConverter
            {
                object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture);
            }

            public class FuncValueConverter<TIn, TOut> : IValueConverter
            {
                public FuncValueConverter(Func<TIn?, TOut> convert)
                {
                }

                public FuncValueConverter(Func<TIn?, TOut> convert, Func<TOut?, TIn> convertBack)
                {
                }

                public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => null;

                public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => null;
            }

            public class FuncMultiValueConverter<TIn, TOut>
            {
                public FuncMultiValueConverter(Func<IEnumerable<TIn?>, TOut> convert)
                {
                }
            }
        }

        namespace System.Windows.Data
        {
            using System;
            using System.Globalization;

            public interface IValueConverter
            {
                object Convert(object value, Type targetType, object parameter, CultureInfo culture);

                object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture);
            }
        }

        namespace Microsoft.UI.Xaml.Data
        {
            using System;

            public interface IValueConverter
            {
                object Convert(object value, Type targetType, object parameter, string language);

                object ConvertBack(object value, Type targetType, object parameter, string language);
            }
        }
        """;

    private const string ConverterTemplate = """
        namespace Probe;

        using System;
        using System.Globalization;
        using Avalonia.Data.Converters;
        using Sundew.GetText;

        public class StatusToText : IValueConverter
        {
            private readonly LocalizationManager manager = LocalizationManager.Default;

            public LocalizedText? Live { get; set; }

            public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            {
                BODY
            }

            public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            {
                return L("Back").Text;
            }

            public string Other() => L("Other").Text;

            private static string Name(object? value) => L("Name").Text;
        }
        """;

    private const string MemberTemplate = """
        namespace Probe;

        using System;
        using System.Collections.Generic;
        using System.Globalization;
        using System.Linq;
        using Sundew.GetText;

        MEMBERS
        """;

    [Test]
    [Arguments("return L(\"Open\").Text;", "L(\"Open\").Text")]
    [Arguments("return L($\"Open {value}\").Text;", "L($\"Open {value}\").Text")]
    [Arguments("return LN(\"{0} file\", \"{0} files\", 2).Text;", "LN(\"{0} file\", \"{0} files\", 2).Text")]
    [Arguments("return L(\"Open\").ToString();", "L(\"Open\").ToString()")]
    [Arguments("return (string?)L(\"Open\");", "(string?)L(\"Open\")")]
    [Arguments("return ((ILocalized)L(\"Open\")).Text;", "((ILocalized)L(\"Open\")).Text")]
    [Arguments("return this.manager.GetString(\"Domain\", \"Open\");", "this.manager.GetString(\"Domain\", \"Open\")")]
    [Arguments("return this.manager.GetPluralString(\"Domain\", \"{0} file\", \"{0} files\", 2);", "this.manager.GetPluralString(\"Domain\", \"{0} file\", \"{0} files\", 2)")]
    [Arguments("return this.manager.GetEnumString(DayOfWeek.Monday);", "this.manager.GetEnumString(DayOfWeek.Monday)")]
    [Arguments("return this.Live?.Text;", "this.Live?.Text")]
    [Arguments("return this.Live?.Text ?? \"none\";", "this.Live?.Text")]
    [Arguments("return this.Live ?? \"none\";", "this.Live")]
    [Arguments("return this.Live ?? value?.ToString();", "this.Live")]
    [Arguments("return this.Live ?? (object)\"none\";", "")]
    [Arguments("return this.Live ?? L(\"Open\");", "")]
    [Arguments("return value is null ? \"\" : L(\"Open\");", "L(\"Open\")")]
    [Arguments("return value is null ? \"\" : (object)L(\"Open\");", "")]
    [Arguments("return value is null ? null : (L(\"Open\").Text);", "L(\"Open\").Text")]
    [Arguments("return value is null ? L(\"None\").Text : L(\"Some\").Text;", "L(\"None\").Text|L(\"Some\").Text")]
    [Arguments("return value switch { 1 => L(\"One\").Text, 2 => Localizable(\"Two\"), _ => (object)L(\"More\").Text };", "L(\"One\").Text|L(\"More\").Text")]
    [Arguments("if (value is null) { return L(\"None\").Text; } return null;", "L(\"None\").Text")]
    [Arguments("return Localizable(\"Open\");", "")]
    [Arguments("return L(\"Open\");", "")]
    [Arguments("return this.Live;", "")]
    [Arguments("return value?.ToString();", "")]
    [Arguments("return this.manager.ToString();", "")]
    [Arguments("return this.manager.Culture.ToString();", "")]
    [Arguments("return L(\"Open\").Id;", "")]
    [Arguments("return L(\"Open\").Text.Length;", "")]
    [Arguments("return \"- \" + L(\"Open\").Text;", "")]
    [Arguments("return Name(value);", "")]
    [Arguments("Func<string> later = () => L(\"Open\").Text; return later;", "")]
    [Arguments("string Local() => L(\"Open\").Text; return Local().Length;", "")]
    [Arguments("throw new InvalidOperationException(L(\"Open\").Text);", "")]
    public async Task Analyze_When_AConverterReturns_Then_EachTranslatedStringIsReported(string body, string expected)
    {
        var diagnostics = await AnalyzeAsync(ConverterTemplate.Replace("BODY", body));

        diagnostics.Select(x => x.Id).Distinct().Should().Equal(expected.Length == 0 ? [] : ["SGT0013"]);
        diagnostics.Select(GetText).Should().Equal(expected.Length == 0 ? [] : expected.Split('|'));
    }

    [Test]
    public async Task Analyze_When_Reported_Then_ItIsAWarningThatNamesTheConverterAndTheWayOut()
    {
        var diagnostics = await AnalyzeAsync(ConverterTemplate.Replace("BODY", "return L(\"Open\").Text;"));

        diagnostics.Should().ContainSingle();
        diagnostics[0].Severity.Should().Be(DiagnosticSeverity.Warning);
        diagnostics[0].GetMessage(CultureInfo.InvariantCulture).Should().Be(
            "The converter 'StatusToText' returns a string that is translated already, so in a plain binding, such as {Binding Status, Converter=...}, it stays in the old language after a language change; return Localizable(...), or the live text itself, as an object instead of a string, and use the converter as the Converter of {sgt:Localize}");
    }

    [Test]
    [Arguments("public class C : System.Windows.Data.IValueConverter { public object Convert(object value, Type t, object p, CultureInfo c) => L(\"Open\").Text; public object ConvertBack(object value, Type t, object p, CultureInfo c) => L(\"Back\").Text; }", "C")]
    [Arguments("public class C : Microsoft.UI.Xaml.Data.IValueConverter { public object Convert(object value, Type t, object p, string l) => L(\"Open\").Text; public object ConvertBack(object value, Type t, object p, string l) => L(\"Back\").Text; }", "C")]
    [Arguments("public class C : Avalonia.Data.Converters.IValueConverter { object? Avalonia.Data.Converters.IValueConverter.Convert(object? value, Type t, object? p, CultureInfo c) => L(\"Open\").Text; object? Avalonia.Data.Converters.IValueConverter.ConvertBack(object? value, Type t, object? p, CultureInfo c) => null; public string Convert(string text) => L(\"Mine\").Text; }", "C")]
    [Arguments("public abstract class B : Avalonia.Data.Converters.IValueConverter { public abstract object? Convert(object? value, Type t, object? p, CultureInfo c); public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) => null; } public class D : B { public override object? Convert(object? value, Type t, object? p, CultureInfo c) => L(\"Open\").Text; }", "D")]
    [Arguments("public class C<T> : Avalonia.Data.Converters.IValueConverter { public object? Convert(object? value, Type t, object? p, CultureInfo c) => L(\"Open\").Text; public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) => null; }", "C")]
    [Arguments("public static class C { public static readonly Avalonia.Data.Converters.FuncValueConverter<int, string> Number = new(x => L(\"Open\").Text); }", "Number")]
    [Arguments("public static class C { public static Avalonia.Data.Converters.IValueConverter Number { get; } = new Avalonia.Data.Converters.FuncValueConverter<int, string>(x => { return L(\"Open\"); }); }", "Number")]
    [Arguments("public static class C { public static readonly Avalonia.Data.Converters.FuncValueConverter<int, object> Number = new(x => Localizable(\"Open\")); }", "")]
    [Arguments("public static class C { public static readonly Avalonia.Data.Converters.FuncValueConverter<string, bool> YesNo = new(x => x == \"x\", x => L(\"Back\").Text); }", "")]
    [Arguments("public static class C { public static readonly Avalonia.Data.Converters.FuncValueConverter<string, string> Both = new(convertBack: x => L(\"Back\").Text, convert: x => L(\"Open\").Text); }", "Both")]
    [Arguments("public class D() : Avalonia.Data.Converters.FuncValueConverter<int, string>(x => L(\"Open\").Text) { }", "D")]
    [Arguments("public class D : Avalonia.Data.Converters.FuncValueConverter<int, string> { public D() : base(x => L(\"Open\").Text) { } }", "D")]
    [Arguments("public partial class C : Avalonia.Data.Converters.IValueConverter { public partial object? Convert(object? value, Type t, object? p, CultureInfo c); public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) => null; } public partial class C { public partial object? Convert(object? value, Type t, object? p, CultureInfo c) => L(\"Open\").Text; }", "C")]
    [Arguments("public static class C { public static readonly Avalonia.Data.Converters.FuncMultiValueConverter<int, string> Numbers = new(x => L(\"Open\").Text); }", "")]
    [Arguments("public class C : Avalonia.Data.Converters.IMultiValueConverter { public object? Convert(IList<object?> values, Type t, object? p, CultureInfo c) => L(\"Open\").Text; }", "")]
    [Arguments("public class C { public object? Convert(object? value, Type t, object? p, CultureInfo c) => L(\"Open\").Text; }", "")]
    [Arguments("public class C { public string Open => L(\"Open\").Text; public IEnumerable<string> All(int[] values) => values.Select(x => L(\"Open\").Text); }", "")]
    public async Task Analyze_When_ATypeIsAConverter_Then_OnlyItsConversionIsReported(string members, string expected)
    {
        var diagnostics = await AnalyzeAsync(MemberTemplate.Replace("MEMBERS", members));

        diagnostics.Select(x => x.Id).Should().Equal(expected.Length == 0 ? [] : ["SGT0013"]);
        diagnostics.Where(x => !x.GetMessage(CultureInfo.InvariantCulture).StartsWith("The converter '" + expected + "' ", System.StringComparison.Ordinal)).Should().BeEmpty();
    }

    [Test]
    public async Task Analyze_When_AnAliasReturnsAString_Then_ItsCallInAConverterIsReported()
    {
        var project = new TestProject(
            Frameworks,
            ConverterTemplate.Replace("BODY", "return value is null ? Strings.Tr(\"None\") : (object)Strings.Live(\"Open\");"),
            "namespace Probe; using Sundew.GetText; public static class Strings { public static string Tr(string text) => L(text).Text; public static LocalizedText Live(string text) => L(text); }");
        project.Properties["SundewGetTextAliases"] = "Tr=L||Live=L";

        var diagnostics = await AnalyzeAsync(project);

        diagnostics.Select(x => x.Id).Should().Equal("SGT0013");
        GetText(diagnostics[0]).Should().Be("Strings.Tr(\"None\")");
    }

    [Test]
    public async Task Analyze_When_SeveralAssembliesDeclareTheInterface_Then_TheConverterIsStillReported()
    {
        // GetTypeByMetadataName finds nothing when two references have the type.
        var project = new TestProject(ConverterTemplate.Replace("BODY", "return L(\"Open\").Text;"), Frameworks);
        project.References.Add(Emit(GeneratorHarness.Run(new TestProject(Frameworks.Replace("public interface", "internal interface").Replace("public class", "internal class")))));

        var diagnostics = await AnalyzeAsync(project);

        diagnostics.Select(x => x.Id).Should().Equal("SGT0013");
    }

    private static string GetText(Diagnostic diagnostic)
    {
        return diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan);
    }

    private static Task<Diagnostic[]> AnalyzeAsync(string source)
    {
        return AnalyzeAsync(new TestProject(source, Frameworks));
    }

    private static async Task<Diagnostic[]> AnalyzeAsync(TestProject project)
    {
        var result = GeneratorHarness.Run(project);
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        return (await result.GetAnalyzerDiagnosticsAsync()).OrderBy(x => x.Location.SourceSpan.Start).ToArray();
    }

    private static MetadataReference Emit(HarnessResult result)
    {
        using var stream = new System.IO.MemoryStream();
        result.OutputCompilation.Emit(stream).Success.Should().BeTrue();
        return MetadataReference.CreateFromImage(stream.ToArray());
    }
}
