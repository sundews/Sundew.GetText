// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ParserException.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural.Ast;

using System;

/// <summary>
/// The exception that is thrown when a plural formula cannot be parsed.
/// </summary>
[Serializable]
public class ParserException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ParserException"/> class.
    /// </summary>
    public ParserException()
        : base()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ParserException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public ParserException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ParserException"/> class with a specified error message and the exception that is the cause of this exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public ParserException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ParserException"/> class with serialized data.
    /// </summary>
    /// <param name="serializationInfo">The object that holds the serialized object data.</param>
    /// <param name="streamingContext">The contextual information about the source or destination.</param>
#pragma warning disable SYSLIB0051 // Kept for binary serialization compatibility; the public API is revisited in phase 1.
    protected ParserException(System.Runtime.Serialization.SerializationInfo serializationInfo, System.Runtime.Serialization.StreamingContext streamingContext)
        : base(serializationInfo, streamingContext)
    {
    }
#pragma warning restore SYSLIB0051
}
