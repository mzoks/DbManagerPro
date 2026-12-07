using DbManagerPro.Domain.Entities;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace DbManagerPro.Infrastructure.Services.Refactoring;

// =========================================================================
// PASS 1: ANALYSIS AND METADATA COLLECTION (Pass 1)
// =========================================================================

/// <summary>
/// A visitor that traverses the SQL AST in the first pass.
/// Its goal is to catalog all tables, their aliases, and columns exported by Derived Tables,
/// relying on the actual database schema.
/// </summary>
public class SchemaAwareTableCollectorVisitor : TSqlFragmentVisitor
{
   private readonly DatabaseSchemaCache _schema;

   /// <summary>
   /// Dictionary storing the mapping of valid prefixes to physical table names (or a 'DerivedTable' indicator).
   /// Key = Alias (or table name if no alias), Value = Table name.
   /// </summary>
   public Dictionary<string, string> ValidAliases { get; } = new(StringComparer.OrdinalIgnoreCase);

   /// <summary>
   /// Dictionary mapping a column name to its single correct prefix (Table/Alias).
   /// If the column is found in multiple tables, the value is set to null (ambiguous).
   /// </summary>
   public Dictionary<string, string?> ColumnToPrefixMap { get; } = new(StringComparer.OrdinalIgnoreCase);

   /// <summary>
   /// Dictionary of columns explicitly returned from Derived Tables.
   /// Key = Column name, Value = Derived table alias.
   /// </summary>
   public Dictionary<string, string> DerivedTableColumns { get; } = new(StringComparer.OrdinalIgnoreCase);


   public SchemaAwareTableCollectorVisitor(DatabaseSchemaCache schema)
   {
      _schema = schema;
   }

   /// <summary>
   /// Visits standard table references (e.g., FROM dbo.Employees AS e).
   /// </summary>
   public override void ExplicitVisit(NamedTableReference node)
   {
      string tableName = node.SchemaObject.BaseIdentifier.Value;
      string? alias = node.Alias?.Value;
      string correctPrefix = string.IsNullOrEmpty(alias) ? tableName : alias;

      ValidAliases[correctPrefix] = tableName;

      if (_schema != null)
      {
         var tableDef = _schema.Tables.FirstOrDefault(t => string.Equals(t.Name, tableName, StringComparison.OrdinalIgnoreCase));

         if (tableDef != null)
         {
            foreach (var col in tableDef.Columns)
            {
               // If we have already found this column in another table, mark it as ambiguous (null)
               if (ColumnToPrefixMap.ContainsKey(col.Name))
               {
                  ColumnToPrefixMap[col.Name] = null;
               }
               else
               {
                  ColumnToPrefixMap[col.Name] = correctPrefix;
               }
            }
         }
      }

      base.ExplicitVisit(node);
   }

   /// <summary>
   /// Visits subqueries in the FROM clause (e.g., FROM (SELECT Id FROM Directory) AS Subquery).
   /// </summary>
   public override void ExplicitVisit(QueryDerivedTable node)
   {
      base.ExplicitVisit(node);

      if (node.Alias != null)
      {
         string alias = node.Alias.Value;
         ValidAliases[alias] = "DerivedTable";

         if (node.QueryExpression is QuerySpecification querySpec)
         {
            foreach (var element in querySpec.SelectElements)
            {
               if (element is SelectScalarExpression scalar)
               {
                  string? colName = scalar.ColumnName?.Value;

                  // If the column lacks an explicit alias, extract its name from the reference itself
                  if (colName == null && scalar.Expression is ColumnReferenceExpression colRef)
                  {
                     colName = colRef.MultiPartIdentifier.Identifiers.Last().Value;
                  }

                  if (!string.IsNullOrEmpty(colName))
                  {
                     DerivedTableColumns[colName] = alias;
                  }
               }
            }
         }
      }
   }
}

// =========================================================================
// PASS 2: PREFIX CORRECTION (Pass 2)
// =========================================================================

