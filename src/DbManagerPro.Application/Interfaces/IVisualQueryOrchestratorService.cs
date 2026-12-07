using System.Collections.Generic;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Entities.QueryBuilder;

namespace DbManagerPro.Application.Interfaces;

/// <summary>
/// Defines orchestration operations for the Visual Query Editor (VQE), coordinating
/// bidirectional SQL-to-AST translation, schema metadata synchronization, alias validation,
/// automatic join graph reconstruction, filter manipulation, and project serialization.
/// </summary>
public interface IVisualQueryOrchestratorService
{
   // ==========================================
   // 1. AST & SQL CONVERSION
   // ==========================================

   /// <summary>
   /// Parses raw T-SQL text into a visual <see cref="QueryDefinition"/> AST representation.
   /// </summary>
   /// <param name="sqlText">T-SQL query text to parse.</param>
   /// <returns>A populated <see cref="QueryDefinition"/> model for the visual designer.</returns>
   QueryDefinition ParseToVisual(string sqlText);

   /// <summary>
   /// Renders a visual <see cref="QueryDefinition"/> AST model into an executable T-SQL query string.
   /// </summary>
   /// <param name="queryDefinition">The visual query definition to serialize into SQL.</param>
   /// <returns>A generated T-SQL query string.</returns>
   string RenderToSql(QueryDefinition queryDefinition);

   // ==========================================
   // 2. SCHEMA & ALIAS MANAGEMENT
   // ==========================================

   /// <summary>
   /// Synchronizes available column metadata across all tables and join nodes in the query definition
   /// using the active database schema cache.
   /// </summary>
   /// <param name="queryDefinition">The active query definition to enrich with column metadata.</param>
   /// <param name="schema">Cached database metadata schema containing table and column definitions.</param>
   void SyncAvailableColumns(QueryDefinition queryDefinition, DatabaseSchemaCache schema);

   /// <summary>
   /// Validates whether a proposed table alias is syntactically valid and unique within the query scope.
   /// </summary>
   /// <param name="queryDefinition">The active query definition containing existing table aliases.</param>
   /// <param name="newAlias">Proposed alias string to validate.</param>
   /// <param name="isMainTable"><c>true</c> if the alias belongs to the root <c>FROM</c> table; otherwise <c>false</c>.</param>
   /// <param name="currentJoin">The target <see cref="JoinNode"/> being edited when <paramref name="isMainTable"/> is <c>false</c>.</param>
   /// <param name="errorMessage">Outputs a descriptive validation error message if validation fails.</param>
   /// <returns><c>true</c> if the alias is valid and available; otherwise <c>false</c>.</returns>
   bool ValidateAlias(QueryDefinition queryDefinition, string newAlias, bool isMainTable, JoinNode? currentJoin, out string errorMessage);

   /// <summary>
   /// Propagates a table name or alias rename across all projections, join predicates, filters,
   /// grouping, and ordering nodes in the query definition.
   /// </summary>
   /// <param name="queryDefinition">The active query definition to update.</param>
   /// <param name="oldIdentifier">Previous table name or alias referenced by expressions.</param>
   /// <param name="newIdentifier">New table name or alias to apply.</param>
   void CascadeTableNameUpdate(QueryDefinition queryDefinition, string oldIdentifier, string newIdentifier);

   // ==========================================
   // 3. VISUAL QUERY BUILDING & FILTERS
   // ==========================================

   /// <summary>
   /// Automatically constructs or updates a <see cref="QueryDefinition"/> AST from a set of selected table names
   /// by inferring foreign key join paths from the database schema.
   /// </summary>
   /// <param name="selectedTables">Set of table names selected on the VQE canvas.</param>
   /// <param name="schema">Cached database metadata schema used to resolve relationships.</param>
   /// <returns>An updated <see cref="QueryDefinition"/> with inferred tables and joins.</returns>
   QueryDefinition RebuildAstAutomatically(HashSet<string> selectedTables, DatabaseSchemaCache schema);

   /// <summary>
   /// Retrieves all active table names or aliases currently participating in the query definition.
   /// </summary>
   /// <param name="queryDefinition">The active query definition.</param>
   /// <returns>A list of table identifiers available for column selection and filtering.</returns>
   List<string> GetAvailableTables(QueryDefinition queryDefinition);

   /// <summary>
   /// Appends a new default <see cref="WhereNode"/> filter condition to the query definition.
   /// </summary>
   /// <param name="queryDefinition">The active query definition to modify.</param>
   void AddWhereCondition(QueryDefinition queryDefinition);

   /// <summary>
   /// Removes the specified <see cref="WhereNode"/> filter condition from the query definition.
   /// </summary>
   /// <param name="queryDefinition">The active query definition to modify.</param>
   /// <param name="node">The filter condition node to remove.</param>
   void RemoveWhereCondition(QueryDefinition queryDefinition, WhereNode node);

   // ==========================================
   // 4. PROJECT SERIALIZATION
   // ==========================================

   /// <summary>
   /// Serializes a <see cref="QueryDefinition"/> visual query model into a JSON project representation.
   /// </summary>
   /// <param name="queryDefinition">The query definition to serialize.</param>
   /// <returns>A JSON string representing the visual query project.</returns>
   string SerializeProject(QueryDefinition queryDefinition);

   /// <summary>
   /// Deserializes a JSON visual query project string back into a <see cref="QueryDefinition"/> model.
   /// </summary>
   /// <param name="jsonContent">Serialized JSON project content.</param>
   /// <returns>A reconstructed <see cref="QueryDefinition"/> instance.</returns>
   QueryDefinition DeserializeProject(string jsonContent);
}