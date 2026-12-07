using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace DbManagerPro.Infrastructure.Services.Refactoring;

// =========================================================================
// PASS 1: COLLECTING TABLES AND ALIASES (Pass 1)
// =========================================================================

/// <summary>
/// A visitor that collects a list of tables and their aliases from an SQL query.
/// This is a "lightweight" version that does not rely on the database schema, but only analyzes the parsed AST.
/// </summary>
public class TableCollectorVisitor : TSqlFragmentVisitor
{
   /// <summary>
   /// Dictionary of discovered tables. 
   /// Key is Table Name, Value is Alias (or null if there is no alias).
   /// </summary>
   public Dictionary<string, string?> TableAliases { get; } = new(StringComparer.OrdinalIgnoreCase);

   public override void ExplicitVisit(NamedTableReference node)
   {
      string tableName = node.SchemaObject.BaseIdentifier.Value;
      string? alias = node.Alias?.Value; // Will be null if the table has no explicitly defined alias

      // Warning: If the same table exists multiple times with different aliases (Self-Join), 
      // this logic retains only the last alias.
      TableAliases[tableName] = alias;

      base.ExplicitVisit(node);
   }
}

// =========================================================================
// PASS 2: PREFIX CORRECTION (Pass 2)
// =========================================================================

/// <summary>
/// A visitor that modifies column prefixes based on collected tables and aliases from the first pass.
/// </summary>
public class ColumnPrefixVisitor : TSqlFragmentVisitor
{
   private readonly Dictionary<string, string?> _tableAliases;

   public ColumnPrefixVisitor(Dictionary<string, string?> tableAliases)
   {
      _tableAliases = tableAliases;
   }

   public override void ExplicitVisit(ColumnReferenceExpression node)
   {
      // If the column has defined parts (e.g., [Table].[Field] or just [Field])
      if (node.MultiPartIdentifier != null && node.MultiPartIdentifier.Identifiers.Count > 0)
      {
         var parts = node.MultiPartIdentifier.Identifiers;
         string? prefixToApply = null;
         bool isInsertOperation = false;

         // ---------------------------------------------------------
         // CASE A: Query is against ONLY ONE table
         // (We can be 100% sure what to do because there is no ambiguity)
         // ---------------------------------------------------------
         if (_tableAliases.Count == 1)
         {
            var singleTable = _tableAliases.First();

            // Priority: Use alias if it exists, otherwise use table name.
            string correctPrefix = !string.IsNullOrEmpty(singleTable.Value)
                ? singleTable.Value
                : singleTable.Key;

            // 1. If the column lacks a prefix (just 'Field') - ADD IT
            if (parts.Count == 1)
            {
               prefixToApply = correctPrefix;
               isInsertOperation = true;
            }
            // 2. If the column has a prefix (e.g., 'a.Field'), but it doesn't match the correct one - FIX IT
            // (This covers the scenario where a user deletes alias 'a', so the prefix must become the table name)
            else if (parts.Count == 2 && !string.Equals(parts[0].Value, correctPrefix, StringComparison.OrdinalIgnoreCase))
            {
               prefixToApply = correctPrefix;
            }
         }
         // ---------------------------------------------------------
         // CASE B: Query has MULTIPLE tables (JOIN operations)
         // ---------------------------------------------------------
         else if (parts.Count == 2)
         {
            string currentPrefix = parts[0].Value;

            // If the user wrote the full table name (Companies.Name), and the table has an alias (c)
            if (_tableAliases.TryGetValue(currentPrefix, out string? alias) && !string.IsNullOrEmpty(alias))
            {
               prefixToApply = alias; // Change 'Companies' to 'c'
            }
         }

         // ====================================================================
         // MAGIC: Fixing the known "ScriptDom Token Bug"
         // Instead of parts[0].Value = prefix; -> we create a new object
         // ====================================================================
         if (prefixToApply != null)
         {
            var newMultiPart = new MultiPartIdentifier();

            if (isInsertOperation)
            {
               // Insert the new prefix, then append just the column name from the old one
               newMultiPart.Identifiers.Add(new Identifier { Value = prefixToApply });
               foreach (var part in parts)
               {
                  newMultiPart.Identifiers.Add(part);
               }
            }
            else
            {
               // Copy the old identifier, but replace the one at the prefix position
               for (int i = 0; i < parts.Count; i++)
               {
                  if (i == parts.Count - 2)
                     newMultiPart.Identifiers.Add(new Identifier { Value = prefixToApply });
                  else
                     newMultiPart.Identifiers.Add(parts[i]);
               }
            }

            node.MultiPartIdentifier = newMultiPart;
         }
      }

      base.ExplicitVisit(node);
   }
}