using System.Collections.Generic;
using System.Linq;
using DbManagerPro.Domain.Entities.QueryBuilder;
using DbManagerPro.Domain.Enums;
using DbManagerPro.Presentation.Models.Vqe;

namespace DbManagerPro.Presentation.Helpers;

/// <summary>
/// Central manager responsible for synchronizing state between the visual diagram (UI)
/// and the <see cref="QueryDefinition"/> domain AST model.
/// </summary>
public static class VqeQueryManager
{
   // ==========================================
   // 1. STATE SYNCHRONIZATION (AST -> UI)
   // ==========================================

   /// <summary>
   /// Refreshes the visual state of tables and columns on the canvas based on the current <see cref="QueryDefinition"/> AST.
   /// </summary>
   public static void SyncVisualState(QueryDefinition query, IEnumerable<VisualTable> visualTables)
   {
      if (query == null || visualTables == null) return;

      foreach (var visTable in visualTables)
      {
         // A table is identified by its alias if present, otherwise by its physical name
         string tableRef = string.IsNullOrEmpty(visTable.Alias) ? visTable.Name : visTable.Alias;

         // Table-level indicators
         visTable.HasGrouping = query.SelectColumns.Any(c =>
            c.IsGroupBy && (c.TableName == tableRef || string.IsNullOrEmpty(c.TableName)));

         visTable.HasHaving = query.HavingConditions != null &&
            query.HavingConditions.Any(c => c.TableName == tableRef || string.IsNullOrEmpty(c.TableName));

         if (visTable.Columns == null) continue;

         // Check status for each column within the table
         foreach (var visCol in visTable.Columns)
         {
            var astCol = query.SelectColumns.FirstOrDefault(c =>
               c.ColumnName == visCol.Name &&
               (c.TableName == tableRef || string.IsNullOrEmpty(c.TableName)));

            if (astCol != null)
            {
               visCol.IsSelected = astCol.IsVisible;
               visCol.IsAggregate = astCol.Aggregate != AggregateFunction.None;
               visCol.IsGroupBy = astCol.IsGroupBy;
               visCol.Alias = astCol.Alias;
            }
            else
            {
               visCol.IsSelected = false;
               visCol.IsAggregate = false;
               visCol.IsGroupBy = false;
               visCol.Alias = null;
            }

            // Check whether this column participates in a HAVING condition
            visCol.HasHaving = query.HavingConditions != null &&
               query.HavingConditions.Any(c =>
                  (c.TableName == tableRef || string.IsNullOrEmpty(c.TableName)) &&
                  c.ColumnName != null &&
                  (c.ColumnName == visCol.Name || c.ColumnName.Contains($"({visCol.Name})")));
         }
      }
   }

   // ==========================================
   // 2. COLUMN MANAGEMENT (UI -> AST)
   // ==========================================

   /// <summary>
   /// Toggles column selection (visibility in the SELECT clause).
   /// </summary>
   public static void ToggleColumnSelection(QueryDefinition query, string tableName, VisualColumn column)
   {
      if (query == null || column == null) return;

      column.IsSelected = !column.IsSelected;
      var existingCol = query.SelectColumns.FirstOrDefault(c =>
         c.TableName == tableName && c.ColumnName == column.Name);

      if (column.IsSelected)
      {
         if (existingCol == null)
         {
            query.SelectColumns.Add(new ColumnNode
            {
               TableName = tableName,
               ColumnName = column.Name,
               IsVisible = true
            });
         }
         else
         {
            existingCol.IsVisible = true;
         }
      }
      else if (existingCol != null)
      {
         existingCol.IsVisible = false;
         existingCol.IsGroupBy = false;
      }
   }

