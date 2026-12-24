// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConverterTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using Sundew.GetText.Avalonia.Tests.Infrastructure;
using Sundew.GetText.Avalonia.Tests.Views;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// {sgt:Localize Converter=...}: the converter maps the Value to the text to translate, and runs again after a language change.
/// </summary>
[NotInParallel]
public class ConverterTest
{
    [Test]
    public Task Converter_When_CompiledWithAStaticResource_Then_TheConvertedTextsFollowTheValueAndTheLanguage()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = RegisterCatalogs();
            var model = new ViewModel { State = JobState.InProgress };
            var view = AvaloniaUi.Show(new ConverterView { DataContext = model });

            Texts(view).Should().Equal("Working…", "Busy", "Status: Working…", "Working…", "Waiting");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();
            Texts(view).Should().Equal("Arbejder…", "Optaget", "Tilstand: Arbejder…", "Arbejder…", "Venter");
            model.State = JobState.Idle;
            AvaloniaUi.Pump();
            Texts(view).Should().Equal("Venter", "Venter", "Tilstand: Venter", "Venter", "Venter");
            var converter = (StateToTextConverter)view.Resources["StateToText"]!;
            converter.Calls.Should().Contain((JobState.InProgress, "da", "Short")).And.Contain((JobState.Idle, "da", null));
            AvaloniaUi.Close(view);
        });
    }

    [Test]
    public Task Converter_When_ThereIsNoValueOrNoConverter_Then_ItIsTraced()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("da");
            using var catalogs = RegisterCatalogs();
            using var trace = new TraceRecorder("SGT302");
            var converter = new StateToTextConverter();
            var withoutValue = new TextBlock();
            var withoutConverter = new TextBlock();

            Bind(withoutValue, new LocalizeExtension("Open") { Converter = converter, Domain = StateToTextConverter.Domain });
            Bind(withoutConverter, new LocalizeExtension("Open") { ConverterParameter = "Short", Domain = StateToTextConverter.Domain });

            withoutValue.Text.Should().Be("Åbn");
            withoutConverter.Text.Should().Be("Åbn");
            converter.Calls.Should().BeEmpty();
            trace.Messages.Should().HaveCount(2);
            trace.Messages[0].Should().Contain("has a Converter but no Value").And.Contain("SGT3020");
            trace.Messages[1].Should().Contain("has a ConverterParameter but no Converter").And.Contain("SGT3021");
        });
    }

    [Test]
    public Task Converter_When_TheValueIsNotResolved_Then_TheConverterIsNotCalledAndNothingIsShown()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            var converter = new StateToTextConverter();
            var block = new TextBlock();
            var value = new LocalizeExtension { Value = new ReflectionBinding(nameof(ViewModel.State)), Converter = converter }.ProvideValue(new TestServiceProvider(block, TextBlock.TextProperty));
            var multiBinding = value.Should().BeOfType<MultiBinding>().Subject;

            multiBinding.Converter!.Convert(new List<object?> { 1, new BindingNotification(new InvalidOperationException(), BindingErrorType.Error) }, typeof(string), null, CultureInfo.InvariantCulture).Should().Be(string.Empty);
            multiBinding.Converter!.Convert(new List<object?> { 1, BindingOperations.DoNothing }, typeof(string), null, CultureInfo.InvariantCulture).Should().Be(string.Empty);
            converter.Calls.Should().BeEmpty();
            multiBinding.Converter!.Convert(new List<object?> { 1, new BindingNotification(JobState.InProgress) }, typeof(string), null, CultureInfo.InvariantCulture).Should().Be("Working…");
            multiBinding.Converter!.Convert(new List<object?> { 1, "Nothing" }, typeof(string), null, CultureInfo.InvariantCulture).Should().Be(string.Empty);
            converter.Calls.Should().HaveCount(2);
        });
    }

    [Test]
    public Task Converter_When_TheSourceOfABindingHasAConstantValue_Then_ItIsConvertedAgainAfterALanguageChange()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = RegisterCatalogs();
            var converter = new StateToTextConverter();
            var binding = new ReflectionBinding();
            var source = (ILocalized)new LocalizeExtension { Value = "InProgress", Converter = converter }.ProvideValue(new TestServiceProvider(binding, null, null, new object()));

            source.Text.Should().Be("Working…");
            LanguageScope.Set("da");
            AvaloniaUi.Pump();
            source.Text.Should().Be("Arbejder…");
            converter.Calls.Should().Equal(("InProgress", "en", null), ("InProgress", "da", null));
        });
    }

    private static IDisposable RegisterCatalogs()
    {
        return LocalizationManager.RegisterCatalogs(
            StateToTextConverter.Domain,
            new DictionaryCatalogSource()
                .AddParticular("da", "Status", "Working…", "Arbejder…")
                .AddParticular("da", "Short", "Busy", "Optaget")
                .Add("da", "Waiting", "Venter")
                .Add("da", "Open", "Åbn")
                .Add("da", "Status: {0}", "Tilstand: {0}"));
    }

    private static string?[] Texts(ConverterView view)
    {
        return new[] { view.Status.Text, view.Short.Text, view.Format.Text, view.Styled.Text, view.Source.Text };
    }

    private static void Bind(TextBlock block, global::Avalonia.Markup.Xaml.MarkupExtension extension)
    {
        var value = extension.ProvideValue(new TestServiceProvider(block, TextBlock.TextProperty));
        if (value is BindingBase binding)
        {
            block.Bind(TextBlock.TextProperty, binding);
        }
        else
        {
            block.Text = (string)value;
        }

        AvaloniaUi.Pump();
    }
}
