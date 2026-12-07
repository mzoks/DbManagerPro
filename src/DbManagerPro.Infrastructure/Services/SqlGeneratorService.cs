using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Entities.QueryBuilder;
using DbManagerPro.Domain.Enums;
using Microsoft.SqlServer.TransactSql.ScriptDom;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DbManagerPro.Infrastructure.Services;

/// <summary>
/// Central service for generating and formatting SQL scripts.
/// Converts QueryDefinition (AST) into readable SQL code and provides
/// advanced formatting via the ScriptDom library, respecting user preferences.
/// </summary>
public class SqlGeneratorService : ISqlGeneratorService
{
   private readonly IUserPreferencesService _preferencesService;

   public bool AlwaysUseBrackets { get; set; } = false;

   public SqlGeneratorService(IUserPreferencesService preferencesService)
   {
      _preferencesService = preferencesService;
   }


   // =========================================================================
   // 1. MAIN ENTRY POINT
   // =========================================================================

   public string GenerateSql(QueryDefinition query)
   {
      return query.Type switch
      {
         QueryType.Select => GenerateSelect(query),
         QueryType.Insert => GenerateInsert(query),
         QueryType.Update => GenerateUpdate(query),
         QueryType.Delete => GenerateDelete(query),
         _ => throw new NotSupportedException($"Query type {query.Type} is not supported yet.")
      };
   }

   // =========================================================================
   // 2. GENERATING SELECT QUERY (AST -> Raw SQL)
   // =========================================================================

