using System;
using System.Text.Json.Serialization;

namespace DbManagerPro.Domain.Entities;

/// <summary>
/// Represents the metadata of a single column in a query execution result.
/// This data is essential for UI rendering as well as enabling inline data editing directly from the grid.
/// </summary>
public class ResultColumnMetadata
{
   // ==========================================
   // 1. IDENTIFICATION AND TYPE (UI DISPLAY)
   // ==========================================

   /// <summary>
   /// Column name as returned from the query (may be an alias from the SELECT clause).
   /// </summary>
   public string ColumnName { get; set; } = string.Empty;

   /// <summary>
   /// .NET data type stored by the column (e.g., typeof(string), typeof(int)).
   /// </summary>
   [JsonIgnore]
   public Type DataType { get; set; } = typeof(object);

   // ==========================================
   // 2. PHYSICAL DATABASE MAPPING
   // ==========================================

   /// <summary>
   /// Physical database schema to which the table belongs (e.g., "dbo").
   /// </summary>
   public string BaseSchemaName { get; set; } = string.Empty;

   /// <summary>
   /// Actual table name in the database to which the column belongs.
   /// </summary>
   public string BaseTableName { get; set; } = string.Empty;

   /// <summary>
   /// Actual column name in the database (if not renamed via an 'AS' alias, or mapped back).
   /// </summary>
   public string BaseColumnName { get; set; } = string.Empty;

   // ==========================================
   // 3. EDITING AND METADATA
   // ==========================================

   /// <summary>
   /// Indicates whether the column belongs to the table's primary key (retrieved from the system schema cache).
   /// </summary>
   public bool IsPrimaryKey { get; set; }

   /// <summary>
   /// Determines whether the column should be hidden in the UI display (e.g., hidden PKs added via CommandBehavior.KeyInfo).
   /// </summary>
   public bool IsHidden { get; set; }

   /// <summary>
   /// Determines whether the value of this column can be modified and saved back to the database.
   /// To allow this, the system must know the exact underlying physical table and column.
   /// </summary>
   [JsonIgnore]
   public bool IsUpdatable => !string.IsNullOrEmpty(BaseTableName) && !string.IsNullOrEmpty(BaseColumnName);
}