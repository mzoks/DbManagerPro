using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using System.Text;

namespace DbManagerPro.Infrastructure.Services;

/// <summary>
/// Service responsible for generating standard T-SQL scripts and DML/DDL templates.
/// Used for automatically creating CRUD operations and modifying the database schema.
/// </summary>
public class SqlTemplateService : ISqlTemplateService
{
   // ==========================================
   // 1. DML METHODS (Data Manipulation Language)
   // ==========================================

   /// <summary>
   /// Generates a basic T-SQL template (SELECT, INSERT, UPDATE, DELETE) for the selected table.
   /// Fields are formatted with placeholders in SSMS style (e.g., <Name, Type>).
   /// </summary>
   /// <param name="table">Table metadata from the database schema.</param>
   /// <param name="queryType">Query type (SELECT, INSERT, UPDATE, DELETE).</param>
   /// <returns>Formatted T-SQL string ready for execution or display in the editor.</returns>
   public string GenerateCrudScript(TableInfo table, string queryType)
   {
      var columns = table.Columns;
      var sb = new StringBuilder();
      var fullTableName = table.FullName;

      switch (queryType.ToUpperInvariant())
      {
         case "SELECT":
            sb.AppendLine("SELECT TOP 50");
            for (int i = 0; i < columns.Count; i++)
            {
               sb.AppendLine($"    [{columns[i].Name}]{(i < columns.Count - 1 ? "," : "")}");
            }
            sb.AppendLine($"FROM {fullTableName};");
            break;

         case "INSERT":
            // INSERT must not contain IDENTITY columns (auto-incrementing)
            var insertCols = columns.Where(c => !c.IsIdentity).ToList();

            sb.AppendLine($"INSERT INTO {fullTableName} (");
            for (int i = 0; i < insertCols.Count; i++)
            {
               sb.AppendLine($"    [{insertCols[i].Name}]{(i < insertCols.Count - 1 ? "," : "")}");
            }

            sb.AppendLine(") VALUES (");
            for (int i = 0; i < insertCols.Count; i++)
            {
               sb.AppendLine($"    <{insertCols[i].Name}, {insertCols[i].DataType}>{(i < insertCols.Count - 1 ? "," : "")}");
            }
            sb.AppendLine(");");
            break;

         case "UPDATE":
            var updateCols = columns.Where(c => !c.IsPrimaryKey && !c.IsIdentity).ToList();
            var pkCols = columns.Where(c => c.IsPrimaryKey).ToList();

            sb.AppendLine($"UPDATE {fullTableName} SET");
            for (int i = 0; i < updateCols.Count; i++)
            {
               sb.AppendLine($"    [{updateCols[i].Name}] = <{updateCols[i].Name}, {updateCols[i].DataType}>{(i < updateCols.Count - 1 ? "," : "")}");
            }

            if (pkCols.Any())
            {
               sb.AppendLine("WHERE");
               for (int i = 0; i < pkCols.Count; i++)
               {
                  sb.AppendLine($"    [{pkCols[i].Name}] = <{pkCols[i].Name}, {pkCols[i].DataType}>{(i < pkCols.Count - 1 ? " AND" : "")}");
               }
            }
            else
            {
               // Protection against accidental UPDATE of the entire table
               sb.AppendLine("WHERE <Search Conditions>; -- WARNING: Table does not have a defined Primary Key!");
            }
            break;

         case "DELETE":
            var pkColsDel = columns.Where(c => c.IsPrimaryKey).ToList();

            sb.AppendLine($"DELETE FROM {fullTableName}");
            if (pkColsDel.Any())
            {
               sb.AppendLine("WHERE");
               for (int i = 0; i < pkColsDel.Count; i++)
               {
                  sb.AppendLine($"    [{pkColsDel[i].Name}] = <{pkColsDel[i].Name}, {pkColsDel[i].DataType}>{(i < pkColsDel.Count - 1 ? " AND" : "")}");
               }
            }
            else
            {
               // Protection against accidental deletion of the entire table
               sb.AppendLine("WHERE <Search Conditions>; -- WARNING: Table does not have a defined Primary Key!");
            }
            break;
      }

      return sb.ToString();
   }


   // ==========================================
   // 2. DDL METHODS (Data Definition Language)
   // ==========================================

   /// <summary>
   /// Generates a T-SQL script for adding a new column to an existing table.
   /// </summary>
   public string GenerateAddColumnScript(string schemaName, string tableName, string columnName, string dataType = "NVARCHAR(MAX)")
   {
      return $"ALTER TABLE [{schemaName}].[{tableName}] ADD [{columnName}] {dataType} NULL;";
   }

   /// <summary>
   /// Generates a T-SQL script for creating a new table, with smart detection of IDENTITY or NEWID() functions for the primary key.
   /// </summary>
   public string GenerateCreateTableScript(string schemaName, string tableName, string pkColumnName, string pkDataType)
   {
      var sb = new StringBuilder();
      sb.AppendLine($"CREATE TABLE [{schemaName}].[{tableName}] (");

      // Smart assignment of specific primary key properties based on data type
      string dataTypeUpper = pkDataType.ToUpperInvariant();
      if (dataTypeUpper.Contains("INT"))
      {
         sb.AppendLine($"    [{pkColumnName}] {pkDataType} IDENTITY(1,1) NOT NULL PRIMARY KEY,");
      }
      else if (dataTypeUpper.Contains("UNIQUEIDENTIFIER"))
      {
         sb.AppendLine($"    [{pkColumnName}] {pkDataType} NOT NULL PRIMARY KEY DEFAULT NEWID(),");
      }
      else
      {
         sb.AppendLine($"    [{pkColumnName}] {pkDataType} NOT NULL PRIMARY KEY,");
      }

      // Default column so the table isn't completely empty (an ID alone often makes no sense to the client)
      sb.AppendLine("    [Name] NVARCHAR(100) NULL");
      sb.AppendLine(");");

      return sb.ToString();
   }

   /// <summary>
   /// Generates a T-SQL script for adding a foreign key with standardized naming.
   /// </summary>
   public string GenerateAddForeignKeyScript(string schemaName, string tableName, string columnName, string targetSchema, string targetTable, string targetColumn)
   {
      string fkName = $"FK_{tableName}_{targetTable}_{columnName}";
      return $"ALTER TABLE [{schemaName}].[{tableName}] ADD CONSTRAINT [{fkName}] FOREIGN KEY ([{columnName}]) REFERENCES [{targetSchema}].[{targetTable}]([{targetColumn}]);";
   }

   /// <summary>
   /// Generates a T-SQL script for creating a Non-Clustered index on the specified column (ideal for Foreign Key columns to speed up JOINs).
   /// </summary>
   public string GenerateCreateIndexScript(string schemaName, string tableName, string columnName)
   {
      string indexName = $"IX_{tableName}_{columnName}";
      return $"CREATE NONCLUSTERED INDEX [{indexName}] ON [{schemaName}].[{tableName}] ([{columnName}]);";
   }
}