   private string GenerateSelect(QueryDefinition query)
   {
      if (query == null) return string.Empty;

      var sb = new StringBuilder();

      // ------------------------------------
      // 1. SELECT clause
      // ------------------------------------
      sb.Append("SELECT ");

      if (query.IsDistinct)
      {
         sb.Append("DISTINCT ");
      }

      if (query.TopRows.HasValue)
      {
         sb.Append($"TOP {query.TopRows} ");
         if (query.TopPercent)
         {
            sb.Append("PERCENT ");
         }
      }

      var visibleColumns = query.SelectColumns.Where(c => c.IsVisible).ToList();

      // SMART CLEANUP: If we have explicitly selected columns and an asterisk (*) remains, 
      // automatically remove the asterisk to prevent duplicate output!
      if (visibleColumns.Count > 1 && visibleColumns.Any(c => c.ColumnName == "*"))
      {
         visibleColumns.RemoveAll(c => c.ColumnName == "*");
      }

      if (!visibleColumns.Any())
      {
         sb.AppendLine("*");
      }
      else
      {
         sb.AppendLine();
         for (int i = 0; i < visibleColumns.Count; i++)
         {
            var col = visibleColumns[i];
            sb.Append($"    {FormatColumnNode(query, col)}");

            if (i < visibleColumns.Count - 1)
               sb.AppendLine(",");
            else
               sb.AppendLine();
         }
      }

      // ------------------------------------
      // 2. FROM clause
      // ------------------------------------
      if (!string.IsNullOrEmpty(query.MainAlias) && query.Subqueries != null && query.Subqueries.ContainsKey(query.MainAlias))
      {
         sb.AppendLine("FROM (");
         string innerSql = GenerateSelect(query.Subqueries[query.MainAlias]).TrimEnd(';');
         sb.AppendLine(innerSql);
         sb.AppendLine($") AS {Escape(query.MainAlias)}");
      }
      else if (!string.IsNullOrEmpty(query.MainTable))
      {
         string mainTableRef = $"{Escape(query.MainSchema)}.{Escape(query.MainTable)}";
         if (!string.IsNullOrEmpty(query.MainAlias))
            mainTableRef += $" AS {Escape(query.MainAlias)}";

         sb.AppendLine($"FROM {mainTableRef}");
      }

      // ------------------------------------
      // 3. JOIN clauses
      // ------------------------------------
      foreach (var join in query.Joins)
      {
         string joinKeyword = join.JoinType switch
         {
            JoinType.Inner => "INNER JOIN",
            JoinType.Left => "LEFT OUTER JOIN",
            JoinType.Right => "RIGHT OUTER JOIN",
            JoinType.Full => "FULL OUTER JOIN",
            JoinType.Cross => "CROSS JOIN",
            _ => "INNER JOIN"
         };

         string onCondition = join.IsCustomJoin
                               ? join.CustomJoinSql
                               : $"{FormatBasicColumn(query, join.LeftColumn.TableName, join.LeftColumn.ColumnName)} = {FormatBasicColumn(query, join.RightColumn.TableName, join.RightColumn.ColumnName)}";

         if (join.IsSubquery && !string.IsNullOrEmpty(join.TargetAlias) && query.Subqueries != null && query.Subqueries.ContainsKey(join.TargetAlias))
         {
            sb.AppendLine($"{joinKeyword} (");
            string innerJoinSql = GenerateSelect(query.Subqueries[join.TargetAlias]).TrimEnd(';');
            sb.AppendLine(innerJoinSql);
            sb.AppendLine($") AS {Escape(join.TargetAlias)}");

            if (join.JoinType != JoinType.Cross)
               sb.AppendLine($" ON {onCondition}");
         }
         else
         {
            string targetTableRef = $"{Escape(join.TargetSchema)}.{Escape(join.TargetTable)}";
            if (!string.IsNullOrEmpty(join.TargetAlias))
               targetTableRef += $" AS {Escape(join.TargetAlias)}";

            if (join.JoinType == JoinType.Cross)
            {
               sb.AppendLine($"{joinKeyword} {targetTableRef}");
            }
            else
            {
               sb.AppendLine($"{joinKeyword} {targetTableRef} ON {onCondition}");
            }
         }
      }

      // ------------------------------------
      // 4. WHERE clause 
      // ------------------------------------
      if (query.WhereConditions != null && query.WhereConditions.Any())
      {
         sb.AppendLine("WHERE");
         GenerateConditions(query, sb, query.WhereConditions, 1);
      }

      // ------------------------------------
      // 5. GROUP BY clause (Bulletproof automation)
      // ------------------------------------
      bool hasAggregates = visibleColumns.Any(IsAggregateColumn);
      bool hasExplicitGroupBy = query.SelectColumns.Any(c => c.IsGroupBy);

      var finalGroupByCols = new List<ColumnNode>();

      if (hasAggregates || hasExplicitGroupBy)
      {
         // 5.1. Explicit columns (but STRICTLY exclude aggregates)
         var explicitGroupCols = query.SelectColumns.Where(c => c.IsGroupBy && !IsAggregateColumn(c));

         foreach (var col in explicitGroupCols)
         {
            if (!finalGroupByCols.Contains(col))
               finalGroupByCols.Add(col);
         }

         // 5.2. Automatic (visible) columns that are NOT aggregates
         var implicitGroupCols = visibleColumns.Where(c => !IsAggregateColumn(c));

         foreach (var col in implicitGroupCols)
         {
            if (!finalGroupByCols.Contains(col))
               finalGroupByCols.Add(col);
         }
      }

      if (finalGroupByCols.Any())
      {
         sb.AppendLine("GROUP BY");
         for (int i = 0; i < finalGroupByCols.Count; i++)
         {
            var groupCol = finalGroupByCols[i];

            string colText = groupCol.IsExpression
                              ? groupCol.CustomExpression
                              : FormatBasicColumn(query, groupCol.TableName, groupCol.ColumnName);

            sb.Append($"    {colText}");

            if (i < finalGroupByCols.Count - 1)
               sb.AppendLine(",");
            else
               sb.AppendLine();
         }
      }

      // ------------------------------------
      // 6. HAVING clause
      // ------------------------------------
      if (query.HavingConditions != null && query.HavingConditions.Any())
      {
         sb.AppendLine("HAVING");
         for (int i = 0; i < query.HavingConditions.Count; i++)
         {
            var condition = query.HavingConditions[i];

            if (i > 0) sb.Append($"    {condition.LogicOperator} ");
            else sb.Append("    ");

            sb.AppendLine(FormatCondition(query, condition));
         }
      }

      // ------------------------------------
      // 7. SET OPERATIONS (UNION, INTERSECT...)
      // ------------------------------------
      if (query.SetOperations != null && query.SetOperations.Any())
      {
         foreach (var op in query.SetOperations)
         {
            string opKeyword = op.OperationType switch
            {
               SetOperationType.Union => "UNION",
               SetOperationType.UnionAll => "UNION ALL",
               SetOperationType.Except => "EXCEPT",
               SetOperationType.Intersect => "INTERSECT",
               _ => ""
            };

            if (!string.IsNullOrEmpty(opKeyword))
            {
               sb.AppendLine();
               sb.AppendLine(opKeyword);

               string rightSql = GenerateSelect(op.Query).TrimEnd(';', ' ', '\r', '\n');
               sb.AppendLine(rightSql);
            }
         }
      }

      // ------------------------------------
      // 8. ORDER BY clause
      // ------------------------------------
      var sortedColumns = query.SelectColumns
                               .Where(c => c.Sort != QuerySortDirection.None)
                               .OrderBy(c => c.SortOrder)
                               .ToList();

      if (sortedColumns.Any())
      {
         sb.AppendLine("ORDER BY");
         for (int i = 0; i < sortedColumns.Count; i++)
         {
            var orderCol = sortedColumns[i];
            string dir = orderCol.Sort == QuerySortDirection.Descending ? "DESC" : "ASC";

            string colText = orderCol.IsExpression
                              ? orderCol.CustomExpression
                              : FormatBasicColumn(query, orderCol.TableName, orderCol.ColumnName);

            sb.Append($"    {colText} {dir}");

            if (i < sortedColumns.Count - 1)
               sb.AppendLine(",");
            else
               sb.AppendLine();
         }
      }

      // FORWARDING TO SCRIPTDOM FOR FORMATTING ACCORDING TO USER PREFERENCES
      return FormatSqlWithScriptDom(sb.ToString());
   }


