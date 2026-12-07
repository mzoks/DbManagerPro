using System.Collections.Generic;
using System.Threading.Tasks;
using DbManagerPro.Domain.Entities;

namespace DbManagerPro.Application.Interfaces;

/// <summary>
/// Defines database connectivity, schema metadata extraction, query execution,
/// and syntax validation operations against target SQL Server instances.
/// </summary>
public interface IDbExplorerService
{
   // ==========================================
   // 1. CONNECTION & METADATA DISCOVERY
   // ==========================================

   /// <summary>
   /// Attempts to open a connection using the specified connection string to verify reachability and credentials.
   /// </summary>
   /// <param name="connectionString">Target database connection string.</param>
   /// <returns><c>true</c> if the connection succeeded; otherwise <c>false</c>.</returns>
   Task<bool> TestConnectionAsync(string connectionString);

   /// <summary>
   /// Retrieves the names of all accessible databases on the target server instance.
   /// </summary>
   /// <param name="connectionString">Server-level database connection string.</param>
   /// <returns>A collection of database names available on the server.</returns>
   Task<IEnumerable<string>> GetDatabaseNamesAsync(string connectionString);

   /// <summary>
   /// Extracts the complete database metadata schema, including tables, views, columns,
   /// primary/foreign keys, and programmability routines.
   /// </summary>
   /// <param name="connectionString">Target database connection string.</param>
   /// <returns>A populated <see cref="DatabaseSchemaCache"/> snapshot.</returns>
   Task<DatabaseSchemaCache> GetFullSchemaAsync(string connectionString);

   // ==========================================
   // 2. QUERY EXECUTION & VALIDATION
   // ==========================================

   /// <summary>
   /// Executes a user-supplied SQL query and returns result columns, row data, execution timing, and any error details.
   /// </summary>
   /// <param name="connectionString">Target database connection string.</param>
   /// <param name="sqlQuery">SQL query or script to execute.</param>
   /// <param name="maxRows">Maximum number of rows to materialize in the result set (defaults to 1000).</param>
   /// <returns>A <see cref="QueryExecutionResult"/> containing the result set or error message.</returns>
   Task<QueryExecutionResult> ExecuteUserQueryAsync(string connectionString, string sqlQuery, int maxRows = 1000);

   /// <summary>
   /// Executes a parameterized non-query SQL statement (such as <c>INSERT</c>, <c>UPDATE</c>, <c>DELETE</c>, or DDL)
   /// and returns the number of affected rows.
   /// </summary>
   /// <param name="connectionString">Target database connection string.</param>
   /// <param name="sqlQuery">Parameterized SQL command text.</param>
   /// <param name="parameters">Optional parameter object or <c>DynamicParameters</c> collection.</param>
   /// <returns>The total number of database rows affected by the command.</returns>
   Task<int> ExecuteNonQueryAsync(string connectionString, string sqlQuery, object? parameters = null);

   /// <summary>
   /// Validates the syntax of the specified SQL query without executing it against database data
   /// (e.g., via <c>SET PARSEONLY ON</c>).
   /// </summary>
   /// <param name="connectionString">Target database connection string.</param>
   /// <param name="sqlQuery">SQL query text to validate.</param>
   /// <returns>An empty string if syntax is valid; otherwise the database parser error message.</returns>
   Task<string> CheckQuerySyntaxAsync(string connectionString, string sqlQuery);
}