   /// <summary>
   /// Selects or deselects all columns within a single table.
   /// </summary>
   public static void SetAllColumnsSelection(
      QueryDefinition query,
      string tableId,
      IEnumerable<VisualColumn> columns,
      bool isSelected)
   {
      if (query == null || columns == null) return;

      foreach (var col in columns)
      {
         col.IsSelected = isSelected;
         var existingCol = query.SelectColumns.FirstOrDefault(c =>
            c.TableName == tableId && c.ColumnName == col.Name);

         if (isSelected)
         {
            if (existingCol == null)
            {
               query.SelectColumns.Add(new ColumnNode
               {
                  TableName = tableId,
                  ColumnName = col.Name,
                  IsVisible = true
               });
            }
            else
            {
               existingCol.IsVisible = true;
            }
         }
         else if (existingCol != null)
         {
            existingCol.IsVisible = false;
            existingCol.IsGroupBy = false;
         }
      }
   }

   // ==========================================
   // 3. AGGREGATIONS AND GROUPING (UI -> AST)
   // ==========================================

   /// <summary>
   /// Sets the aggregate function on a column and triggers automatic GROUP BY synchronization.
   /// </summary>
   public static void SetColumnAggregation(
      QueryDefinition query,
      string tableId,
      string columnName,
      AggregateFunction agg)
   {
      if (query == null) return;

      var astCol = query.SelectColumns.FirstOrDefault(c =>
         c.ColumnName == columnName &&
         (c.TableName == tableId || string.IsNullOrEmpty(c.TableName)));

      if (astCol == null)
      {
         if (agg == AggregateFunction.None) return;

         astCol = new ColumnNode
         {
            ColumnName = columnName,
            TableName = tableId,
            Aggregate = agg,
            IsVisible = true
         };
         query.SelectColumns.Add(astCol);
      }
      else
      {
         astCol.Aggregate = agg;
         if (agg != AggregateFunction.None) astCol.IsVisible = true;
      }

      // Smart Auto-GROUP-BY logic:
      // If at least one aggregate function (COUNT, SUM, etc.) is active, all other visible columns must be grouped.
      bool hasAnyAggregates = query.SelectColumns.Any(c => c.Aggregate != AggregateFunction.None);

      foreach (var col in query.SelectColumns)
      {
         if (hasAnyAggregates)
         {
            if (col.IsVisible && col.Aggregate == AggregateFunction.None)
               col.IsGroupBy = true;
            else if (col.Aggregate != AggregateFunction.None)
               col.IsGroupBy = false;
         }
         else
         {
            col.IsGroupBy = false;
         }
      }
   }

   // ==========================================
   // 4. RELATIONSHIP / JOIN MANAGEMENT (UI -> AST)
   // ==========================================

   /// <summary>
   /// Updates the SQL JOIN type (e.g., from INNER JOIN to LEFT JOIN) in both the visual model and the AST.
   /// </summary>
   public static bool UpdateJoinType(QueryDefinition query, VisualRelationship selectedJoin, JoinType newType)
   {
      if (selectedJoin == null || query?.Joins == null) return false;

      selectedJoin.JoinType = newType;

      var domainJoin = query.Joins.FirstOrDefault(j =>
         (j.TargetAlias == selectedJoin.TargetTableId || j.TargetTable == selectedJoin.TargetTableId) &&
         j.LeftColumn?.ColumnName == selectedJoin.SourceColumnName &&
         j.RightColumn?.ColumnName == selectedJoin.TargetColumnName);

      if (domainJoin != null)
      {
         domainJoin.JoinType = newType;
         return true;
      }

      return false;
   }

   /// <summary>
   /// Removes a JOIN from both the visual relationship collection and the AST tree.
   /// </summary>
   public static bool DeleteJoin(
      QueryDefinition query,
      VisualRelationship selectedJoin,
      List<VisualRelationship> visualRelationships)
   {
      if (selectedJoin == null || query?.Joins == null) return false;

      var domainJoin = query.Joins.FirstOrDefault(j =>
         (j.TargetAlias == selectedJoin.TargetTableId || j.TargetTable == selectedJoin.TargetTableId) &&
         j.LeftColumn?.ColumnName == selectedJoin.SourceColumnName &&
         j.RightColumn?.ColumnName == selectedJoin.TargetColumnName);

      if (domainJoin != null)
      {
         query.Joins.Remove(domainJoin);
         visualRelationships?.Remove(selectedJoin);
         return true;
      }

      return false;
   }

