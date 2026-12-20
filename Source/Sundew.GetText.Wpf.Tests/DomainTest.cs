// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DomainTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System;
using System.Collections.Generic;
using System.Security.Permissions;
using System.Threading.Tasks;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Permissions;
using AwesomeAssertions;
using Sundew.GetText.Internal;
using Sundew.GetText.Tests.Infrastructure;
using Sundew.GetText.Wpf.Tests.Infrastructure;
using Sundew.GetText.Wpf.Tests.Views;
using TUnit.Core;
using TUnit.Core.Executors;

/// <summary>
/// The catalog domain of XAML (decision 25): Domain=, a library's own extension, the XAML file's assembly, and the application's domain.
/// </summary>
[NotInParallel]
[TestExecutor<STAThreadExecutor>]
public class DomainTest
{
    private const string TestDomain = "Sundew.GetText.Wpf.Tests";

    static DomainTest()
    {
        // WPF registers the pack: scheme when it first needs it, as an application does at start.
        _ = System.IO.Packaging.PackUriHelper.UriSchemePack;
    }

    [Test]
    public async Task Localize_When_CompiledXamlHasNoDomain_Then_TheDomainOfItsAssemblyIsUsed()
    {
        using var language = new LanguageScope("en");
        using var catalogs = LocalizationManager.RegisterCatalogs(TestDomain, new DictionaryCatalogSource()
            .Add("da", "Open", "Åbn")
            .Add("da", "{Done} of {Total} files", "{Total} filer, {Done} færdige")
            .Add("da", "{FileCount} file", "{FileCount} fil", "{FileCount} filer")
            .AddParticular("da", "JobState", "In progress", "I gang"));
        var control = new DomainControl { DataContext = new ViewModel { Done = 1, Total = 3, FileCount = 2, State = JobState.InProgress } };
        await WpfXaml.Pump();

        control.Plain.Text.Should().Be("Open");
        LanguageScope.Set("da");
        await WpfXaml.Pump();

        control.Plain.Text.Should().Be("Åbn");
        control.Named.Text.Should().Be("3 filer, 1 færdige");
        control.Counted.Text.Should().Be("2 filer");
        control.State.Text.Should().Be("I gang");
        control.Templated.Text.Should().Be("Åbn");
    }

    [Test]
    public void ApplicationDomain_When_TheGeneratorRanOnThisApplication_Then_ItIsTheApplicationsDomain()
    {
        XamlDomain.ApplicationDomain.Should().Be(TestDomain);
    }

    [Test]
    public void ResolveDomain_When_DomainIsSet_Then_ItWins()
    {
        Resolve(Usage("Explicit", "Library"), new Uri("pack://application:,,,/Other;component/a.xaml"), typeof(DomainTest)).Should().Be("Explicit");
    }

    [Test]
    public void ResolveDomain_When_TheExtensionIsALibrarys_Then_ItsAssemblyDomainWins()
    {
        Resolve(Usage(null, "Library"), new Uri("pack://application:,,,/Other;component/a.xaml"), typeof(DomainTest)).Should().Be("Library");
    }

    [Test]
    [Arguments("pack://application:,,,/Probe.Lib;component/views/a.xaml", "Probe.Lib")]
    [Arguments("pack://application:,,,/Probe.Lib;v1.2.3.4;component/views/a.xaml", "Probe.Lib")]
    [Arguments("pack://application:,,,/Probe.Lib;v1.2.3.4;0123456789abcdef;component/views/a.xaml", "Probe.Lib")]
    [Arguments("/Probe.Lib;component/views/a.xaml", "Probe.Lib")]
    public void ResolveDomain_When_TheXamlHasAPackUri_Then_TheAssemblyInItIsTheDomain(string uri, string domain)
    {
        Resolve(Usage(null, null), new Uri(uri, UriKind.RelativeOrAbsolute), typeof(DomainTest)).Should().Be(domain);
    }

    [Test]
    public void ResolveDomain_When_TheAssemblyHasALocalizationDomain_Then_ThatDomainIsUsed()
    {
        using var catalogs = LocalizationManager.RegisterCatalogs("probe-registered", new DictionaryCatalogSource());
        LocalizationManager.TryGetDomain(TestDomain, out var registered).Should().BeTrue();

        Resolve(Usage(null, null), new Uri("pack://application:,,,/" + TestDomain + ";component/a.xaml"), null).Should().Be(registered);
    }

    [Test]
    public void ResolveDomain_When_TheXamlHasNoUri_Then_TheAssemblyOfTheWriterIsUsed()
    {
        Resolve(Usage(null, null), null, typeof(LocalizationManager)).Should().Be("Sundew.GetText");
    }

    [Test]
    public void ResolveDomain_When_NothingNamesAnAssembly_Then_TheApplicationDomainIsUsed()
    {
        Resolve(Usage(null, null), null, null).Should().Be(TestDomain);
    }

    private static ExtensionUsage Usage(string? domain, string? assemblyDomain)
    {
        return new ExtensionUsage(new LocalizeExtension(), "Open", null, false, null, domain, assemblyDomain, null, null, Array.Empty<object?>(), new System.Windows.Data.BindingBase?[10], Array.Empty<System.Windows.Data.BindingBase>());
    }

    private static string Resolve(ExtensionUsage usage, Uri? uri, Type? writerType)
    {
        return WpfLocalization.ResolveDomain(usage, new ServiceProvider(uri, writerType));
    }

    private sealed class ServiceProvider : IServiceProvider, IUriContext, IXamlObjectWriterFactory
    {
        private readonly Type? writerType;

        public ServiceProvider(Uri? uri, Type? writerType)
        {
            this.BaseUri = uri!;
            this.writerType = writerType;
        }

        public Uri BaseUri { get; set; }

        public object? GetService(Type serviceType)
        {
            if (serviceType == typeof(IUriContext))
            {
                return this.BaseUri is null ? null : this;
            }

            return serviceType == typeof(IXamlObjectWriterFactory) && this.writerType != null ? this : null;
        }

        public XamlObjectWriterSettings GetParentSettings()
        {
            return new XamlObjectWriterSettings { AccessLevel = XamlAccessLevel.AssemblyAccessTo(this.writerType!.Assembly) };
        }

        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            throw new NotSupportedException();
        }
    }
}
