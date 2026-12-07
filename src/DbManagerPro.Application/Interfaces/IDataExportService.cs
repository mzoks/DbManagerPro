using System.Collections.Generic;
using DbManagerPro.Domain.Entities;

namespace DbManagerPro.Application.Interfaces;

/// <summary>
/// Defines serialization operations for exporting query result sets into text-based formats
/// such as CSV and JSON.
/// </summary>
public interface IDataExportService
{
   // ==========================================
   // 1. EXPORT SERIALIZATION METHODS
   // ==========================================

   /// <summary>
   /// Generates a comma-separated values (CSV) string from the specified query result rows and column metadata.
   /// </summary>
   /// <param name="rows">Collection of dynamic result row records to export.</param>
   /// <param name="columns">Ordered metadata defining the columns and headers to include in the CSV output.</param>
   /// <returns>A formatted CSV string representing the exported data.</returns>
   string GenerateCsv(IEnumerable<dynamic> rows, IEnumerable<ResultColumnMetadata> columns);

   /// <summary>
   /// Serializes the specified query result rows into a formatted JSON string.
   /// </summary>
   /// <param name="rows">Collection of dynamic result row records to export.</param>
   /// <returns>A JSON-formatted string representing the exported data.</returns>
   string GenerateJson(IEnumerable<dynamic> rows);
}