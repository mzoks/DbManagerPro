namespace DbManagerPro.Presentation.Models.Vqe;

/// <summary>
/// UI representation (ViewModel) of a single column inside a visual table node on the diagram.
/// Contains only the state and metadata required to render UI controls, icons, and labels.
/// </summary>
public class VisualColumn
{
   // ==========================================
   // 1. BASIC INFORMATION
   // ==========================================

   /// <summary>
   /// Physical name of the database column.
   /// </summary>
   public string Name { get; set; } = string.Empty;

   /// <summary>
   /// Formatted SQL data type displayed next to the column name (e.g., "int", "nvarchar(50)").
   /// </summary>
   public string DataType { get; set; } = string.Empty;

   /// <summary>
   /// Optional output alias assigned to the column in the SELECT clause.
   /// </summary>
   public string? Alias { get; set; }

   // ==========================================
   // 2. UI CONTROL STATE
   // ==========================================

   /// <summary>
   /// Indicates whether the column is checked for output in the query results.
   /// </summary>
   public bool IsSelected { get; set; }

   // ==========================================
   // 3. VISUAL INDICATORS (ICONS)
   // ==========================================

   /// <summary>
   /// Indicates whether a primary key (gold key) icon should be rendered next to the column.
   /// </summary>
   public bool IsPrimaryKey { get; set; }

   /// <summary>
   /// Indicates whether a foreign key (silver key / relationship) icon should be rendered next to the column.
   /// </summary>
   public bool IsForeignKey { get; set; }

   /// <summary>
   /// Indicates whether an aggregate function icon (e.g., SUM, COUNT) should be rendered next to the column.
   /// </summary>
   public bool IsAggregate { get; set; }

   /// <summary>
   /// Indicates whether the column is included in the GROUP BY clause.
   /// </summary>
   public bool IsGroupBy { get; set; }

   /// <summary>
   /// Indicates whether the column has a filter condition applied in the HAVING clause.
   /// </summary>
   public bool HasHaving { get; set; }
}