// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OnceTargetsTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests;

using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Avalonia.Tests.Infrastructure;
using Sundew.GetText.Avalonia.Tests.Views;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The targets Avalonia cannot bind, whose text is translated once, as the build warning SGT3023 says, and those next to them that are live.
/// </summary>
[NotInParallel]
public class OnceTargetsTest
{
    [Test]
    public Task Localize_When_TheTargetCannotBeBound_Then_ItIsTranslatedOnceAndTheOthersAreLive()
    {
        return AvaloniaUi.Run(() =>
        {
            using var language = new LanguageScope("en");
            using var catalogs = TestCatalogs.Register();
            using var trace = new TraceRecorder("cannot be bound");
            var view = AvaloniaUi.Show(new OnceView { DataContext = new ViewModel { FileCount = 3 } });

            LanguageScope.Set("da");
            AvaloniaUi.Pump();

            new[] { view.Attributes.Caption, view.Elements.Caption }.Should().Equal("Open", "Open");
            new[] { view.NullValue.Text, view.Fallback.Text, view.Format.Text, view.MultiFormat.Text }.Should().Equal("Open", "Open", "Open", "Open");
            new[] { view.Attributes.Header, view.Attributes.Note, view.MultiChild.Text }.Should().Equal("Åbn", "Åbn", "Åbn!");
            new[] { view.Platform.Text, view.FormFactor.Text, view.PlatformElement.Text }.Should().Equal("Åbn", "Åbn", "Åbn");
            view.PlatformCaption.Caption.Should().Be("Open");
            trace.Messages.Should().HaveCount(7);
            AvaloniaUi.Close(view);
        });
    }
}
