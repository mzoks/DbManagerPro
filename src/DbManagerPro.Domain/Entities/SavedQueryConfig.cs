using System;

namespace DbManagerPro.Domain.Entities;

/// <summary>
/// Configuration model for a saved user query, including its SQL text, target connection, and visual diagram layout.
/// </summary>
public class SavedQueryConfig
{
   // ==========================================
   // 1. IDENTIFICATION AND METADATA
   // ==========================================

   /// <summary>
   /// Unique identifier of the saved query.
   /// </summary>
   public Guid Id { get; set; } = Guid.NewGuid();

   /// <summary>
   /// User-defined display name for the saved query.
   /// </summary>
   public string Name { get; set; } = string.Empty;

   /// <summary>
   /// Optional description explaining the purpose of the query.
   /// </summary>
   public string Description { get; set; } = string.Empty;

   // ==========================================
   // 2. QUERY AND VISUAL LAYOUT
   // ==========================================

   /// <summary>
   /// Saved T-SQL query text.
   /// </summary>
   public string SqlQuery { get; set; } = string.Empty;

   /// <summary>
   /// Optional identifier of the associated database connection.
   /// </summary>
   public Guid? ConnectionId { get; set; }

   /// <summary>
   /// Primary table name associated with the query.
   /// </summary>
   public string MainTableName { get; set; } = string.Empty;

   /// <summary>
   /// Saved visual diagram state (table positions and layout) associated with the query.
   /// </summary>
   public DiagramState? Layout { get; set; }


   /// <summary>
   /// Visual Query Editor (VQE) enabled/disabled state for this saved query. If true, 
   /// the VQE will be used to display the query diagram; if false, only the SQL text will be shown.
   /// </summary>
   public bool IsVqeEnabled { get; set; } = true;


   // ==========================================
   // 3. AUDIT TIMESTAMPS
   // ==========================================

   /// <summary>
   /// Timestamp when the query configuration was initially created.
   /// </summary>
   public DateTime CreatedAt { get; set; } = DateTime.Now;

   /// <summary>
   /// Timestamp when the query configuration was last modified.
   /// </summary>
   public DateTime LastModified { get; set; } = DateTime.Now;
}