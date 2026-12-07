using System.Text.Json.Serialization;

namespace DbManagerPro.Domain.Entities;

/// <summary>
/// Main container that holds the entire database schema in memory.
/// Enables fast access to tables, views, and routines without repeated database round-trips.
/// </summary>
public class DatabaseSchemaCache
{
   public string DatabaseName { get; set; } = string.Empty;

   public List<TableInfo> Tables { get; set; } = new();
   public List<ViewInfo> Views { get; set; } = new();
   public List<RoutineInfo> Routines { get; set; } = new();
}

// ==========================================
// TABLE AND COLUMN METADATA
// ==========================================

/// <summary>
/// Represents a single database table along with its columns, relationships, and indexes.
/// </summary>
public class TableInfo
{
   public string Schema { get; set; } = "dbo";
   public string Name { get; set; } = string.Empty;

   /// <summary>
   /// Returns the fully qualified table name in [Schema].[Name] format.
   /// </summary>
   [JsonIgnore]
   public string FullName => $"[{Schema}].[{Name}]";

   public List<ColumnInfo> Columns { get; set; } = new();
   public List<ForeignKeyInfo> ForeignKeys { get; set; } = new();
   public List<IndexInfo> Indexes { get; set; } = new();
}

/// <summary>
/// Detailed metadata for an individual column within a table.
/// </summary>
public class ColumnInfo
{
   // --- Identification ---
   public string Schema { get; set; } = string.Empty;
   public string TableName { get; set; } = string.Empty;
   public string Name { get; set; } = string.Empty;

   // --- Data Type and Size ---
   public string DataType { get; set; } = string.Empty;
   public int MaxLength { get; set; }
   public int Precision { get; set; }
   public int Scale { get; set; }

   // --- Constraints and Keys ---
   public bool IsPrimaryKey { get; set; }
   public bool IsForeignKey { get; set; }
   public bool IsIdentity { get; set; }
   public bool IsNullable { get; set; }
   public bool IsComputed { get; set; }

   // --- Additional Metadata ---
   public string? DefaultValue { get; set; }
}

// ==========================================
// RELATIONSHIPS AND INDEXES
// ==========================================

/// <summary>
/// Represents a foreign key relationship between two tables.
/// </summary>
public class ForeignKeyInfo
{
   public string Name { get; set; } = string.Empty;

   public string ParentSchema { get; set; } = string.Empty;
   public string ParentTable { get; set; } = string.Empty;
   public string ParentColumn { get; set; } = string.Empty;

   public string ReferencedSchema { get; set; } = string.Empty;
   public string ReferencedTable { get; set; } = string.Empty;
   public string ReferencedColumn { get; set; } = string.Empty;
}

/// <summary>
/// Represents an index defined on a table column.
/// </summary>
public class IndexInfo
{
   public string Schema { get; set; } = string.Empty;
   public string TableName { get; set; } = string.Empty;
   public string IndexName { get; set; } = string.Empty;

   /// <summary>
   /// Description of the index type (e.g., CLUSTERED, NONCLUSTERED).
   /// </summary>
   public string TypeDesc { get; set; } = string.Empty;

   public bool IsUnique { get; set; }
   public string ColumnName { get; set; } = string.Empty;
}

// ==========================================
// VIEWS AND ROUTINES
// ==========================================

/// <summary>
/// Represents a database view.
/// The underlying SQL definition is loaded on demand; only the basic identifier is cached here.
/// </summary>
public class ViewInfo
{
   public string Schema { get; set; } = "dbo";
   public string Name { get; set; } = string.Empty;

   /// <summary>
   /// Returns the fully qualified view name in [Schema].[Name] format.
   /// </summary>
   [JsonIgnore]
   public string FullName => $"[{Schema}].[{Name}]";
}

/// <summary>
/// Represents a stored procedure or user-defined function.
/// </summary>
public class RoutineInfo
{
   public string Schema { get; set; } = "dbo";
   public string Name { get; set; } = string.Empty;

   /// <summary>
   /// Returns the fully qualified routine name in [Schema].[Name] format.
   /// </summary>
   [JsonIgnore]
   public string FullName => $"[{Schema}].[{Name}]";

   /// <summary>
   /// Indicates whether the routine is a PROCEDURE or FUNCTION.
   /// </summary>
   public string RoutineType { get; set; } = string.Empty;
}