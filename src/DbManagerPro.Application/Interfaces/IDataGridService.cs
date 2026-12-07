using System.Collections.Generic;
using System.Threading.Tasks;
using DbManagerPro.Domain.Entities;

namespace DbManagerPro.Application.Interfaces;

/// <summary>
/// Defines operations for mapping primary key metadata onto query result columns
/// and persisting inline edits made within the results data grid.
/// </summary>
public interface IDataGridService
{
   // ==========================================
   // 1. INLINE EDITING & PERSISTENCE
   // ==========================================

   /// <summary>
   /// Generates and executes parameterized database update statements for modified cells in the results grid.
   /// </summary>
   /// <param name="connectionString">Target database connection string.</param>
   /// <param name="editedCells">Map of edited cell keys and their updated values.</param>
   /// <param name="queryResults">Original query result rows used to resolve primary key and concurrency values.</param>
   /// <param name="resultColumns">Column metadata describing base tables, schemas, and primary key flags.</param>
   /// <returns>
   /// A tuple indicating overall success, the number of SQL statements executed,
   /// total rows affected, and an error message if the operation failed.
   /// </returns>
   Task<(bool IsSuccess, int StatementsExecuted, int RowsAffected, string ErrorMessage)> SaveInlineEditsAsync(
      string connectionString,
      Dictionary<string, object?> editedCells,
      List<dynamic> queryResults,
      List<ResultColumnMetadata> resultColumns);

   // ==========================================
   // 2. METADATA MAPPING
   // ==========================================

   /// <summary>
   /// Enriches query result column metadata with primary key indicators by matching base table
   /// and column names against the cached database schema.
   /// </summary>
   /// <param name="columns">Result column metadata list to annotate.</param>
   /// <param name="schema">Cached database metadata schema containing table and primary key definitions.</param>
   void MapPrimaryKeysToResultColumns(List<ResultColumnMetadata> columns, DatabaseSchemaCache schema);
}