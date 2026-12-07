using Dapper;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Enums;
using DbManagerPro.Domain.Exceptions;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Diagnostics;

namespace DbManagerPro.Infrastructure.Providers;

/// <summary>
/// Service for interacting with Microsoft SQL Server databases.
/// Responsible for testing connections, loading schemas, and executing user queries.
/// </summary>
public class SqlServerExplorer : IDbExplorerService
{
   // ==========================================
   // 1. CONNECTION AND BASIC DATA
   // ==========================================

   public async Task<bool> TestConnectionAsync(string connectionString)
   {
      try
      {
         using var connection = new SqlConnection(connectionString);
         await connection.OpenAsync();
         return true;
      }
      catch (Exception ex)
      {
         Console.WriteLine($"Connection failed: {ex.Message}");
         return false;
      }
   }

   public async Task<IEnumerable<string>> GetDatabaseNamesAsync(string connectionString)
   {
      using var connection = new SqlConnection(connectionString);
      string sql = "SELECT name FROM sys.databases WHERE state = 0 ORDER BY name";
      return await connection.QueryAsync<string>(sql);
   }


   // ==========================================
   // 2. QUERY EXECUTION (DML / DDL)
   // ==========================================

   public async Task<QueryExecutionResult> ExecuteUserQueryAsync(string connectionString, string sqlQuery, int maxRows = 1000)
   {
      var result = new QueryExecutionResult();
      var stopwatch = Stopwatch.StartNew();

      try
      {
         await using var connection = new SqlConnection(connectionString);
         await connection.OpenAsync();

         await using var command = new SqlCommand(sqlQuery, connection);
         command.CommandTimeout = 0; // INFINITE TIMEOUT FOR LONG RUNNING QUERIES

         using var reader = await command.ExecuteReaderAsync(CommandBehavior.KeyInfo);
         var columnSchema = await reader.GetColumnSchemaAsync();

         // Load column metadata
         for (int i = 0; i < columnSchema.Count; i++)
         {
            var dbCol = columnSchema[i];
            var metadata = new ResultColumnMetadata
            {
               ColumnName = dbCol.ColumnName ?? "Unknown",
               DataType = dbCol.DataType ?? typeof(object),
               BaseTableName = dbCol.BaseTableName ?? "",
               BaseSchemaName = dbCol.BaseSchemaName ?? "",
               BaseColumnName = dbCol.BaseColumnName ?? "",
               IsHidden = dbCol.IsHidden ?? false
            };
            result.Columns.Add(metadata);
         }

         // Load data with safety limit (Memory Protection)
         int rowCount = 0;
         while (await reader.ReadAsync())
         {
            if (rowCount >= maxRows)
            {
               // Throw custom exception. Catch block will handle it and preserve already loaded rows.
               throw new AppException(ErrorCode.RowLimitMemoryProtection, maxRows);
            }

            var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < reader.FieldCount; i++)
            {
               var colName = result.Columns[i].ColumnName;
               var val = reader.IsDBNull(i) ? null : reader.GetValue(i);

               // Ensure unique column names (if the user does SELECT a, a FROM...)
               if (row.ContainsKey(colName))
               {
                  colName = $"{colName}_{i}";
                  result.Columns[i].ColumnName = colName;
               }

               row.Add(colName, val);
            }

            result.Rows.Add(row);
            rowCount++;
         }
      }
      catch (AppException ex)
      {
         // Set error message to the exact Enum string name (e.g., "RowLimitMemoryProtection")
         result.ErrorMessage = ex.Code.ToString();
      }
      catch (Exception ex)
      {
         // Real SQL Server error messages (e.g., "Invalid object name 'X'")
         result.ErrorMessage = ex.Message;
      }
      finally
      {
         stopwatch.Stop();
         result.ExecutionTime = stopwatch.Elapsed;
      }