/// <summary>
/// A visitor that fixes or adds missing column prefixes in the second pass.
/// It relies on data collected in the first pass and pays attention to subquery depth (Scope).
/// </summary>
public class SchemaAwareColumnPrefixVisitor : TSqlFragmentVisitor
{
   private readonly SchemaAwareTableCollectorVisitor _collector;
   private int _derivedTableDepth = 0;

   /// <summary>
   /// Keeps a history of corrected ("learned") aliases for specific incorrect prefixes.
   /// </summary>
   public Dictionary<string, string> LearnedAliases { get; }

   public SchemaAwareColumnPrefixVisitor(SchemaAwareTableCollectorVisitor collector, Dictionary<string, string>? learnedAliases = null)
   {
      _collector = collector;
      LearnedAliases = learnedAliases ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
   }

   /// <summary>
   /// Subquery depth tracking. This prevents applying main query prefixes
   /// incorrectly to columns deeply nested inside subqueries.
   /// </summary>
   public override void ExplicitVisit(QueryDerivedTable node)
   {
      _derivedTableDepth++;
      base.ExplicitVisit(node);
      _derivedTableDepth--;
   }

   /// <summary>
   /// Analyzes each column in the query and applies the correct prefix if it is missing or incorrect.
   /// </summary>
   public override void ExplicitVisit(ColumnReferenceExpression node)
   {
      if (node.MultiPartIdentifier != null && node.MultiPartIdentifier.Identifiers.Count > 0)
      {
         var parts = node.MultiPartIdentifier.Identifiers;
         string columnName = parts.Last().Value;

         string? currentPrefix = parts.Count > 1 ? parts[parts.Count - 2].Value : null;

         bool hasNoPrefix = currentPrefix == null;
         bool hasInvalidPrefix = currentPrefix != null && !_collector.ValidAliases.ContainsKey(currentPrefix);

         if (hasNoPrefix || hasInvalidPrefix)
         {
            string? prefixToApply = null;

            // Decision hierarchy (Priorities for finding the correct alias)
            if (hasInvalidPrefix && LearnedAliases.TryGetValue(currentPrefix!, out string? knownLearned))
            {
               prefixToApply = knownLearned;
            }
            else if (_derivedTableDepth == 0 && _collector.DerivedTableColumns.TryGetValue(columnName, out string? derivedPrefix))
            {
               prefixToApply = derivedPrefix;
               if (hasInvalidPrefix) LearnedAliases[currentPrefix!] = derivedPrefix;
            }
            else if (_collector.ColumnToPrefixMap.TryGetValue(columnName, out string? correctPrefix) && correctPrefix != null)
            {
               prefixToApply = correctPrefix;
               if (hasInvalidPrefix) LearnedAliases[currentPrefix!] = correctPrefix;
            }
            else if (hasInvalidPrefix && LearnedAliases.TryGetValue(currentPrefix!, out string? learnedFallback))
            {
               prefixToApply = learnedFallback;
            }

            // ====================================================================
            // MAGIC: Fixing the known "ScriptDom Token Bug"
            //
            // If we only modify the Value of an existing Identifier, ScriptDom 
            // generates corrupted SQL that "swallows" adjacent operators (+, -, ISNULL).
            // The solution is to create a completely new MultiPartIdentifier instance.
            // ====================================================================
            if (prefixToApply != null)
            {
               var newMultiPart = new MultiPartIdentifier();

               if (hasNoPrefix)
               {
                  // Add the prefix at the beginning, followed by the column itself
                  newMultiPart.Identifiers.Add(new Identifier { Value = prefixToApply });
                  foreach (var part in parts)
                  {
                     newMultiPart.Identifiers.Add(part);
                  }
               }
               else if (hasInvalidPrefix)
               {
                  // Replace only the second-to-last part (the obsolete prefix) with the new one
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
      }

      base.ExplicitVisit(node);
   }
}