   // =========================================================================
   // 3. ADVANCED SCRIPT-DOM FORMATTING
   // =========================================================================

   public string FormatSqlWithScriptDom(string unformattedSql)
   {
      var parser = new TSql170Parser(initialQuotedIdentifiers: true);
      using var reader = new StringReader(unformattedSql);

      var fragment = parser.Parse(reader, out var errors);

      if (errors.Count > 0)
         return unformattedSql;

      // Delegate generation to a new common method
      return GenerateFormattedSql(fragment);
   }

   public string QualifyObjectNames(string unformattedSql, DatabaseSchemaCache? schemaCache = null)
   {
      var parser = new TSql170Parser(initialQuotedIdentifiers: true);
      using var reader = new StringReader(unformattedSql);

      var fragment = parser.Parse(reader, out var errors);

      if (errors.Count > 0)
         return unformattedSql;

      // AST MANIPULATION: Injecting prefixes through the Query
      if (schemaCache != null)
      {
         var collector = new Refactoring.SchemaAwareTableCollectorVisitor(schemaCache);
         fragment.Accept(collector);

         var prefixerPass1 = new Refactoring.SchemaAwareColumnPrefixVisitor(collector);
         fragment.Accept(prefixerPass1);

         var prefixerPass2 = new Refactoring.SchemaAwareColumnPrefixVisitor(collector, prefixerPass1.LearnedAliases);
         fragment.Accept(prefixerPass2);
      }

      return GenerateFormattedSql(fragment);
   }

