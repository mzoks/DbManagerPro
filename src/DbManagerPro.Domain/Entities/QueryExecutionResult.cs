using System;
using System.Collections.Generic;

namespace DbManagerPro.Domain.Entities;

/// <summary>
/// Represents the result of executing a SQL query.
/// Designed to be portable and easily serializable (using a Dictionary instead of System.Data.DataTable),
/// making it ideal for Blazor UI components such as data grids.
/// </summary>
public class QueryExecutionResult
{
   // ==========================================
   // 1. DATA STRUCTURE AND METADATA
   // ==========================================

   /// <summary>
   /// Actual column names and their metadata (data type, primary key, schema).
   /// </summary>
   public List<ResultColumnMetadata> Columns { get; set; } = new();

   /// <summary>
   /// List of result rows. Each row is a Dictionary where:
   /// - Key: Exact column name (matching the Columns list)
   /// - Value: Cell value (may be null)
   /// </summary>
   public List<Dictionary<string, object?>> Rows { get; set; } = new();

   // ==========================================
   // 2. METRICS AND ERRORS
   // ==========================================

   /// <summary>
   /// Server-side execution duration of the query.
   /// </summary>
   public TimeSpan ExecutionTime { get; set; }

   /// <summary>
   /// Error message if query execution failed.
   /// If null, the query executed successfully.
   /// </summary>
   public string? ErrorMessage { get; set; }
}