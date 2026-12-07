namespace DbManagerPro.Domain.Enums;

/// <summary>
/// Defines text alignment options.
/// Used to configure column display in the query results grid or during data export.
/// </summary>
public enum TextAlignment
{
   /// <summary>
   /// No specific alignment is defined (relies on the UI component's default behavior).
   /// </summary>
   None = 0,

   /// <summary>
   /// Text is aligned to the left (standard for strings and general text data).
   /// </summary>
   Left = 1,

   /// <summary>
   /// Text is centered (commonly used for dates, boolean values, or short status indicators).
   /// </summary>
   Center = 2,

   /// <summary>
   /// Text is aligned to the right (standard for numbers, decimals, and currencies for improved readability).
   /// </summary>
   Right = 3
}