   /// <summary>
   /// Centralized method that converts any TSqlFragment back into a formatted SQL string
   /// </summary>
   private string GenerateFormattedSql(TSqlFragment fragment)
   {
      var settings = _preferencesService.Current.SqlFormatting;
      var options = new SqlScriptGeneratorOptions();

      // REFLECTION MAGIC: Copy all native options into the generator
      foreach (var prop in typeof(ScriptDomSettings).GetProperties())
      {
         var targetProp = typeof(SqlScriptGeneratorOptions).GetProperty(prop.Name);
         if (targetProp != null && targetProp.CanWrite)
         {
            targetProp.SetValue(options, prop.GetValue(settings));
         }
      }

      // SAFETY OVERRIDES
      options.AlignClauseBodies = false;
      options.SqlVersion = SqlVersion.Sql170;

      var generator = new Sql170ScriptGenerator(options);
      generator.GenerateScript(fragment, out string formattedSql);

      string indent = new string(' ', options.IndentationSize);

      // 1. FORCING 'TOP' AND 'DISTINCT' IN THE SAME LINE AS 'SELECT'
      if (settings.PatchSelectTopInOneLine)
      {
         formattedSql = Regex.Replace(
             formattedSql,
             @"^SELECT\s*\r?\n\s*(DISTINCT\b\s*)?(TOP\s+\d+(\s+PERCENT)?\b\s*)?",
             match =>
             {
                string sel = "SELECT";
                if (match.Groups[1].Success) sel += " " + match.Groups[1].Value.Trim();
                if (match.Groups[2].Success) sel += " " + match.Groups[2].Value.Trim();
                return sel + "\r\n" + indent;
             },
             RegexOptions.IgnoreCase | RegexOptions.Multiline
         );
      }

      // 2. FORCING MAIN TABLE IN THE SAME LINE AS 'FROM'
      if (settings.PatchFromTableInOneLine)
      {
         formattedSql = Regex.Replace(
             formattedSql,
             @"^FROM\s*\r?\n\s*([^\r\n]+)",
             "FROM $1",
             RegexOptions.IgnoreCase | RegexOptions.Multiline
         );
      }

      // 3. FORCED INDENTATION OF JOIN CLAUSES
      if (settings.PatchIndentJoinClauses)
      {
         formattedSql = Regex.Replace(
             formattedSql,
             @"^\s*(LEFT|RIGHT|INNER|FULL|CROSS)\b",
             $"{indent}$1",
             RegexOptions.IgnoreCase | RegexOptions.Multiline
         );
      }

      // 4. FORCED BREAKING OF 'CASE' STATEMENTS
      // ScriptDom often flattens CASE statements into one long line. 
      // This finds such lines and elegantly breaks WHEN, ELSE, and END into new lines.
      if (settings.PatchCaseStatementsInMultipleLines)
      {
         string doubleIndent = indent + indent; // Double indentation (e.g., 6 spaces) for WHEN and ELSE

         formattedSql = Regex.Replace(
             formattedSql,
             @"\bCASE\b(.*?)\bEND\b",
             match =>
             {
                string inner = match.Value;

                // Add a new line and double indentation before each WHEN and ELSE
                inner = Regex.Replace(inner, @"\s+(WHEN|ELSE)\b", $"\r\n{doubleIndent}$1", RegexOptions.IgnoreCase);

                // Add a new line and standard indentation before END
                inner = Regex.Replace(inner, @"\s+END\b", $"\r\n{indent}END", RegexOptions.IgnoreCase);

                return inner;
             },
             RegexOptions.IgnoreCase
         );
      }

      return formattedSql.TrimEnd(' ', '\n', '\r', '\t', ';') + ";";
   }


   // =========================================================================
   // 4. HELPER METHODS FOR FORMATTING STRINGS AND NAMES
   // =========================================================================

   private string Escape(string name)
   {
      if (string.IsNullOrEmpty(name)) return name;
      if (name.StartsWith("[") && name.EndsWith("]")) return name;
      if (AlwaysUseBrackets || RequiresBrackets(name)) return $"[{name}]";
      return name;
   }

   private bool RequiresBrackets(string name)
   {
      if (name.Any(c => char.IsWhiteSpace(c) || c == '-')) return true;
      if (char.IsDigit(name[0])) return true;

      string upperName = name.ToUpper();
      string[] keywords = { "USER", "ORDER", "GROUP", "SELECT", "TABLE", "INDEX", "KEY", "DATE", "DATETIME", "TEXT", "PRIMARY", "FOREIGN", "DEFAULT", "CHECK" };

      if (keywords.Contains(upperName)) return true;
      return false;
   }

   private string FormatColumnNode(QueryDefinition query, ColumnNode col)
   {
      string colString;

      if (col.IsExpression)
      {
         colString = col.CustomExpression;
      }
      else
      {
         colString = FormatBasicColumn(query, col.TableName, col.ColumnName);

         if (col.Aggregate != AggregateFunction.None)
         {
            colString = $"{col.Aggregate.ToString().ToUpper()}({colString})";
         }
      }

      if (!string.IsNullOrWhiteSpace(col.Alias))
      {
         string safeAlias = col.Alias.Contains(" ") ? $"[{col.Alias}]" : col.Alias;
         colString += $" AS {safeAlias}";
      }

      return colString;
   }

