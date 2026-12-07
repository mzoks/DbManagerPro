using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Entities.QueryBuilder;
using DbManagerPro.Domain.Enums;

namespace DbManagerPro.Application.Services;

/// <summary>
/// Application service responsible for orchestrating the Visual Query Editor (VQE),
/// coordinating bidirectional SQL-to-AST translation, schema metadata synchronization,
/// alias validation, automatic join graph reconstruction, filter manipulation, and project serialization.
/// </summary>
public class VisualQueryOrchestratorService : IVisualQueryOrchestratorService
{
   // ==========================================
   // 1. DEPENDENCIES & STATIC CONFIGURATION
   // ==========================================

   private static readonly Regex ValidAliasRegex = new(@"^[a-zA-Z_][a-zA-Z0-9_]*$", RegexOptions.Compiled);
   private static readonly JsonSerializerOptions ProjectJsonOptions = new() { WriteIndented = true };

   private readonly ISqlParserService _sqlParser;
   private readonly ISqlGeneratorService _sqlGenerator;

   // ==========================================
   // 2. CONSTRUCTOR
   // ==========================================

   /// <summary>
   /// Initializes a new instance of the <see cref="VisualQueryOrchestratorService"/> class.
   /// </summary>
   public VisualQueryOrchestratorService(ISqlParserService sqlParser, ISqlGeneratorService sqlGenerator)
   {
      _sqlParser = sqlParser ?? throw new ArgumentNullException(nameof(sqlParser));
      _sqlGenerator = sqlGenerator ?? throw new ArgumentNullException(nameof(sqlGenerator));
   }

   // ==========================================
   // 3. AST & SQL CONVERSION
   // ==========================================

   /// <summary>
   /// Parses raw T-SQL text into a visual <see cref="QueryDefinition"/> AST representation.
   /// </summary>
   public QueryDefinition ParseToVisual(string sqlText)
   {
      if (string.IsNullOrWhiteSpace(sqlText))
         return new QueryDefinition();

      var queryDef = _sqlParser.ParseToAst(sqlText);
      EnsureCollectionsInitialized(queryDef);

      return queryDef;
   }

   /// <summary>
   /// Renders a visual <see cref="QueryDefinition"/> AST model into an executable T-SQL query string.
   /// </summary>
   public string RenderToSql(QueryDefinition queryDefinition)
   {
      ArgumentNullException.ThrowIfNull(queryDefinition);
      return _sqlGenerator.GenerateSql(queryDefinition);
   }

   // ==========================================
   // 4. SCHEMA & ALIAS MANAGEMENT
   // ==========================================

   /// <summary>
   /// Synchronizes available column metadata across all tables and join nodes in the query definition
   /// using the active database schema cache.
   /// </summary>
   public void SyncAvailableColumns(QueryDefinition queryDefinition, DatabaseSchemaCache schema)
   {
      if (queryDefinition == null || schema == null)
         return;

      var tablesInQuery = new List<(string Schema, string Table, string Alias)>
      {
         (queryDefinition.MainSchema, queryDefinition.MainTable, queryDefinition.MainAlias)
      };

      foreach (var join in queryDefinition.Joins)
      {
         tablesInQuery.Add((join.TargetSchema, join.TargetTable, join.TargetAlias));
      }

      var existingCols = queryDefinition.SelectColumns.ToList();
      queryDefinition.SelectColumns.Clear();

      foreach (var t in tablesInQuery)
      {
         var tableMeta = schema.Tables.FirstOrDefault(x =>
            x.Name.Equals(t.Table, StringComparison.OrdinalIgnoreCase) &&
            (string.IsNullOrWhiteSpace(t.Schema) || x.Schema.Equals(t.Schema, StringComparison.OrdinalIgnoreCase)))
            ?? schema.Tables.FirstOrDefault(x => x.Name.Equals(t.Table, StringComparison.OrdinalIgnoreCase));

         if (tableMeta == null)
            continue;

         string targetTableName = string.IsNullOrWhiteSpace(t.Alias) ? t.Table : t.Alias;

         foreach (var colMeta in tableMeta.Columns)
         {
            var existing = existingCols.FirstOrDefault(c =>
               c.TableName.Equals(targetTableName, StringComparison.OrdinalIgnoreCase) &&
               c.ColumnName.Equals(colMeta.Name, StringComparison.OrdinalIgnoreCase));

            if (existing != null)
            {
               queryDefinition.SelectColumns.Add(existing);
            }
            else
            {
               queryDefinition.SelectColumns.Add(new ColumnNode
               {
                  SchemaName = t.Schema,
                  TableName = targetTableName,
                  ColumnName = colMeta.Name,
                  DataType = colMeta.DataType?.ToString() ?? "unknown",
                  IsVisible = false
               });
            }
         }
      }
   }

