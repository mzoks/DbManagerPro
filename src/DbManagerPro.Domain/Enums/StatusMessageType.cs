namespace DbManagerPro.Domain.Enums;

/// <summary>
/// Defines the types of status messages and notifications in the application.
/// Used to determine visual styling (colors, icons) in toast notifications or the status bar.
/// </summary>
public enum StatusMessageType
{
   /// <summary>
   /// Standard informational message (typically displayed with a blue icon).
   /// </summary>
   Info = 0,

   /// <summary>
   /// Message indicating a successfully completed operation (typically displayed with a green icon).
   /// </summary>
   Success = 1,

   /// <summary>
   /// Warning requiring user attention without interrupting the workflow (typically displayed with a yellow/orange icon).
   /// </summary>
   Warning = 2,

   /// <summary>
   /// Critical error or execution failure message (typically displayed with a red icon).
   /// </summary>
   Error = 3,

   /// <summary>
   /// System suggestion or optimization tip for the user (e.g., "Adding an index to this column is recommended").
   /// </summary>
   Recommendation = 4
}