// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DomainTexts.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.Runtime.CompilerServices;

/// <summary>
/// The localization shorthand of one catalog domain for an explicit manager, returned by the generated <c>Texts.For(manager)</c>:
/// <c>For(preview).L("Open")</c>.
/// </summary>
public readonly struct DomainTexts
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DomainTexts"/> struct.
    /// </summary>
    /// <param name="manager">The manager.</param>
    /// <param name="domain">The catalog domain.</param>
    public DomainTexts(LocalizationManager manager, string domain)
    {
        this.Manager = manager ?? throw new ArgumentNullException(nameof(manager));
        this.Domain = domain ?? throw new ArgumentNullException(nameof(domain));
    }

    /// <summary>
    /// Gets the manager.
    /// </summary>
    public LocalizationManager Manager { get; }

    /// <summary>
    /// Gets the catalog domain.
    /// </summary>
    public string Domain { get; }

    /// <summary>
    /// Gets a live translation of a text (gettext).
    /// </summary>
    /// <param name="text">The text (msgid).</param>
    /// <returns>The live translation.</returns>
    public LocalizedText L(string text) => this.Manager.Text(this.Domain, text);

    /// <summary>
    /// Gets a live translation of an interpolated text, formatted with the manager's culture.
    /// </summary>
    /// <param name="text">The interpolated text; its named msgid (<see cref="LocalizeFormat.MsgId"/>) is looked up.</param>
    /// <returns>The live translation.</returns>
    public LocalizedText L(LocalizeFormat text) => this.Manager.Text(this.Domain, text);

    /// <summary>
    /// Gets a live translation of a marked text, in the domain it was marked in.
    /// </summary>
    /// <param name="text">The marked text.</param>
    /// <returns>The live translation.</returns>
    public LocalizedText L(LocalizableText text) => this.Manager.Text(text);

    /// <summary>
    /// Gets a live translation of a text in a context (pgettext).
    /// </summary>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="text">The text (msgid).</param>
    /// <returns>The live translation.</returns>
    public LocalizedText LC(string context, string text) => this.Manager.Particular(this.Domain, context, text);

    /// <summary>
    /// Gets a live translation of an interpolated text in a context.
    /// </summary>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="text">The interpolated text; its named msgid (<see cref="LocalizeFormat.MsgId"/>) is looked up.</param>
    /// <returns>The live translation.</returns>
    public LocalizedText LC(string context, LocalizeFormat text) => this.Manager.Particular(this.Domain, context, text);

    /// <summary>
    /// Gets a live plural translation (ngettext), formatted with <c>[count]</c>.
    /// </summary>
    /// <param name="text">The singular text (msgid).</param>
    /// <param name="pluralText">The plural text (msgid_plural).</param>
    /// <param name="count">The number that selects the form.</param>
    /// <param name="countExpression">Filled in by the compiler and not used, since the arguments are <c>[Count]</c>; it keeps a call with an interpolated singular and a constant plural ambiguous (CS0121) instead of formatting the singular into the msgid. Leave it out: an argument written for it is reported as error SGT0011; a method of your own that takes the texts and the count may pass them on with its own <c>[CallerArgumentExpression]</c> parameter for the count.</param>
    /// <returns>The live translation.</returns>
    public LocalizedPlural LN(string text, string pluralText, long count, [CallerArgumentExpression("count")] string? countExpression = null) => this.Manager.Plural(this.Domain, text, pluralText, count, countExpression);

    /// <summary>
    /// Gets a live plural translation of interpolated texts, formatted with the plural's arguments. Write both forms interpolated.
    /// </summary>
    /// <param name="text">The interpolated singular text.</param>
    /// <param name="pluralText">The interpolated plural text; the arguments of both texts serve every form, those of the plural text first.</param>
    /// <param name="count">The number that selects the form.</param>
    /// <param name="countExpression">The source text of the count argument, filled in by the compiler; the arguments written the same way are the ones <see cref="LocalizedPlural.Count"/> replaces. Leave it out: an argument written for it is reported as error SGT0011; a method of your own that takes the texts and the count may pass them on with its own <c>[CallerArgumentExpression]</c> parameter for the count.</param>
    /// <returns>The live translation.</returns>
    public LocalizedPlural LN(LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression("count")] string? countExpression = null) => this.Manager.Plural(this.Domain, text, pluralText, count, countExpression);

    /// <summary>
    /// Gets a live plural translation of a constant singular and an interpolated plural, formatted with the plural's arguments.
    /// </summary>
    /// <param name="text">The singular text (msgid).</param>
    /// <param name="pluralText">The interpolated plural text; the arguments of both texts serve every form, those of the plural text first.</param>
    /// <param name="count">The number that selects the form.</param>
    /// <param name="countExpression">The source text of the count argument, filled in by the compiler; the arguments written the same way are the ones <see cref="LocalizedPlural.Count"/> replaces. Leave it out: an argument written for it is reported as error SGT0011; a method of your own that takes the texts and the count may pass them on with its own <c>[CallerArgumentExpression]</c> parameter for the count.</param>
    /// <returns>The live translation.</returns>
    public LocalizedPlural LN(string text, LocalizeFormat pluralText, long count, [CallerArgumentExpression("count")] string? countExpression = null) => this.Manager.Plural(this.Domain, text, pluralText, count, countExpression);

    /// <summary>
    /// Gets a live plural translation in a context (npgettext), formatted with <c>[count]</c>.
    /// </summary>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="text">The singular text (msgid).</param>
    /// <param name="pluralText">The plural text (msgid_plural).</param>
    /// <param name="count">The number that selects the form.</param>
    /// <param name="countExpression">Filled in by the compiler and not used, since the arguments are <c>[Count]</c>; it keeps a call with an interpolated singular and a constant plural ambiguous (CS0121) instead of formatting the singular into the msgid. Leave it out: an argument written for it is reported as error SGT0011; a method of your own that takes the texts and the count may pass them on with its own <c>[CallerArgumentExpression]</c> parameter for the count.</param>
    /// <returns>The live translation.</returns>
    public LocalizedPlural LNC(string context, string text, string pluralText, long count, [CallerArgumentExpression("count")] string? countExpression = null) => this.Manager.ParticularPlural(this.Domain, context, text, pluralText, count, countExpression);

    /// <summary>
    /// Gets a live plural translation of interpolated texts in a context, formatted with the plural's arguments. Write both forms interpolated.
    /// </summary>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="text">The interpolated singular text.</param>
    /// <param name="pluralText">The interpolated plural text; the arguments of both texts serve every form, those of the plural text first.</param>
    /// <param name="count">The number that selects the form.</param>
    /// <param name="countExpression">The source text of the count argument, filled in by the compiler; the arguments written the same way are the ones <see cref="LocalizedPlural.Count"/> replaces. Leave it out: an argument written for it is reported as error SGT0011; a method of your own that takes the texts and the count may pass them on with its own <c>[CallerArgumentExpression]</c> parameter for the count.</param>
    /// <returns>The live translation.</returns>
    public LocalizedPlural LNC(string context, LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression("count")] string? countExpression = null) => this.Manager.ParticularPlural(this.Domain, context, text, pluralText, count, countExpression);

    /// <summary>
    /// Gets a live plural translation of a constant singular and an interpolated plural in a context, formatted with the plural's arguments.
    /// </summary>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="text">The singular text (msgid).</param>
    /// <param name="pluralText">The interpolated plural text; the arguments of both texts serve every form, those of the plural text first.</param>
    /// <param name="count">The number that selects the form.</param>
    /// <param name="countExpression">The source text of the count argument, filled in by the compiler; the arguments written the same way are the ones <see cref="LocalizedPlural.Count"/> replaces. Leave it out: an argument written for it is reported as error SGT0011; a method of your own that takes the texts and the count may pass them on with its own <c>[CallerArgumentExpression]</c> parameter for the count.</param>
    /// <returns>The live translation.</returns>
    public LocalizedPlural LNC(string context, string text, LocalizeFormat pluralText, long count, [CallerArgumentExpression("count")] string? countExpression = null) => this.Manager.ParticularPlural(this.Domain, context, text, pluralText, count, countExpression);
}