   /// <summary>
   /// Validates whether a proposed table alias is syntactically valid and unique within the query scope.
   /// </summary>
   public bool ValidateAlias(QueryDefinition queryDefinition, string newAlias, bool isMainTable, JoinNode? currentJoin, out string errorMessage)
   {
      ArgumentNullException.ThrowIfNull(queryDefinition);
      errorMessage = string.Empty;

      if (string.IsNullOrWhiteSpace(newAlias))
         return true;

      if (!ValidAliasRegex.IsMatch(newAlias))
      {
         errorMessage = ErrorCode.InvalidAliasFormat.ToString();
         return false;
      }

      var existingNames = new List<string>();

      if (!isMainTable)
         existingNames.Add(string.IsNullOrWhiteSpace(queryDefinition.MainAlias) ? queryDefinition.MainTable : queryDefinition.MainAlias);

      foreach (var join in queryDefinition.Joins)
      {
         if (join == currentJoin)
            continue;

         existingNames.Add(string.IsNullOrWhiteSpace(join.TargetAlias) ? join.TargetTable : join.TargetAlias);
      }

      if (existingNames.Any(x => x.Equals(newAlias, StringComparison.OrdinalIgnoreCase)))
      {
         errorMessage = ErrorCode.DuplicateAliasName.ToString();
         return false;
      }

      return true;
   }

   /// <summary>
   /// Propagates a table name or alias rename across all projections, join predicates,
   /// and filter nodes in the query definition.
   /// </summary>
   public void CascadeTableNameUpdate(QueryDefinition queryDefinition, string oldIdentifier, string newIdentifier)
   {
      if (queryDefinition == null || string.IsNullOrWhiteSpace(oldIdentifier) || string.IsNullOrWhiteSpace(newIdentifier))
         return;

      if (oldIdentifier.Equals(newIdentifier, StringComparison.OrdinalIgnoreCase))
         return;

      foreach (var col in queryDefinition.SelectColumns.Where(c => c.TableName.Equals(oldIdentifier, StringComparison.OrdinalIgnoreCase)))
      {
         col.TableName = newIdentifier;
      }

      foreach (var join in queryDefinition.Joins)
      {
         if (join.LeftColumn != null && join.LeftColumn.TableName.Equals(oldIdentifier, StringComparison.OrdinalIgnoreCase))
            join.LeftColumn.TableName = newIdentifier;

         if (join.RightColumn != null && join.RightColumn.TableName.Equals(oldIdentifier, StringComparison.OrdinalIgnoreCase))
            join.RightColumn.TableName = newIdentifier;
      }

      foreach (var where in queryDefinition.WhereConditions)
      {
         if (where.TableName.Equals(oldIdentifier, StringComparison.OrdinalIgnoreCase))
            where.TableName = newIdentifier;
      }
   }

   // ==========================================
   // 5. SMART AUTO-JOIN & VISUAL QUERY BUILDING
   // ==========================================

