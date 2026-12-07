namespace DbManagerPro.Domain.Enums;

/// <summary>
/// Defines standardized application error codes used for exception handling,
/// validation feedback, and localization mapping.
/// </summary>
public enum ErrorCode
{
   // ==========================================
   // 1. GENERAL ERRORS
   // ==========================================

   /// <summary>
   /// An unexpected or unclassified error occurred.
   /// </summary>
   UnknownError = 0,

   /// <summary>
   /// A general database-level error occurred during command execution or connection handling.
   /// </summary>
   DatabaseError = 1,

   // ==========================================
   // 2. CONNECTIONS
   // ==========================================

   /// <summary>
   /// Failed to establish a connection to the target database server.
   /// </summary>
   ConnectionFailed = 2,

   /// <summary>
   /// The provided database connection string is malformed or missing required parameters.
   /// </summary>
   InvalidConnectionString = 3,

   // ==========================================
   // 3. QUERIES AND DATA EDITING
   // ==========================================

   /// <summary>
   /// Attempted to execute or parse an empty SQL query.
   /// </summary>
   QueryIsEmpty = 4,

   /// <summary>
   /// Query execution was halted or capped to protect application memory from excessive row counts.
   /// </summary>
   RowLimitMemoryProtection = 5,

   /// <summary>
   /// Inline grid updates cannot be persisted because the target table lacks a primary key.
   /// </summary>
   MissingPrimaryKeyForUpdate = 6,

   /// <summary>
   /// The SQL script contains one or more syntax errors.
   /// </summary>
   SqlSyntaxError = 7,

   /// <summary>
   /// No pending cell modifications were found to generate an UPDATE script.
   /// </summary>
   NoDataToSave = 8,

   /// <summary>
   /// The edited or referenced field does not map back to a physical column in the base table.
   /// </summary>
   FieldNotFromBaseTable = 9,

   /// <summary>
   /// The specified table or column alias contains invalid characters or syntax.
   /// </summary>
   InvalidAliasFormat = 10,

   /// <summary>
   /// The specified table or column alias is already in use within the same query scope.
   /// </summary>
   DuplicateAliasName = 11,

   // ==========================================
   // 4. VALIDATIONS
   // ==========================================

   /// <summary>
   /// One or more mandatory input fields were left empty.
   /// </summary>
   RequiredFieldMissing = 12
}