   // ==========================================
   // 5. TABLE MANAGEMENT (UI -> AST)
   // ==========================================

   /// <summary>
   /// Removes a table from the diagram and cascades the removal across all associated columns, JOINs, and HAVING conditions.
   /// </summary>
   public static void RemoveTable(
      QueryDefinition query,
      string tableId,
      List<VisualTable> visualTables,
      List<VisualRelationship> visualRelationships)
   {
      if (query == null) return;

      // 1. Remove from visual UI collections
      var tableToRemove = visualTables?.FirstOrDefault(t => t.Id == tableId);
      if (tableToRemove != null) visualTables!.Remove(tableToRemove);

      visualRelationships?.RemoveAll(r => r.SourceTableId == tableId || r.TargetTableId == tableId);

      // 2. Remove all columns belonging to this table from SELECT and GROUP BY
      query.SelectColumns.RemoveAll(c => c.TableName == tableId);

      if (query.HavingConditions != null)
         query.HavingConditions.RemoveAll(h => h.TableName == tableId);

      // 3. Remove matching domain JOIN entries
      if (query.Joins != null)
         query.Joins.RemoveAll(j => j.TargetAlias == tableId || j.TargetTable == tableId);

      // 4. If the root (FROM) table was deleted, reset the entire query state
      if (query.MainAlias == tableId || query.MainTable == tableId)
      {
         query.MainTable = string.Empty;
         query.MainAlias = string.Empty;
         query.SelectColumns.Clear();
         query.HavingConditions?.Clear();
         query.Joins?.Clear();
         visualTables?.Clear();
         visualRelationships?.Clear();
      }
   }

   /// <summary>
   /// Updates a table alias and propagates the new identifier reference throughout the entire AST and visual canvas.
   /// </summary>
   public static void UpdateTableAlias(
      QueryDefinition query,
      string oldTableId,
      string newAlias,
      List<VisualTable> visualTables,
      List<VisualRelationship> visualRelationships)
   {
      if (query == null) return;

      string actualNewId;

      // 1. Update the domain table entry (Main table or Join target)
      if (query.MainAlias == oldTableId || query.MainTable == oldTableId)
      {
         query.MainAlias = newAlias;
         actualNewId = string.IsNullOrWhiteSpace(newAlias) ? query.MainTable : newAlias;
      }
      else
      {
         var join = query.Joins?.FirstOrDefault(j => j.TargetAlias == oldTableId || j.TargetTable == oldTableId);
         if (join != null)
         {
            join.TargetAlias = newAlias;
            actualNewId = string.IsNullOrWhiteSpace(newAlias) ? join.TargetTable : newAlias;
         }
         else
         {
            return; // Table not found
         }
      }

      if (actualNewId == oldTableId) return; // Effective identifier did not change

      // 2. Propagate to SELECT columns
      foreach (var col in query.SelectColumns.Where(c => c.TableName == oldTableId))
      {
         col.TableName = actualNewId;
      }

      // 3. Propagate to HAVING conditions
      if (query.HavingConditions != null)
      {
         foreach (var cond in query.HavingConditions.Where(h => h.TableName == oldTableId))
         {
            cond.TableName = actualNewId;
         }
      }

      // 4. Propagate to JOIN column references
      if (query.Joins != null)
      {
         foreach (var j in query.Joins)
         {
            if (j.LeftColumn?.TableName == oldTableId) j.LeftColumn.TableName = actualNewId;
            if (j.RightColumn?.TableName == oldTableId) j.RightColumn.TableName = actualNewId;
         }
      }

      // 5. Update visual models on the canvas
      var visTable = visualTables?.FirstOrDefault(t => t.Id == oldTableId);
      if (visTable != null)
      {
         visTable.Alias = newAlias;
         visTable.Id = actualNewId;
      }

      if (visualRelationships != null)
      {
         foreach (var rel in visualRelationships)
         {
            if (rel.SourceTableId == oldTableId) rel.SourceTableId = actualNewId;
            if (rel.TargetTableId == oldTableId) rel.TargetTableId = actualNewId;
         }
      }
   }
}