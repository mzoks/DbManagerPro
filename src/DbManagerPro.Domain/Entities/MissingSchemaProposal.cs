namespace DbManagerPro.Domain.Entities;

/// <summary>
/// Represents a proposal for creating missing database schema elements (tables or columns).
/// Used when the system detects a non-existent relationship or object and offers the user automatic DDL script generation to resolve it.
/// </summary>
public class MissingSchemaProposal
{
   // ==========================================
   // 1. OBJECT IDENTIFICATION
   // ==========================================

   public string TargetSchema { get; set; } = "dbo";

   /// <summary>
   /// Name of the table missing from the database.
   /// </summary>
   public string MissingTableName { get; set; } = string.Empty;
   public string SourceTableName { get; set; } = string.Empty;
   public string SourceColumnName { get; set; } = string.Empty;
   public string TargetColumnName { get; set; } = string.Empty;

   // ==========================================
   // 2. PROPOSAL DETAILS (ACTIONS AND SCRIPTS)
   // ==========================================

   /// <summary>
   /// Indicates whether the proposed action requires creating a new column (e.g., a foreign key) in the source table.
   /// </summary>
   public bool RequiresNewColumnInSource { get; set; }

   /// <summary>
   /// Textual description of the proposed action displayed to the user in the UI.
   /// </summary>
   public string SummaryMessage { get; set; } = string.Empty;

   /// <summary>
   /// Complete T-SQL DDL script ready for execution against the database (CREATE TABLE, ALTER TABLE, etc.).
   /// </summary>
   public string FullDdlScript { get; set; } = string.Empty;
}