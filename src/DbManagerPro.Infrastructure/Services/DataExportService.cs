using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using System.Text;
using System.Text.Json;

namespace DbManagerPro.Infrastructure.Services;

/// <summary>
/// Service responsible for transforming and exporting database data into various formats (CSV, JSON).
/// </summary>
public class DataExportService : IDataExportService
{
   // ==========================================
   // 1. CSV EXPORT
   // ==========================================

   /// <summary>
   /// Generates a CSV string based on dynamic rows and column definitions.
   /// </summary>
   public string GenerateCsv(IEnumerable<dynamic> rows, IEnumerable<ResultColumnMetadata> columns)
   {
      if (rows == null || !rows.Any() || columns == null)
         return string.Empty;

      var sb = new StringBuilder();

      // 1. Write headers (column names wrapped in quotes)
      sb.AppendLine(string.Join(",", columns.Select(c => $"\"{c.ColumnName}\"")));

      // 2. Write data rows
      foreach (var row in rows)
      {
         var rowDict = (IDictionary<string, object>)row;

         var values = columns.Select(col =>
         {
            // Extract value with null-check
            var val = rowDict.ContainsKey(col.ColumnName) && rowDict[col.ColumnName] != null
                      ? rowDict[col.ColumnName].ToString()
                      : "";

            // Escape quotes according to CSV standard (replace " with "")
            return $"\"{val?.Replace("\"", "\"\"")}\"";
         });

         sb.AppendLine(string.Join(",", values));
      }

      return sb.ToString();
   }


   // ==========================================
   // 2. JSON EXPORT
   // ==========================================

   /// <summary>
   /// Generates a nicely formatted (indented) JSON string based on a collection of dynamic rows.
   /// </summary>
   public string GenerateJson(IEnumerable<dynamic> rows)
   {
      if (rows == null || !rows.Any())
         return string.Empty;

      var options = new JsonSerializerOptions
      {
         WriteIndented = true
      };

      return JsonSerializer.Serialize(rows, options);
   }
}