   /// <summary>
   /// Automatically constructs a <see cref="QueryDefinition"/> AST from a set of selected table names
   /// by inferring foreign key join paths from the database schema.
   /// </summary>
   public QueryDefinition RebuildAstAutomatically(HashSet<string> selectedTables, DatabaseSchemaCache schema)
   {
      if (selectedTables == null || !selectedTables.Any() || schema == null)
         return new QueryDefinition();

      string bestMainTable = selectedTables.First();
      int maxOutgoingFks = -1;

      // Identify the central table with the highest number of outgoing foreign keys within the selection
      foreach (var tbl in selectedTables)
      {
         var meta = schema.Tables.FirstOrDefault(t => t.Name.Equals(tbl, StringComparison.OrdinalIgnoreCase));
         if (meta == null)
            continue;

         int outgoingCount = meta.ForeignKeys.Count(fk =>
            selectedTables.Any(s => s.Equals(fk.ReferencedTable, StringComparison.OrdinalIgnoreCase)));

         if (outgoingCount > maxOutgoingFks)
         {
            maxOutgoingFks = outgoingCount;
            bestMainTable = meta.Name;
         }
      }

      var mainMeta = schema.Tables.FirstOrDefault(t => t.Name.Equals(bestMainTable, StringComparison.OrdinalIgnoreCase));
      if (mainMeta == null)
         return new QueryDefinition();

      var queryDefinition = new QueryDefinition
      {
         Type = QueryType.Select,
         MainSchema = mainMeta.Schema,
         MainTable = mainMeta.Name
      };

      var tablesToJoin = selectedTables
         .Where(t => !t.Equals(mainMeta.Name, StringComparison.OrdinalIgnoreCase))
         .ToList();

      var joinedTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { mainMeta.Name };
      bool madeProgress;

      // Iteratively connect remaining tables via direct or reverse foreign key relationships
      do
      {
         madeProgress = false;

         for (int i = tablesToJoin.Count - 1; i >= 0; i--)
         {
            var candidate = tablesToJoin[i];
            var candidateMeta = schema.Tables.FirstOrDefault(t => t.Name.Equals(candidate, StringComparison.OrdinalIgnoreCase));

            if (candidateMeta == null)
            {
               tablesToJoin.RemoveAt(i);
               continue;
            }

            bool joined = false;

            foreach (var joinedTbl in joinedTables)
            {
               var joinedMeta = schema.Tables.FirstOrDefault(t => t.Name.Equals(joinedTbl, StringComparison.OrdinalIgnoreCase));
               if (joinedMeta == null)
                  continue;

               // Attempt 1: Foreign key from an already joined table referencing the candidate table
               var fkJoinedToCandidate = joinedMeta.ForeignKeys.FirstOrDefault(fk =>
                  fk.ReferencedTable.Equals(candidateMeta.Name, StringComparison.OrdinalIgnoreCase));

               if (fkJoinedToCandidate != null)
               {
                  queryDefinition.Joins.Add(new JoinNode
                  {
                     JoinType = JoinType.Left,
                     TargetSchema = candidateMeta.Schema,
                     TargetTable = candidateMeta.Name,
                     LeftColumn = new ColumnNode { TableName = joinedMeta.Name, ColumnName = fkJoinedToCandidate.ParentColumn },
                     RightColumn = new ColumnNode { TableName = candidateMeta.Name, ColumnName = fkJoinedToCandidate.ReferencedColumn }
                  });
                  joined = true;
                  break;
               }

               // Attempt 2: Foreign key from the candidate table referencing an already joined table
               var fkCandidateToJoined = candidateMeta.ForeignKeys.FirstOrDefault(fk =>
                  fk.ReferencedTable.Equals(joinedMeta.Name, StringComparison.OrdinalIgnoreCase));

               if (fkCandidateToJoined != null)
               {
                  queryDefinition.Joins.Add(new JoinNode
                  {
                     JoinType = JoinType.Left,
                     TargetSchema = candidateMeta.Schema,
                     TargetTable = candidateMeta.Name,
                     LeftColumn = new ColumnNode { TableName = candidateMeta.Name, ColumnName = fkCandidateToJoined.ParentColumn },
                     RightColumn = new ColumnNode { TableName = joinedMeta.Name, ColumnName = fkCandidateToJoined.ReferencedColumn }
                  });
                  joined = true;
                  break;
               }
            }

            if (joined)
            {
               joinedTables.Add(candidateMeta.Name);
               tablesToJoin.RemoveAt(i);
               madeProgress = true;
            }
         }
      } while (madeProgress && tablesToJoin.Any());

      // Append disconnected ("orphan") tables without foreign key relationships as CROSS JOINs
      foreach (var orphan in tablesToJoin)
      {
         var orphanMeta = schema.Tables.FirstOrDefault(t => t.Name.Equals(orphan, StringComparison.OrdinalIgnoreCase));
         if (orphanMeta == null)
            continue;

         queryDefinition.Joins.Add(new JoinNode
         {
            JoinType = JoinType.Cross,
            TargetSchema = orphanMeta.Schema,
            TargetTable = orphanMeta.Name,
            LeftColumn = new ColumnNode { TableName = mainMeta.Name, ColumnName = string.Empty },
            RightColumn = new ColumnNode { TableName = orphanMeta.Name, ColumnName = string.Empty }
         });
      }

      return queryDefinition;
   }

