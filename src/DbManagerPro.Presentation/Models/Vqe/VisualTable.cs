using System.Collections.Generic;

namespace DbManagerPro.Presentation.Models.Vqe;

/// <summary>
/// UI representation (ViewModel) of a table or subquery node on the Visual Query Editor (VQE) diagram canvas.
/// Holds layout geometry, visual indicators, and the list of columns rendered inside the node.
/// </summary>
public class VisualTable
{
   // ==========================================
   // 1. IDENTIFICATION & METADATA
   // ==========================================

   /// <summary>
   /// Effective identifier of the table on the canvas (uses <see cref="Alias"/> if defined, otherwise <see cref="Name"/>).
   /// </summary>
   public string Id { get; set; } = string.Empty;

   /// <summary>
   /// Physical name of the database table or view.
   /// </summary>
   public string Name { get; set; } = string.Empty;

   /// <summary>
   /// Optional table alias used in the generated SQL query.
   /// </summary>
   public string Alias { get; set; } = string.Empty;

   /// <summary>
   /// Indicates whether this node represents a subquery or CTE rather than a physical database table.
   /// </summary>
   public bool IsSubquery { get; set; }

   // ==========================================
   // 2. VISUAL INDICATORS
   // ==========================================

   /// <summary>
   /// Indicates whether at least one column in this table participates in a GROUP BY clause.
   /// </summary>
   public bool HasGrouping { get; set; }

   /// <summary>
   /// Indicates whether at least one column in this table participates in a HAVING condition.
   /// </summary>
   public bool HasHaving { get; set; }

   // ==========================================
   // 3. CANVAS GEOMETRY
   // ==========================================

   /// <summary>
   /// Current top-left coordinates (X, Y) of the table node on the canvas.
   /// </summary>
   public VisualPoint Position { get; set; } = new();

   /// <summary>
   /// Current width and height of the table node on the canvas.
   /// </summary>
   public VisualItemSize Size { get; set; } = new();

   // ==========================================
   // 4. COLUMNS
   // ==========================================

   /// <summary>
   /// Collection of columns belonging to this table node.
   /// </summary>
   public List<VisualColumn> Columns { get; set; } = new();
}