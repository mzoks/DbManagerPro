using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Entities.QueryBuilder;

namespace DbManagerPro.Application.Interfaces;

/// <summary>
/// Defines operations for generating T-SQL queries from AST definitions, formatting SQL scripts
/// using Microsoft ScriptDom, and qualifying column and object references against database metadata.
/// </summary>
public interface ISqlGeneratorService
{
   // ==========================================
   // 1. AST-TO-SQL GENERATION
   // ==========================================

   /// <summary>
   /// Translates a visual <see cref="QueryDefinition"/> AST model into an executable T-SQL query string.
   /// </summary>
   /// <param name="query">The query definition containing tables, joins, selected columns, filters, and sorting rules.</param>
   /// <returns>A generated T-SQL query string.</returns>
   string GenerateSql(QueryDefinition query);

   // ==========================================
   // 2. FORMATTING & QUALIFICATION
   // ==========================================

   /// <summary>
   /// Parses and formats raw, unformatted T-SQL text using ScriptDom according to standardized indentation and casing rules.
   /// </summary>
   /// <param name="unformattedSql">Raw SQL text to format.</param>
   /// <returns>Formatted T-SQL text.</returns>
   string FormatSqlWithScriptDom(string unformattedSql);

   /// <summary>
   /// Prefixes unqualified column references with their corresponding table names or aliases
   /// using the provided database schema metadata.
   /// </summary>
   /// <param name="unformattedSql">SQL query text containing unqualified references.</param>
   /// <param name="schemaCache">Optional cached database schema used to resolve ambiguous column ownership.</param>
   /// <returns>SQL text with qualified column and object references.</returns>
   string QualifyObjectNames(string unformattedSql, DatabaseSchemaCache? schemaCache = null);
}