   /// <summary>
   /// Retrieves all active table names or aliases currently participating in the query definition.
   /// </summary>
   public List<string> GetAvailableTables(QueryDefinition queryDefinition)
   {
      if (queryDefinition == null)
         return new List<string>();

      var tables = new List<string>();

      var mainIdentifier = !string.IsNullOrWhiteSpace(queryDefinition.MainAlias)
         ? queryDefinition.MainAlias
         : queryDefinition.MainTable;

      if (!string.IsNullOrWhiteSpace(mainIdentifier))
         tables.Add(mainIdentifier);

      foreach (var join in queryDefinition.Joins)
      {
         var joinIdentifier = !string.IsNullOrWhiteSpace(join.TargetAlias)
            ? join.TargetAlias
            : join.TargetTable;

         if (!string.IsNullOrWhiteSpace(joinIdentifier))
            tables.Add(joinIdentifier);
      }

      return tables.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
   }

   /// <summary>
   /// Appends a new default <see cref="WhereNode"/> filter condition to the query definition.
   /// </summary>
   public void AddWhereCondition(QueryDefinition queryDefinition)
   {
      ArgumentNullException.ThrowIfNull(queryDefinition);

      string defaultTable = GetAvailableTables(queryDefinition).FirstOrDefault() ?? string.Empty;
      queryDefinition.WhereConditions.Add(new WhereNode { TableName = defaultTable });
   }

   /// <summary>
   /// Removes the specified <see cref="WhereNode"/> filter condition from the query definition.
   /// </summary>
   public void RemoveWhereCondition(QueryDefinition queryDefinition, WhereNode node)
   {
      if (queryDefinition == null || node == null)
         return;

      queryDefinition.WhereConditions.Remove(node);
   }

   // ==========================================
   // 6. PROJECT SERIALIZATION
   // ==========================================

   /// <summary>
   /// Serializes a <see cref="QueryDefinition"/> visual query model into an indented JSON string.
   /// </summary>
   public string SerializeProject(QueryDefinition queryDefinition)
   {
      ArgumentNullException.ThrowIfNull(queryDefinition);
      return JsonSerializer.Serialize(queryDefinition, ProjectJsonOptions);
   }

   /// <summary>
   /// Deserializes a JSON visual query project string back into a <see cref="QueryDefinition"/> model.
   /// </summary>
   public QueryDefinition DeserializeProject(string jsonContent)
   {
      if (string.IsNullOrWhiteSpace(jsonContent))
         return new QueryDefinition();

      var queryDef = JsonSerializer.Deserialize<QueryDefinition>(jsonContent) ?? new QueryDefinition();
      EnsureCollectionsInitialized(queryDef);

      return queryDef;
   }

   // ==========================================
   // 7. PRIVATE HELPERS
   // ==========================================

   private static void EnsureCollectionsInitialized(QueryDefinition queryDef)
   {
      queryDef.SelectColumns ??= new List<ColumnNode>();
      queryDef.WhereConditions ??= new List<WhereNode>();
      queryDef.Joins ??= new List<JoinNode>();
   }
}