      return result;
   }

   public async Task<int> ExecuteNonQueryAsync(string connectionString, string sqlQuery, object? parameters = null)
   {
      using var connection = new SqlConnection(connectionString);
      return await connection.ExecuteAsync(sqlQuery, parameters);
   }

   public async Task<string> CheckQuerySyntaxAsync(string connectionString, string sqlQuery)
   {
      if (string.IsNullOrWhiteSpace(sqlQuery))
      {
         return ErrorCode.QueryIsEmpty.ToString();
      }

      try
      {
         using var connection = new SqlConnection(connectionString);
         string queryToRun = $"SET PARSEONLY ON;\n{sqlQuery}";
         await connection.ExecuteAsync(queryToRun);
         return string.Empty; // Empty string means no error
      }
      catch (SqlException ex)
      {
         return ex.Message;
      }
      catch (Exception ex)
      {
         return ex.Message;
      }
   }


   // ==========================================
   // 3. DATABASE SCHEMA LOADING (METADATA)
   // ==========================================

   public async Task<DatabaseSchemaCache> GetFullSchemaAsync(string connectionString)
   {
      using var connection = new SqlConnection(connectionString);
      var builder = new SqlConnectionStringBuilder(connectionString);
      var schemaCache = new DatabaseSchemaCache { DatabaseName = builder.InitialCatalog ?? "Unknown" };

      // 'is_ms_shipped = 0' ensures hiding internal SQL Server objects (e.g., sysdiagrams)
      string sql = @"
            -- 1. LOAD TABLES
            SELECT s.name AS [Schema], t.name AS [Name]
            FROM sys.tables t
            INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
            WHERE t.is_ms_shipped = 0;

            -- 2. LOAD COLUMNS WITH ALL METADATA
            SELECT 
                s.name AS [Schema], 
                tbl.name AS [TableName],
                c.name AS [Name], 
                typ.name AS [DataType], 
                c.is_nullable AS [IsNullable],
                c.is_identity AS [IsIdentity],
                c.is_computed AS [IsComputed],
                c.max_length AS [MaxLength],
                c.precision AS [Precision],
                c.scale AS [Scale],
                OBJECT_DEFINITION(c.default_object_id) AS [DefaultValue],
                CAST(ISNULL((
                    SELECT TOP 1 1 
                    FROM sys.index_columns ic 
                    INNER JOIN sys.indexes i ON i.object_id = ic.object_id AND i.index_id = ic.index_id 
                    WHERE i.is_primary_key = 1 AND ic.object_id = c.object_id AND ic.column_id = c.column_id
                ), 0) AS BIT) AS [IsPrimaryKey]
            FROM sys.columns c
            INNER JOIN sys.types typ ON c.user_type_id = typ.user_type_id
            INNER JOIN sys.tables tbl ON tbl.object_id = c.object_id
            INNER JOIN sys.schemas s ON s.schema_id = tbl.schema_id
            WHERE tbl.is_ms_shipped = 0;

            -- 3. LOAD FOREIGN KEYS
            SELECT 
                fk.name AS [Name],
                s_parent.name AS [ParentSchema],
                t_parent.name AS [ParentTable],
                c_parent.name AS [ParentColumn],
                s_ref.name AS [ReferencedSchema],
                t_ref.name AS [ReferencedTable],
                c_ref.name AS [ReferencedColumn]
            FROM sys.foreign_keys fk
            INNER JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id
            INNER JOIN sys.tables t_parent ON fkc.parent_object_id = t_parent.object_id
            INNER JOIN sys.schemas s_parent ON t_parent.schema_id = s_parent.schema_id
            INNER JOIN sys.columns c_parent ON fkc.parent_object_id = c_parent.object_id AND fkc.parent_column_id = c_parent.column_id
            INNER JOIN sys.tables t_ref ON fkc.referenced_object_id = t_ref.object_id
            INNER JOIN sys.schemas s_ref ON t_ref.schema_id = s_ref.schema_id
            INNER JOIN sys.columns c_ref ON fkc.referenced_object_id = c_ref.object_id AND fkc.referenced_column_id = c_ref.column_id
            WHERE t_parent.is_ms_shipped = 0;

            -- 4. LOAD INDEXES
            SELECT 
                s.name AS [Schema],
                t.name AS [TableName],
                i.name AS [IndexName],
                i.type_desc AS [TypeDesc],
                i.is_unique AS [IsUnique],
                c.name AS [ColumnName]
            FROM sys.indexes i
            INNER JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
            INNER JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
            INNER JOIN sys.tables t ON i.object_id = t.object_id
            INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
            WHERE i.type > 0 AND i.is_primary_key = 0 AND t.is_ms_shipped = 0;

            -- 5. LOAD VIEWS
            SELECT s.name AS [Schema], v.name AS [Name]
            FROM sys.views v
            INNER JOIN sys.schemas s ON v.schema_id = s.schema_id
            WHERE v.is_ms_shipped = 0;

            -- 6. LOAD PROGRAMMABILITY (Procedures and Functions)
            SELECT s.name AS [Schema], o.name AS [Name], 
                   CASE WHEN o.type IN ('P', 'PC') THEN 'PROCEDURE' ELSE 'FUNCTION' END AS [RoutineType]
            FROM sys.objects o
            INNER JOIN sys.schemas s ON o.schema_id = s.schema_id
            WHERE o.type IN ('P', 'PC', 'FN', 'IF', 'TF') AND o.is_ms_shipped = 0;
        ";

      // Using Dapper's multiple reader for network efficiency
      using var multi = await connection.QueryMultipleAsync(sql);

      var allTables = (await multi.ReadAsync<TableInfo>()).ToList();
      var allColumns = (await multi.ReadAsync<ColumnInfo>()).ToList();
      var allForeignKeys = (await multi.ReadAsync<ForeignKeyInfo>()).ToList();
      var allIndexes = (await multi.ReadAsync<IndexInfo>()).ToList();

      schemaCache.Views = (await multi.ReadAsync<ViewInfo>()).ToList();
      schemaCache.Routines = (await multi.ReadAsync<RoutineInfo>()).ToList();

      // Merging read relations and columns into parent table objects
      foreach (var table in allTables)
      {
         table.Columns = allColumns
             .Where(c => c.Schema == table.Schema && c.TableName == table.Name)
             .OrderBy(c => c.IsPrimaryKey ? 0 : 1)
             .ThenBy(c => c.Name)
             .ToList();

         table.ForeignKeys = allForeignKeys
             .Where(fk => fk.ParentSchema == table.Schema && fk.ParentTable == table.Name)
             .ToList();

         table.Indexes = allIndexes
             .Where(idx => idx.Schema == table.Schema && idx.TableName == table.Name)
             .ToList();

         // Identifying foreign keys within columns for better UI icon display
         foreach (var col in table.Columns)
         {
            col.IsForeignKey = table.ForeignKeys.Any(fk => fk.ParentColumn == col.Name);
         }
      }

      schemaCache.Tables = allTables.OrderBy(t => t.Schema).ThenBy(t => t.Name).ToList();

      return schemaCache;
   }
}