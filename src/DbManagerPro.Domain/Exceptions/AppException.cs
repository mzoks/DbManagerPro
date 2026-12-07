using System;
using DbManagerPro.Domain.Enums;

namespace DbManagerPro.Domain.Exceptions;

/// <summary>
/// Represents a domain-level application exception carrying a standardized <see cref="ErrorCode"/>
/// and optional formatting parameters for localized error messages.
/// </summary>
public class AppException : Exception
{
   /// <summary>
   /// Standardized application error code.
   /// </summary>
   public ErrorCode Code { get; }

   /// <summary>
   /// Optional arguments used to format the localized error message.
   /// </summary>
   public object[] Parameters { get; }

   /// <summary>
   /// Initializes a new instance of the <see cref="AppException"/> class with a specified error code
   /// and optional formatting parameters.
   /// </summary>
   /// <param name="code">The standardized error code identifying the failure.</param>
   /// <param name="parameters">Optional parameters for formatting the localized message.</param>
   public AppException(ErrorCode code, params object[] parameters)
      : base(code.ToString())
   {
      Code = code;
      Parameters = parameters ?? Array.Empty<object>();
   }

   /// <summary>
   /// Initializes a new instance of the <see cref="AppException"/> class with a specified error code,
   /// a reference to the inner exception that caused this error, and optional formatting parameters.
   /// </summary>
   /// <param name="code">The standardized error code identifying the failure.</param>
   /// <param name="innerException">The underlying exception that triggered this application error.</param>
   /// <param name="parameters">Optional parameters for formatting the localized message.</param>
   public AppException(ErrorCode code, Exception? innerException, params object[] parameters)
      : base(code.ToString(), innerException)
   {
      Code = code;
      Parameters = parameters ?? Array.Empty<object>();
   }
}