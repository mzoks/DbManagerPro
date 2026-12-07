using DbManagerPro.Domain.Entities;

namespace DbManagerPro.Application.Interfaces;

/// <summary>
/// Defines template generation operations for standardized T-SQL DML queries (CRUD)
/// and DDL schema modification scripts (tables, columns, foreign keys, and indexes).
/// </summary>
public interface ISqlTemplateService
{
   // ==========================================
   // 1. DML & CRUD TEMPLATES
   // ==========================================

   /// <summary>
   /// Generates a parameterized or starter T-SQL CRUD script (<c>SELECT</c>, <c>INSERT</c>, <c>UPDATE</c>, or <c>DELETE</c>)
   /// based on the specified table's columns and primary key metadata.
   /// </summary>
   /// <param name="table">Target table metadata including schema, name, and column definitions.</param>
   /// <param name="queryType">Type of CRUD operation to generate (e.g., <c>SELECT</c>, <c>INSERT</c>, <c>UPDATE</c>, <c>DELETE</c>).</param>
   /// <returns>A formatted T-SQL template script for the requested operation.</returns>
   string GenerateCrudScript(TableInfo table, string queryType);

   // ==========================================
   // 2. DDL SCHEMA TEMPLATES
   // ==========================================

   /// <summary>
   /// Generates an <c>ALTER TABLE ... ADD</c> DDL script to append a new column to an existing table.
   /// </summary>
   /// <param name="schemaName">Database schema name (e.g., <c>dbo</c>).</param>
   /// <param name="tableName">Target table name.</param>
   /// <param name="columnName">Name of the new column to add.</param>
   /// <param name="dataType">SQL Server column data type definition (defaults to <c>NVARCHAR(MAX)</c>).</param>
   /// <returns>A T-SQL DDL script for adding the column.</returns>
   string GenerateAddColumnScript(string schemaName, string tableName, string columnName, string dataType = "NVARCHAR(MAX)");

   /// <summary>
   /// Generates a <c>CREATE TABLE</c> DDL script initialized with a primary key constraint.
   /// </summary>
   /// <param name="schemaName">Database schema name (e.g., <c>dbo</c>).</param>
   /// <param name="tableName">Name of the new table to create.</param>
   /// <param name="pkColumnName">Name of the primary key column.</param>
   /// <param name="pkDataType">SQL Server data type of the primary key column (e.g., <c>INT IDENTITY(1,1)</c> or <c>UNIQUEIDENTIFIER</c>).</param>
   /// <returns>A T-SQL DDL script for creating the table.</returns>
   string GenerateCreateTableScript(string schemaName, string tableName, string pkColumnName, string pkDataType);

   /// <summary>
   /// Generates an <c>ALTER TABLE ... ADD CONSTRAINT ... FOREIGN KEY</c> DDL script linking a child column to a parent table.
   /// </summary>
   /// <param name="schemaName">Schema name of the referencing (child) table.</param>
   /// <param name="tableName">Name of the referencing (child) table.</param>
   /// <param name="columnName">Foreign key column name in the child table.</param>
   /// <param name="targetSchema">Schema name of the referenced (parent) table.</param>
   /// <param name="targetTable">Name of the referenced (parent) table.</param>
   /// <param name="targetColumn">Referenced primary/unique key column name in the parent table.</param>
   /// <returns>A T-SQL DDL script for creating the foreign key constraint.</returns>
   string GenerateAddForeignKeyScript(string schemaName, string tableName, string columnName, string targetSchema, string targetTable, string targetColumn);

   /// <summary>
   /// Generates a <c>CREATE NONCLUSTERED INDEX</c> DDL script for the specified table column.
   /// </summary>
   /// <param name="schemaName">Database schema name (e.g., <c>dbo</c>).</param>
   /// <param name="tableName">Target table name.</param>
   /// <param name="columnName">Name of the column to index.</param>
   /// <returns>A T-SQL DDL script for creating the index.</returns>
   string GenerateCreateIndexScript(string schemaName, string tableName, string columnName);
}