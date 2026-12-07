namespace DbManagerPro.Domain.Entities;

/// <summary>
/// Represents a syntax error encountered while parsing a SQL script.
/// Provides the exact error location (line and column) so it can be highlighted in the UI editor.
/// </summary>
public class SqlParseError
{
   // ==========================================
   // 1. ERROR LOCATION
   // ==========================================

   /// <summary>
   /// Line number in the SQL script where the error occurred (typically 1-based).
   /// </summary>
   public int Line { get; set; }

   /// <summary>
   /// Column number (character position) on that line where the error begins.
   /// </summary>
   public int Column { get; set; }

   // ==========================================
   // 2. ERROR DETAILS
   // ==========================================

   /// <summary>
   /// Textual description of the syntax error returned by the SQL parser.
   /// </summary>
   public string Message { get; set; } = string.Empty;
}