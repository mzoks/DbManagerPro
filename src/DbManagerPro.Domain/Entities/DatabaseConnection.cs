using System;
using DbManagerPro.Domain.Enums;

namespace DbManagerPro.Domain.Entities;

/// <summary>
/// Domain entity representing a saved database connection configuration.
/// </summary>
public class DatabaseConnection
{
   // ==========================================
   // 1. CONNECTION IDENTIFICATION
   // ==========================================

   /// <summary>
   /// Unique connection identifier (used as the persistence key).
   /// </summary>
   public Guid Id { get; set; } = Guid.NewGuid();

   /// <summary>
   /// User-defined, friendly connection name (e.g., "Main Finance", "ERP Backup").
   /// </summary>
   public string Name { get; set; } = string.Empty;

   // ==========================================
   // 2. TECHNICAL DETAILS
   // ==========================================

   /// <summary>
   /// Actual connection string used to connect to the database.
   /// </summary>
   public string ConnectionString { get; set; } = string.Empty;

   /// <summary>
   /// Environment to which the database belongs (e.g., Development, Testing, Production).
   /// Useful for UI indicators (colors, warnings) to prevent accidental changes in production.
   /// </summary>
   public DatabaseEnvironment Environment { get; set; }

   /// <summary>
   /// Database provider type (defaults to "MSSQL").
   /// Leaves room for future expansion to PostgreSQL, MySQL, or Oracle.
   /// </summary>
   public string Provider { get; set; } = "MSSQL";
}