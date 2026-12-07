using DbManagerPro.Domain.Enums;

namespace DbManagerPro.Presentation.Models.Vqe;

/// <summary>
/// UI representation (ViewModel) of a visual relationship (JOIN line) connecting two tables
/// on the Visual Query Editor (VQE) diagram canvas.
/// </summary>
public class VisualRelationship
{
   // ==========================================
   // 1. CONNECTED TABLES
   // ==========================================

   /// <summary>
   /// Unique identifier (alias or physical name) of the source (left) table in the relationship.
   /// </summary>
   public string SourceTableId { get; set; } = string.Empty;

   /// <summary>
   /// Unique identifier (alias or physical name) of the target (right) table in the relationship.
   /// </summary>
   public string TargetTableId { get; set; } = string.Empty;

   // ==========================================
   // 2. JOIN COLUMNS & TYPE
   // ==========================================

   /// <summary>
   /// Name of the join column on the source table.
   /// </summary>
   public string SourceColumnName { get; set; } = string.Empty;

   /// <summary>
   /// Name of the join column on the target table.
   /// </summary>
   public string TargetColumnName { get; set; } = string.Empty;

   /// <summary>
   /// Type of SQL JOIN operation represented by this visual connection (defaults to <see cref="JoinType.Inner"/>).
   /// </summary>
   public JoinType JoinType { get; set; } = JoinType.Inner;
}