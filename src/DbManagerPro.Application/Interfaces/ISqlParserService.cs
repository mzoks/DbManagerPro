using System.Collections.Generic;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Entities.QueryBuilder;

namespace DbManagerPro.Application.Interfaces;

/// <summary>
/// Defines T-SQL parsing, syntax validation, and missing schema inference operations
/// supporting synchronization between the SQL text editor and the Visual Query Editor (VQE).
/// </summary>
public interface ISqlParserService
{
   // ==========================================
   // 1. AST PARSING & SCHEMA DETECTION
   // ==========================================

   /// <summary>
   /// Parses a T-SQL query string into a structured <see cref="QueryDefinition"/> AST model
   /// for rendering and editing in the visual query designer.
   /// </summary>
   /// <param name="sqlQuery">Raw T-SQL query text to parse.</param>
   /// <returns>A populated <see cref="QueryDefinition"/> representing tables, joins, projections, filters, and sorting.</returns>
   QueryDefinition ParseToAst(string sqlQuery);

   /// <summary>
   /// Analyzes a SQL query against the existing database tables to detect referenced tables,
   /// columns, or foreign key relationships that do not yet exist in the schema.
   /// </summary>
   /// <param name="sqlQuery">SQL query text to inspect for unmapped schema objects.</param>
   /// <param name="existingTables">Collection of tables currently present in the target database schema.</param>
   /// <returns>
   /// A <see cref="MissingSchemaProposal"/> containing inferred DDL creation scripts if missing objects
   /// are detected; otherwise <c>null</c>.
   /// </returns>
   MissingSchemaProposal? DetectMissingSchema(string sqlQuery, List<TableInfo> existingTables);

   // ==========================================
   // 2. SYNTAX VALIDATION
   // ==========================================

   /// <summary>
   /// Validates the syntax of the specified T-SQL script and returns detailed parser diagnostics
   /// (such as line numbers, column offsets, and error descriptions).
   /// </summary>
   /// <param name="sql">T-SQL script text to validate.</param>
   /// <returns>A list of <see cref="SqlParseError"/> items; empty if the script contains no syntax errors.</returns>
   List<SqlParseError> ValidateSyntax(string sql);
}