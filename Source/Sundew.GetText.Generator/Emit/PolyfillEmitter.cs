// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PolyfillEmitter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Emit;

/// <summary>
/// Emits the internal attributes the generated code needs on targets that lack them (netstandard2.1) when PolySharp will not generate them:
/// ModuleInitializerAttribute for the registrations and CallerArgumentExpressionAttribute for the plurals of Texts (decision 3).
/// </summary>
/// <remarks>
/// The attributes are marked [Microsoft.CodeAnalysis.Embedded], as PolySharp marks its polyfills: an assembly that sees this one's internals
/// (InternalsVisibleTo) and targets a framework with the attribute would otherwise find two and fail with CS0433.
/// </remarks>
internal static class PolyfillEmitter
{
    /// <summary>The hint name of ModuleInitializerAttribute.</summary>
    public const string ModuleInitializerHintName = "ModuleInitializerAttribute.g.cs";

    /// <summary>The hint name of CallerArgumentExpressionAttribute.</summary>
    public const string CallerArgumentExpressionHintName = "CallerArgumentExpressionAttribute.g.cs";

    /// <summary>The hint name of the EmbeddedAttribute declaration.</summary>
    public const string EmbeddedAttributeHintName = "Microsoft.CodeAnalysis.EmbeddedAttribute.g.cs";

    /// <summary>
    /// Emits ModuleInitializerAttribute.
    /// </summary>
    /// <returns>The source text.</returns>
    public static string EmitModuleInitializer()
    {
        return new CodeWriter()
            .Line("namespace System.Runtime.CompilerServices")
            .Open()
            .Line("/// <summary>Marks a method the runtime calls when the module is initialized.</summary>")
            .Line("[global::Microsoft.CodeAnalysis.Embedded]")
            .Line("[global::System.AttributeUsage(global::System.AttributeTargets.Method, Inherited = false)]")
            .Line("internal sealed class ModuleInitializerAttribute : global::System.Attribute")
            .Open()
            .Close()
            .Close()
            .ToString();
    }

    /// <summary>
    /// Emits CallerArgumentExpressionAttribute, which the compiler recognizes by name.
    /// </summary>
    /// <returns>The source text.</returns>
    public static string EmitCallerArgumentExpression()
    {
        return new CodeWriter()
            .Line("namespace System.Runtime.CompilerServices")
            .Open()
            .Line("/// <summary>Marks a parameter that the compiler fills with the source text of another parameter's argument.</summary>")
            .Line("[global::Microsoft.CodeAnalysis.Embedded]")
            .Line("[global::System.AttributeUsage(global::System.AttributeTargets.Parameter, AllowMultiple = false, Inherited = false)]")
            .Line("internal sealed class CallerArgumentExpressionAttribute : global::System.Attribute")
            .Open()
            .Line("/// <summary>Initializes a new instance of the <see cref=\"CallerArgumentExpressionAttribute\"/> class.</summary>")
            .Line("/// <param name=\"parameterName\">The name of the parameter whose argument text is passed.</param>")
            .Line("public CallerArgumentExpressionAttribute(string parameterName) => this.ParameterName = parameterName;")
            .Line()
            .Line("/// <summary>Gets the name of the parameter whose argument text is passed.</summary>")
            .Line("public string ParameterName { get; }")
            .Close()
            .Close()
            .ToString();
    }

    /// <summary>
    /// Emits Microsoft.CodeAnalysis.EmbeddedAttribute, which the compiler recognizes by name: a type marked with it is invisible to other
    /// assemblies. The declaration is partial, like the one of PolySharp and of Roslyn's AddEmbeddedAttributeDefinition, so it merges with them.
    /// </summary>
    /// <returns>The source text.</returns>
    public static string EmitEmbeddedAttribute()
    {
        return new CodeWriter()
            .Line("namespace Microsoft.CodeAnalysis")
            .Open()
            .Line("/// <summary>Marks a type that is not visible to other assemblies.</summary>")
            .Line("internal sealed partial class EmbeddedAttribute : global::System.Attribute")
            .Open()
            .Close()
            .Close()
            .ToString();
    }
}
