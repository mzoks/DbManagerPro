namespace DbManagerPro.Domain.Entities;

/// <summary>
/// Represents a value change record for a single cell in the results grid.
/// Used for tracking edits and accurately generating UPDATE scripts for the database.
/// </summary>
public class CellChangeRecord
{
   // ==========================================
   // 1. UI GRID IDENTIFICATION
   // ==========================================

   /// <summary>
   /// Zero-based row index in the DataGrid component where the change occurred.
   /// </summary>
   public int RowIndex { get; set; }

   /// <summary>
   /// Column name as displayed in the results grid (may be a query alias).
   /// </summary>
   public string ColumnName { get; set; } = string.Empty;

   // ==========================================
   // 2. PHYSICAL DATABASE MAPPING
   // ==========================================

   /// <summary>
   /// Physical schema name (e.g., "dbo") to which the target table belongs.
   /// </summary>
   public string BaseSchemaName { get; set; } = string.Empty;

   /// <summary>
   /// Physical table name in the database against which the UPDATE is executed.
   /// </summary>
   public string BaseTableName { get; set; } = string.Empty;

   /// <summary>
   /// Actual column name in the physical database table.
   /// </summary>
   public string BaseColumnName { get; set; } = string.Empty;

   // ==========================================
   // 3. VALUE TRACKING (DELTA)
   // ==========================================

   /// <summary>
   /// Original cell value prior to modification (used in the WHERE clause for optimistic concurrency checks).
   /// </summary>
   public object? OldValue { get; set; }

   /// <summary>
   /// New value entered by the user.
   /// </summary>
   public object? NewValue { get; set; }
}