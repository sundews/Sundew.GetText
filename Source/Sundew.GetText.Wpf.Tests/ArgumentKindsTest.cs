// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgumentKindsTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using Sundew.GetText.Wpf.Tests.Infrastructure;
using TUnit.Core;
using TUnit.Core.Executors;

/// <summary>
/// Arguments that are neither a plain binding nor a constant: {TemplateBinding}, and those WPF cannot bind inside a translation.
/// </summary>
[NotInParallel]
[TestExecutor<STAThreadExecutor>]
public class ArgumentKindsTest
{
    [Test]
    public async Task Localize_When_AnArgumentIsATemplateBinding_Then_ItFollowsTheTemplatedParent()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs("WpfKinds", new DictionaryCatalogSource().Add("da", "In {W}", "I {W}").Add("da", "In {0}", "I {0}").Add("da", "In {Tag}", "I {Tag}"));
        var control = WpfXaml.Parse<ContentControl>("""
            <ContentControl Tag="7">
                <ContentControl.Template>
                    <ControlTemplate TargetType="ContentControl">
                        <StackPanel>
                            <TextBlock Text="{sgt:Localize 'In {0}', {TemplateBinding Tag}, Domain=WpfKinds}" />
                            <TextBlock Text="{sgt:Localize 'In {Tag}', {TemplateBinding Tag}, Domain=WpfKinds}" />
                            <TextBlock Text="{sgt:Localize 'In {W}', {sgt:Arg W, {TemplateBinding Tag}}, Domain=WpfKinds}" />
                            <TextBlock Text="{sgt:Localize 'In {W}', Argument0={sgt:Arg W, {TemplateBinding Tag}}, Domain=WpfKinds}" />
                        </StackPanel>
                    </ControlTemplate>
                </ContentControl.Template>
            </ContentControl>
            """);
        control.Measure(new Size(400, 400));
        control.Arrange(new Rect(0, 0, 400, 400));
        await WpfXaml.Pump();
        var panel = (StackPanel)VisualTreeHelper.GetChild(control, 0);

        Texts(panel).Should().Equal(Enumerable.Repeat("In 7", 4));
        LanguageScope.Set("da");
        control.Tag = "8";
        await WpfXaml.Pump();

        Texts(panel).Should().Equal(Enumerable.Repeat("I 8", 4));
    }

    [Test]
    [Arguments("{sgt:Localize 'In {0}', {DynamicResource Q}}")]
    [Arguments("{sgt:Localize 'In {W}', {sgt:Arg W, {DynamicResource Q}}}")]
    [Arguments("{sgt:Localize 'Out {0}', {sgt:Localize 'In {0}', {DynamicResource Q}}}")]
    public void Localize_When_AnArgumentIsADynamicResource_Then_TheExceptionNamesTheTextAndTheFormThatWorks(string usage)
    {
        var message = GetMessage("<TextBlock Text=\"" + usage + "\" />");

        message.Should().Contain("{sgt:Localize 'In {").And.Contain("{DynamicResource}").And.Contain("{StaticResource}");
    }

    [Test]
    [Arguments("<sgt:Localize Text=\"In {0}\"><MultiBinding><Binding Path=\"UserName\" /></MultiBinding></sgt:Localize>", "MultiBinding")]
    [Arguments("<sgt:Localize Text=\"In {0}\"><PriorityBinding><Binding Path=\"UserName\" /></PriorityBinding></sgt:Localize>", "PriorityBinding")]
    [Arguments("<sgt:Localize Text=\"In {0}\"><sgt:Localize.Argument0><MultiBinding><Binding Path=\"UserName\" /></MultiBinding></sgt:Localize.Argument0></sgt:Localize>", "MultiBinding")]
    [Arguments("<sgt:Localize Text=\"In {0}\"><sgt:Arg Placeholder=\"W\"><sgt:Arg.Value><MultiBinding><Binding Path=\"UserName\" /></MultiBinding></sgt:Arg.Value></sgt:Arg></sgt:Localize>", "MultiBinding")]
    public void Localize_When_AnArgumentIsAMultiBinding_Then_TheExceptionNamesTheTextOrTheArgument(string usage, string kind)
    {
        var message = GetMessage("<TextBlock><TextBlock.Text>" + usage + "</TextBlock.Text></TextBlock>");

        message.Should().Contain("{sgt:").And.Contain("a " + kind + " as").And.Contain("takes only a Binding");
    }

    private static string GetMessage(string xaml)
    {
        using var language = new LanguageScope("en");
        var load = () => WpfXaml.Parse<TextBlock>(xaml);

        var exception = load.Should().Throw<Exception>().Which.GetBaseException();
        exception.Should().BeOfType<NotSupportedException>();
        return exception.Message;
    }

    private static string[] Texts(Panel panel)
    {
        return panel.Children.OfType<TextBlock>().Select(x => x.Text).ToArray();
    }
}
