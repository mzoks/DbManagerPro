namespace DbManagerPro.Application.Constants;

/// <summary>
/// Defines standardized command identifiers dispatched through <c>ICommandService</c>
/// to coordinate actions across toolbars, keyboard shortcuts, and workspace components.
/// </summary>
public static class AppCommands
{
   // ==========================================
   // 1. EXECUTION & CONNECTIONS
   // ==========================================

   /// <summary>
   /// Executes the active SQL query against the current database connection.
   /// </summary>
   public const string ExecuteQuery = "ExecuteQuery";

   /// <summary>
   /// Commits pending inline grid changes or programmability object alterations to the database.
   /// </summary>
   public const string ApplyChanges = "ApplyChanges";

   /// <summary>
   /// Reloads database metadata and refreshes the Object Explorer tree.
   /// </summary>
   public const string RefreshExplorer = "RefreshExplorer";

   /// <summary>
   /// Opens the database connection management dialog.
   /// </summary>
   public const string OpenConnectionsDialog = "OpenConnectionsDialog";

   /// <summary>
   /// Validates the syntax of the active SQL script without executing it.
   /// </summary>
   public const string CheckSyntax = "CheckSyntax";

   /// <summary>
   /// Reverts all uncommitted inline edits in the results grid.
   /// </summary>
   public const string DiscardChanges = "DiscardChanges";

   // ==========================================
   // 2. EDITOR TOOLS
   // ==========================================

   /// <summary>
   /// Formats the SQL text in the editor according to configured styling rules.
   /// </summary>
   public const string FormatCode = "FormatCode";

   /// <summary>
   /// Prefixes unqualified column references in the SQL query with their corresponding table names or aliases.
   /// </summary>
   public const string QualifyColumns = "QualifyColumns";

   // ==========================================
   // 3. FILE OPERATIONS & WORKSPACE
   // ==========================================

   /// <summary>
   /// Initializes a new blank query in the workspace.
   /// </summary>
   public const string NewQuery = "NewQuery";

   /// <summary>
   /// Exports or downloads the current SQL script to a file.
   /// </summary>
   public const string SaveScript = "SaveScript";

   /// <summary>
   /// Saves the current query and its Visual Query Editor (VQE) diagram layout to user preferences.
   /// </summary>
   public const string SaveVqe = "SaveVqe";

   /// <summary>
   /// Parses the current SQL editor text into the AST model and synchronizes the visual diagram.
   /// </summary>
   public const string ParseAst = "ParseAst";

   /// <summary>
   /// Toggles between the bidirectional Visual Query Editor (VQE) and Raw SQL mode.
   /// </summary>
   public const string ToggleVqe = "ToggleVqe";

   /// <summary>
   /// Clears the active query, diagram canvas, and execution results from the workspace.
   /// </summary>
   public const string ClearWorkspace = "ClearWorkspace";

   /// <summary>
   /// Forces a UI and state refresh across active workspace components.
   /// </summary>
   public const string RefreshWorkspace = "RefreshWorkspace";

   // ==========================================
   // 4. DATA EXPORT
   // ==========================================

   /// <summary>
   /// Exports the current query result set to a CSV file.
   /// </summary>
   public const string ExportCsv = "ExportCsv";

   /// <summary>
   /// Exports the current query result set to a JSON file.
   /// </summary>
   public const string ExportJson = "ExportJson";

   /// <summary>
   /// Exports the current query result set to an Excel spreadsheet.
   /// </summary>
   public const string ExportExcel = "ExportExcel";

   // ==========================================
   // 5. SETTINGS
   // ==========================================

   /// <summary>
   /// Opens the application settings and user preferences dialog.
   /// </summary>
   public const string OpenSettings = "OpenSettings";

   // ==========================================
   // 6. DDL & DATABASE OBJECTS
   // ==========================================

   /// <summary>
   /// Opens the visual table schema designer dialog.
   /// </summary>
   public const string OpenTableDesigner = "OpenTableDesigner";

   /// <summary>
   /// Opens the database view designer or editor workflow.
   /// </summary>
   public const string OpenViewDesigner = "OpenViewDesigner";

   /// <summary>
   /// Opens the stored procedure designer or editor workflow.
   /// </summary>
   public const string OpenProcedureDesigner = "OpenProcedureDesigner";

   // ==========================================
   // 7. HELP & ABOUT
   // ==========================================

   /// <summary>
   /// Opens the user manual documentation.
   /// </summary>
   public const string OpenUserManual = "OpenUserManual";

   /// <summary>
   /// Opens the issue tracker page for reporting bugs or requesting features.
   /// </summary>
   public const string ReportIssue = "ReportIssue";

   /// <summary>
   /// Opens the application information and license dialog.
   /// </summary>
   public const string OpenAboutDialog = "OpenAboutDialog";
}