using Dapper;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Enums;
using System.Text;

namespace DbManagerPro.Infrastructure.Services;

/// <summary>
/// Service responsible for managing data in the resulting DataGrid.
/// Contains logic for mapping primary keys and auto-saving (Inline Edit) modified cells.
/// </summary>
public class DataGridService : IDataGridService
{
   // ==========================================
   // 1. DEPENDENCIES & CONSTRUCTOR
   // ==========================================

   private readonly IDbExplorerService _dbExplorer;

   public DataGridService(IDbExplorerService dbExplorer)
   {
      _dbExplorer = dbExplorer;
   }


   // ==========================================
   // 2. CORE LOGIC (INLINE EDITING)
   // ==========================================

   /// <summary>
   /// Parses modified cells from the UI grid and generates safe, parameterized UPDATE SQL queries.
   /// Supports updating multiple tables simultaneously if the displayed row is the result of a JOIN operation.
   /// </summary>
   /// <param name="connectionString">Database connection string.</param>
   /// <param name="editedCells">Dictionary of modified cells. Expected key format: "prefix_{RowId}_{ColumnName}".</param>
   /// <param name="queryResults">Original query results (rows) from which we extract the Primary Key value.</param>
   /// <param name="resultColumns">Column metadata (BaseTableName, BaseColumnName, IsPrimaryKey).</param>
   /// <returns>A tuple containing the success status, number of statements executed, number of affected rows, and an optional error message.</returns>
   public async Task<(bool IsSuccess, int StatementsExecuted, int RowsAffected, string ErrorMessage)> SaveInlineEditsAsync(
       string connectionString,
       Dictionary<string, object?> editedCells,
       List<dynamic> queryResults,
       List<ResultColumnMetadata> resultColumns)
   {
      if (string.IsNullOrWhiteSpace(connectionString) || !editedCells.Any() || queryResults == null)
      {
         return (false, 0, 0, ErrorCode.NoDataToSave.ToString());
      }

      try
      {
         // 1. Parsing keys from UI and grouping by row (RowId)
         var editsByRow = editedCells
             .Select(kvp =>
             {
                // Expected key format: "edit_5_ColumnName" (Splits into max 3 parts)
                var parts = kvp.Key.Split('_', 3);
                int rowId = int.Parse(parts[1]);
                string colName = parts[2];

                return new { RowId = rowId, ColName = colName, NewValue = kvp.Value };
             })
             .GroupBy(x => x.RowId);

         var sb = new StringBuilder();
         var dapperParams = new DynamicParameters();

         int paramIndex = 0;
         int successfulRows = 0;

         // 2. Iterating through each modified row
         foreach (var rowEdits in editsByRow)
         {
            int rowId = rowEdits.Key;
            var rowData = (IDictionary<string, object>)queryResults[rowId];

            // Grouping modifications within the same row by the source (Base) table
            var editsByTable = rowEdits.GroupBy(e =>
                resultColumns.First(c => c.ColumnName == e.ColName).BaseTableName);

            // 3. Generating an UPDATE command for each individual table
            foreach (var tableGroup in editsByTable)
            {
               string baseTableName = tableGroup.Key;

               if (string.IsNullOrEmpty(baseTableName))
               {
                  return (false, 0, 0, ErrorCode.FieldNotFromBaseTable.ToString());
               }

               var pkColumnFromResult = resultColumns.FirstOrDefault(c => c.BaseTableName == baseTableName && c.IsPrimaryKey);

               if (pkColumnFromResult == null)
               {
                  // We removed the dynamic table name injection here to keep it a pure Enum string for easy UI translation
                  return (false, 0, 0, ErrorCode.MissingPrimaryKeyForUpdate.ToString());
               }

               string schemaName = string.IsNullOrEmpty(pkColumnFromResult.BaseSchemaName) ? "dbo" : pkColumnFromResult.BaseSchemaName;
               string fullTableName = $"[{schemaName}].[{baseTableName}]";

               sb.AppendLine($"UPDATE {fullTableName} SET ");

               var editList = tableGroup.ToList();

               // Chaining columns for the SET clause
               for (int i = 0; i < editList.Count; i++)
               {
                  var edit = editList[i];
                  var paramName = $"@p{paramIndex++}";
                  dapperParams.Add(paramName, edit.NewValue);

                  var baseColName = resultColumns.First(c => c.ColumnName == edit.ColName).BaseColumnName;
                  sb.Append($"    [{baseColName}] = {paramName}");
                  sb.AppendLine(i < editList.Count - 1 ? "," : "");
               }

               // Parameter for the WHERE clause (Primary Key)
               var pkParamName = $"@pk{paramIndex++}";
               dapperParams.Add(pkParamName, rowData[pkColumnFromResult.ColumnName]);

               sb.AppendLine($"WHERE [{pkColumnFromResult.BaseColumnName}] = {pkParamName};");
               successfulRows++;
            }
         }

         if (sb.Length == 0)
         {
            return (true, 0, 0, string.Empty);
         }

         // 4. Executing the generated batch query via Dapper
         int affectedRows = await _dbExplorer.ExecuteNonQueryAsync(connectionString, sb.ToString(), dapperParams);

         return (true, successfulRows, affectedRows, string.Empty);
      }
      catch (Exception ex)
      {
         // For unexpected SQL errors (e.g., data truncation, constraint violations)
         return (false, 0, 0, ex.Message);
      }
   }


   // ==========================================
   // 3. HELPER METHODS (METADATA)
   // ==========================================

   /// <summary>
   /// Links system information about Primary Keys from <see cref="DatabaseSchemaCache"/> 
   /// with columns returned from the database. This is a prerequisite for Inline Editing to work.
   /// </summary>
   /// <param name="columns">List of column metadata from the executed query.</param>
   /// <param name="schema">Cached database schema.</param>
   public void MapPrimaryKeysToResultColumns(List<ResultColumnMetadata> columns, DatabaseSchemaCache schema)
   {
      if (columns == null || schema == null)
         return;

      foreach (var col in columns)
      {
         if (string.IsNullOrEmpty(col.BaseTableName))
            continue;

         var tableMeta = schema.Tables.FirstOrDefault(t => string.Equals(t.Name, col.BaseTableName, StringComparison.OrdinalIgnoreCase));

         if (tableMeta != null)
         {
            var colMeta = tableMeta.Columns.FirstOrDefault(c => string.Equals(c.Name, col.BaseColumnName, StringComparison.OrdinalIgnoreCase));

            if (colMeta != null && colMeta.IsPrimaryKey)
            {
               col.IsPrimaryKey = true;
            }
         }
      }
   }
}