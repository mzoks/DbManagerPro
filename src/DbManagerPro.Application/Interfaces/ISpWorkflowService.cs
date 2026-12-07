namespace DbManagerPro.Application.Interfaces;

/// <summary>
/// Defines script transformation workflows for database programmability objects
/// (stored procedures, views, and user-defined functions), supporting round-trip
/// test query conversion and metadata-tracked <c>ALTER</c> editing in the SQL editor.
/// </summary>
public interface ISpWorkflowService
{
   // ==========================================
   // 1. STORED PROCEDURE TEST & ROUND-TRIP CONVERSION
   // ==========================================

   /// <summary>
   /// Converts a raw stored procedure definition into an executable ad-hoc test script
   /// with parameter declarations and <c>SP_EDIT_MODE</c> tracking headers.
   /// </summary>
   /// <param name="schema">Database schema name (e.g., <c>dbo</c>).</param>
   /// <param name="spName">Name of the stored procedure.</param>
   /// <param name="spDefinition">Raw SQL definition retrieved from <c>OBJECT_DEFINITION</c>.</param>
   /// <returns>An executable SQL test script ready for the workspace editor.</returns>
   string ConvertSpToQuery(string schema, string spName, string spDefinition);

   /// <summary>
   /// Reconstructs an <c>ALTER PROCEDURE</c> DDL statement from a modified test script
   /// currently in <c>SP_EDIT_MODE</c>.
   /// </summary>
   /// <param name="editorText">Current SQL text from the workspace editor.</param>
   /// <returns>A clean <c>ALTER PROCEDURE</c> DDL statement ready for execution.</returns>
   string ConvertQueryToSp(string editorText);

   // ==========================================
   // 2. PROGRAMMABILITY OBJECT ALTER WORKFLOWS
   // ==========================================

   /// <summary>
   /// Determines whether the specified editor text contains active programmability edit-mode markers.
   /// </summary>
   /// <param name="editorText">Current SQL text from the workspace editor.</param>
   /// <returns><c>true</c> if the script is in object edit mode; otherwise <c>false</c>.</returns>
   bool IsInEditMode(string editorText);

   /// <summary>
   /// Converts a raw <c>CREATE</c> definition of a view, function, or procedure into an <c>ALTER</c> script
   /// wrapped with editor mode tracking markers.
   /// </summary>
   /// <param name="schema">Database schema name (e.g., <c>dbo</c>).</param>
   /// <param name="objectName">Name of the database object.</param>
   /// <param name="definition">Raw SQL definition retrieved from the database.</param>
   /// <param name="objectType">Target object category (e.g., <c>VIEW</c>, <c>FUNCTION</c>, or <c>PROCEDURE</c>).</param>
   /// <returns>An annotated <c>ALTER</c> script ready to be loaded into the editor.</returns>
   string PrepareAlterScriptForEditor(string schema, string objectName, string definition, string objectType);

   /// <summary>
   /// Strips internal editor mode markers from a modified <c>VIEW</c> or <c>FUNCTION</c> script
   /// to produce a clean <c>ALTER</c> statement for database execution.
   /// </summary>
   /// <param name="editorText">Current SQL text from the workspace editor.</param>
   /// <returns>A clean <c>ALTER</c> DDL script ready to execute against the database.</returns>
   string CleanEditorScriptForSave(string editorText);
}