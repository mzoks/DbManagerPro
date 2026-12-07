using System;

namespace DbManagerPro.Domain.Entities;

/// <summary>
/// Domain entity that stores the state and configuration of a workspace.
/// Allows the user to resume work right where they left off by remembering the active connection and last query.
/// </summary>
public class WorkspaceConfig
{
   // ==========================================
   // 1. BASIC INFORMATION
   // ==========================================

   /// <summary>
   /// Workspace display name (e.g., "Default Workspace" or a user-defined name).
   /// </summary>
   public string WorkspaceName { get; set; } = "Default Workspace";

   /// <summary>
   /// Timestamp when the workspace configuration was last saved.
   /// </summary>
   public DateTime LastSaved { get; set; } = DateTime.Now;

   // ==========================================
   // 2. CONNECTION AND QUERY STATE
   // ==========================================

   /// <summary>
   /// Identifier of the last used database connection.
   /// Null if no connection has been selected yet.
   /// </summary>
   public Guid? LastUsedConnectionId { get; set; }

   /// <summary>
   /// Text of the last written or executed SQL query in this workspace.
   /// </summary>
   public string LastUsedQuery { get; set; } = string.Empty;

   /// <summary>
   /// Enable or disable the VQE (Visual Query Editor) for this workspace.
   /// </summary>
   public bool IsVqeEnabled { get; set; } = true;


}