   private bool IsAggregateColumn(ColumnNode col)
   {
      // 1. If an aggregation is selected via the dropdown in the UI (Enum)
      if (col.Aggregate != AggregateFunction.None)
         return true;

      // 2. If an expression is manually typed (IsExpression = true), check if it contains SUM(, COUNT(, etc.
      if (col.IsExpression && !string.IsNullOrWhiteSpace(col.CustomExpression))
      {
         return Regex.IsMatch(
             col.CustomExpression,
             @"\b(SUM|COUNT|MAX|MIN|AVG)\s*\(",
             RegexOptions.IgnoreCase
         );
      }

      return false;
   }

   private string FormatBasicColumn(QueryDefinition query, string tableName, string columnName)
   {
      if (string.IsNullOrEmpty(tableName) || query == null || string.IsNullOrEmpty(query.MainTable))
      {
         return Escape(columnName);
      }

      string actualPrefix = tableName;

      // Logic for resolving alias hierarchy (Main Table vs Join vs Subquery)
      if (tableName.Equals(query.MainTable, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(query.MainAlias))
      {
         actualPrefix = query.MainAlias;
      }
      else
      {
         var join = query.Joins.FirstOrDefault(j => j.TargetTable.Equals(tableName, StringComparison.OrdinalIgnoreCase));
         if (join != null && !string.IsNullOrWhiteSpace(join.TargetAlias))
         {
            actualPrefix = join.TargetAlias;
         }
         else if (query.Subqueries != null && query.Subqueries.ContainsKey(tableName))
         {
            actualPrefix = tableName;
         }
      }

      return $"{Escape(actualPrefix)}.{Escape(columnName)}";
   }

   private string FormatCondition(QueryDefinition query, WhereNode condition)
   {
      string leftSide;

      if (condition.IsExpression || (!string.IsNullOrEmpty(condition.ColumnName) && condition.ColumnName.Contains("(")))
      {
         leftSide = condition.ColumnName;
      }
      else
      {
         leftSide = FormatBasicColumn(query, condition.TableName, condition.ColumnName);
      }

      if (string.IsNullOrEmpty(condition.ConditionOperator))
      {
         return leftSide;
      }

      if (condition.ConditionOperator == "IS NULL" || condition.ConditionOperator == "IS NOT NULL")
         return $"{leftSide} {condition.ConditionOperator}";

      if (condition.ConditionOperator == "LIKE")
      {
         string safeLikeValue = condition.Value?.ToString().Replace("'", "''") ?? string.Empty;
         return $"{leftSide} LIKE '{safeLikeValue}'";
      }

      return $"{leftSide} {condition.ConditionOperator} {FormatSqlValue(condition.Value)}";
   }

   private string FormatSqlValue(string? value)
   {
      if (string.IsNullOrWhiteSpace(value)) return "NULL";
      if (value.StartsWith("'") && value.EndsWith("'")) return value;
      if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out _)) return value;
      return $"'{value.Replace("'", "''")}'";
   }


   // =========================================================================
   // 5. RECURSIVE CONDITION GENERATION
   // =========================================================================

   private void GenerateConditions(QueryDefinition query, StringBuilder sb, List<WhereNode> conditions, int indentLevel)
   {
      string indent = new string(' ', indentLevel * 4);

      for (int i = 0; i < conditions.Count; i++)
      {
         var condition = conditions[i];

         if (i > 0 || (!string.IsNullOrEmpty(condition.LogicOperator) && indentLevel > 1))
         {
            sb.Append($"{indent}{condition.LogicOperator} ");
         }
         else
         {
            sb.Append($"{indent}");
         }

         if (condition.NestedConditions != null && condition.NestedConditions.Any())
         {
            sb.AppendLine("(");
            GenerateConditions(query, sb, condition.NestedConditions, indentLevel + 1);
            sb.AppendLine($"{indent})");
         }
         else
         {
            sb.AppendLine(FormatCondition(query, condition));
         }
      }
   }


   // =========================================================================
   // 6. DML OPERATIONS (Currently Not Implemented)
   // =========================================================================

   private string GenerateInsert(QueryDefinition query) => throw new NotImplementedException();
   private string GenerateUpdate(QueryDefinition query) => throw new NotImplementedException();
   private string GenerateDelete(QueryDefinition query) => throw new NotImplementedException();
}