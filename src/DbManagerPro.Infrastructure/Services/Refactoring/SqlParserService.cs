using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Entities.QueryBuilder;
using DbManagerPro.Domain.Enums;
using DbManagerPro.Domain.Exceptions;
using Microsoft.SqlServer.TransactSql.ScriptDom;
using System.Text;
using System.Text.RegularExpressions;

namespace DbManagerPro.Infrastructure.Services.Refactoring;

/// <summary>
/// Service for translating raw SQL code into an AST (Abstract Syntax Tree), checking syntax,
/// and smartly detecting missing tables in the database.
/// </summary>
public class SqlParserService : ISqlParserService
{
   private readonly ISqlTemplateService _templateService;

   public SqlParserService(ISqlTemplateService templateService)
   {
      _templateService = templateService;
   }

   // =========================================================================
   // 1. REVERSE ENGINEERING: SQL TEXT -> AST OBJECT (Visual Query Editor)
   // =========================================================================

   public QueryDefinition ParseToAst(string sqlQuery)
   {
      var queryDef = new QueryDefinition { Type = QueryType.Select };

      var parser = new TSql170Parser(initialQuotedIdentifiers: true);
      using var reader = new StringReader(sqlQuery);

      var fragment = parser.Parse(reader, out var errors);

      if (errors.Count > 0)
      {
         // BACA DOMENSKI EXCEPTION: UI će ovo uhvatiti i prevesti koristeći ključ "SqlSyntaxError"
         throw new AppException(ErrorCode.SqlSyntaxError, errors[0].Message, errors[0].Line);
      }

      var visitor = new SelectQueryVisitor(queryDef);
      fragment.Accept(visitor);

      return queryDef;
   }


   // =========================================================================
   // 2. MISSING TABLE DETECTION (Smart Auto-Fix)
   // =========================================================================

   public MissingSchemaProposal? DetectMissingSchema(string sqlQuery, List<TableInfo> existingTables)
   {
      if (string.IsNullOrWhiteSpace(sqlQuery)) return null;

      var joinRegex = new Regex(@"(?:JOIN)\s+(?:([a-zA-Z0-9_]+)\.)?([a-zA-Z0-9_]+)(?:\s+(?:AS\s+)?([a-zA-Z0-9_]+))?\s+ON\s+([a-zA-Z0-9_]+)\.([a-zA-Z0-9_]+)\s*=\s*([a-zA-Z0-9_]+)\.([a-zA-Z0-9_]+)", RegexOptions.IgnoreCase);
      var matches = joinRegex.Matches(sqlQuery);

      foreach (Match match in matches)
      {
         string schema = match.Groups[1].Success ? match.Groups[1].Value : "dbo";
         string joinedTable = match.Groups[2].Value;
         string joinedAlias = match.Groups[3].Success ? match.Groups[3].Value : joinedTable;

         bool tableExists = existingTables.Any(t => t.Name.Equals(joinedTable, StringComparison.OrdinalIgnoreCase));

         if (!tableExists)
         {
            string aliasA = match.Groups[4].Value;
            string colA = match.Groups[5].Value;
            string aliasB = match.Groups[6].Value;
            string colB = match.Groups[7].Value;

            string sourceCol = aliasA.Equals(joinedAlias, StringComparison.OrdinalIgnoreCase) ? colB : colA;
            string targetCol = aliasA.Equals(joinedAlias, StringComparison.OrdinalIgnoreCase) ? colA : colB;
            string sourceAlias = aliasA.Equals(joinedAlias, StringComparison.OrdinalIgnoreCase) ? aliasB : aliasA;

            var sourceTable = existingTables.FirstOrDefault(t => t.Name.Equals(sourceAlias, StringComparison.OrdinalIgnoreCase))
                              ?? existingTables.FirstOrDefault();

            if (sourceTable == null) continue;

            var proposal = new MissingSchemaProposal
            {
               TargetSchema = schema,
               MissingTableName = joinedTable,
               SourceTableName = sourceTable.Name,
               SourceColumnName = sourceCol,
               TargetColumnName = targetCol,
               RequiresNewColumnInSource = !sourceTable.Columns.Any(c => c.Name.Equals(sourceCol, StringComparison.OrdinalIgnoreCase))
            };

            // SQL generisanje ostaje na engleskom jeziku (Standard u SQL skriptama)
            var sb = new StringBuilder();
            sb.AppendLine($"-- 1. Creating new table '{proposal.MissingTableName}'");
            sb.AppendLine(_templateService.GenerateCreateTableScript(proposal.TargetSchema, proposal.MissingTableName, proposal.TargetColumnName, "INT"));

            if (proposal.RequiresNewColumnInSource)
            {
               sb.AppendLine($"-- 2. Adding column to existing table '{proposal.SourceTableName}'");
               sb.AppendLine(_templateService.GenerateAddColumnScript("dbo", proposal.SourceTableName, proposal.SourceColumnName, "INT"));
            }

            sb.AppendLine("-- 3. Setting up relationship (Foreign Key)");
            sb.AppendLine(_templateService.GenerateAddForeignKeyScript("dbo", proposal.SourceTableName, proposal.SourceColumnName, proposal.TargetSchema, proposal.MissingTableName, proposal.TargetColumnName));

            sb.AppendLine("-- 4. Creating index on foreign column for faster queries");
            sb.AppendLine(_templateService.GenerateCreateIndexScript("dbo", proposal.SourceTableName, proposal.SourceColumnName));

            proposal.FullDdlScript = sb.ToString();

            // UI će popuniti SummaryMessage prilikom prikazivanja modala koristeći "MissingTableProposalSummary" ključ
            proposal.SummaryMessage = string.Empty;

            return proposal;
         }
      }
      return null;
   }


   // =========================================================================
   // 3. QUICK SYNTAX CHECK (When user is typing in Editor)
   // =========================================================================

   public List<SqlParseError> ValidateSyntax(string sql)
   {
      if (string.IsNullOrWhiteSpace(sql))
         return new List<SqlParseError>();

      var parser = new TSql170Parser(initialQuotedIdentifiers: true);
      using var reader = new StringReader(sql);

      parser.Parse(reader, out var errors);

      return errors.Select(e => new SqlParseError
      {
         Line = e.Line,
         Column = e.Column,
         Message = e.Message
      }).ToList();
   }


   // =========================================================================
   // 4. NESTED CLASS (AST VISITOR LOGIC)
   // =========================================================================

   private class SelectQueryVisitor : TSqlFragmentVisitor
   {
      private readonly QueryDefinition _queryDef;

      public SelectQueryVisitor(QueryDefinition queryDef)
      {
         _queryDef = queryDef;
      }

      private string GetOriginalText(TSqlFragment fragment)
      {
         if (fragment.ScriptTokenStream == null) return string.Empty;

         var sb = new StringBuilder();
         for (int i = fragment.FirstTokenIndex; i <= fragment.LastTokenIndex; i++)
         {
            sb.Append(fragment.ScriptTokenStream[i].Text);
         }
         return sb.ToString();
      }

      public override void Visit(SelectStatement node)
      {
         ProcessQueryExpression(node.QueryExpression);
      }

      public void ProcessQueryExpression(QueryExpression expr)
      {
         if (expr == null) return;

         if (expr is QuerySpecification querySpec)
         {
            VisitQuerySpecification(querySpec);
         }
         else if (expr is BinaryQueryExpression binaryExpr)
         {
            ProcessQueryExpression(binaryExpr.FirstQueryExpression);

            var rightDef = new QueryDefinition { Type = QueryType.Select };
            var rightVisitor = new SelectQueryVisitor(rightDef);
            rightVisitor.ProcessQueryExpression(binaryExpr.SecondQueryExpression);

            var opType = MapSetOperation(binaryExpr.BinaryQueryExpressionType, binaryExpr.All);

            _queryDef.SetOperations.Add(new SetOperationNode
            {
               OperationType = opType,
               Query = rightDef
            });
         }

         if (expr.OrderByClause != null)
         {
            int sortPriority = 1;
            foreach (var element in expr.OrderByClause.OrderByElements)
            {
               if (element.Expression is ColumnReferenceExpression colRef)
               {
                  var colName = colRef.MultiPartIdentifier.Identifiers.Last().Value;
                  var tableName = GetTableName(colRef);

                  var existingCol = _queryDef.SelectColumns.FirstOrDefault(c =>
                      c.ColumnName.Equals(colName, StringComparison.OrdinalIgnoreCase) &&
                      (string.IsNullOrEmpty(tableName) || c.TableName.Equals(tableName, StringComparison.OrdinalIgnoreCase)));

                  if (existingCol != null)
                  {
                     existingCol.Sort = element.SortOrder == SortOrder.Descending ? QuerySortDirection.Descending : QuerySortDirection.Ascending;
                     existingCol.SortOrder = sortPriority++;
                  }
               }
            }
         }
      }

      private QueryDefinition ParseSubquery(QueryExpression expr)
      {
         var innerDef = new QueryDefinition { Type = QueryType.Select };
         var innerVisitor = new SelectQueryVisitor(innerDef);
         innerVisitor.ProcessQueryExpression(expr);
         return innerDef;
      }

      private void VisitQuerySpecification(QuerySpecification node)
      {
         if (node.UniqueRowFilter == UniqueRowFilter.Distinct)
            _queryDef.IsDistinct = true;

         if (node.TopRowFilter != null && node.TopRowFilter.Expression is IntegerLiteral topVal)
         {
            if (int.TryParse(topVal.Value, out int limit))
            {
               _queryDef.TopRows = limit;
               _queryDef.TopPercent = node.TopRowFilter.Percent;
            }
         }

         if (node.SelectElements != null)
         {
            foreach (var element in node.SelectElements)
            {
               if (element is SelectScalarExpression scalar)
               {
                  var colNode = new ColumnNode { IsVisible = true };

                  if (scalar.ColumnName != null)
                     colNode.Alias = scalar.ColumnName.Value;

                  if (scalar.Expression is ColumnReferenceExpression colRef)
                  {
                     colNode.IsExpression = false;
                     colNode.ColumnName = colRef.MultiPartIdentifier.Identifiers.Last().Value;
                     if (colRef.MultiPartIdentifier.Identifiers.Count > 1)
                        colNode.TableName = colRef.MultiPartIdentifier.Identifiers[colRef.MultiPartIdentifier.Identifiers.Count - 2].Value;
                  }
                  else
                  {
                     colNode.IsExpression = true;
                     colNode.CustomExpression = GetOriginalText(scalar.Expression);

                     if (scalar.Expression is FunctionCall func && func.FunctionName != null)
                     {
                        string funcName = func.FunctionName.Value.ToUpper();
                        if (Enum.TryParse<AggregateFunction>(funcName, true, out var agg))
                        {
                           colNode.Aggregate = agg;
                           if (func.Parameters.Count > 0 && func.Parameters[0] is ColumnReferenceExpression innerCol)
                           {
                              colNode.ColumnName = innerCol.MultiPartIdentifier.Identifiers.Last().Value;
                              if (innerCol.MultiPartIdentifier.Identifiers.Count > 1)
                                 colNode.TableName = innerCol.MultiPartIdentifier.Identifiers[innerCol.MultiPartIdentifier.Identifiers.Count - 2].Value;
                           }
                        }
                     }

                     if (string.IsNullOrEmpty(colNode.ColumnName))
                     {
                        colNode.ColumnName = !string.IsNullOrEmpty(colNode.Alias) ? colNode.Alias : colNode.CustomExpression;
                        colNode.TableName = string.Empty;
                        colNode.SchemaName = string.Empty;
                     }
                  }

                  _queryDef.SelectColumns.Add(colNode);
               }
               else if (element is SelectStarExpression star)
               {
                  _queryDef.SelectColumns.Add(new ColumnNode
                  {
                     IsVisible = true,
                     IsExpression = false,
                     ColumnName = "*",
                     TableName = string.Empty
                  });
               }
               else if (element is SelectStarExpression tableStar && tableStar.Qualifier != null)
               {
                  _queryDef.SelectColumns.Add(new ColumnNode
                  {
                     IsVisible = true,
                     IsExpression = false,
                     ColumnName = "*",
                     TableName = tableStar.Qualifier.Identifiers.Last().Value
                  });
               }
            }
         }

         if (node.FromClause != null && node.FromClause.TableReferences.Count > 0)
         {
            ProcessTableReference(node.FromClause.TableReferences[0]);
         }

         if (node.WhereClause != null)
         {
            ProcessConditionClause(node.WhereClause.SearchCondition, "AND", _queryDef.WhereConditions);
         }

         if (node.GroupByClause != null)
         {
            foreach (var groupElement in node.GroupByClause.GroupingSpecifications)
            {
               if (groupElement is ExpressionGroupingSpecification exprGroup &&
                   exprGroup.Expression is ColumnReferenceExpression colRef)
               {
                  var groupColName = colRef.MultiPartIdentifier.Identifiers.Last().Value;
                  var groupTableName = GetTableName(colRef);

                  var existingCol = _queryDef.SelectColumns.FirstOrDefault(c =>
                      c.ColumnName.Equals(groupColName, StringComparison.OrdinalIgnoreCase) &&
                      (string.IsNullOrEmpty(groupTableName) || c.TableName.Equals(groupTableName, StringComparison.OrdinalIgnoreCase)));

                  if (existingCol != null)
                  {
                     existingCol.IsGroupBy = true;
                  }
                  else
                  {
                     _queryDef.SelectColumns.Add(new ColumnNode { ColumnName = groupColName, TableName = groupTableName, IsGroupBy = true, IsVisible = false });
                  }
               }
            }
         }

         if (node.HavingClause != null)
         {
            ProcessConditionClause(node.HavingClause.SearchCondition, "AND", _queryDef.HavingConditions);
         }

         string defaultTableRef = !string.IsNullOrEmpty(_queryDef.MainAlias) ? _queryDef.MainAlias : _queryDef.MainTable;

         if (!string.IsNullOrEmpty(defaultTableRef))
         {
            foreach (var col in _queryDef.SelectColumns.Where(c => string.IsNullOrEmpty(c.TableName) && !c.IsExpression))
            {
               col.TableName = defaultTableRef;
            }

            foreach (var cond in _queryDef.WhereConditions.Where(c => string.IsNullOrEmpty(c.TableName)))
            {
               cond.TableName = defaultTableRef;
            }

            foreach (var cond in _queryDef.HavingConditions.Where(c => string.IsNullOrEmpty(c.TableName)))
            {
               cond.TableName = defaultTableRef;
            }
         }
      }

      private void ProcessTableReference(TableReference tableRef)
      {
         if (tableRef is NamedTableReference namedTable)
         {
            if (string.IsNullOrEmpty(_queryDef.MainTable))
            {
               _queryDef.MainSchema = namedTable.SchemaObject.SchemaIdentifier?.Value ?? "dbo";
               _queryDef.MainTable = namedTable.SchemaObject.BaseIdentifier.Value;
               if (namedTable.Alias != null) _queryDef.MainAlias = namedTable.Alias.Value;
            }
         }
         else if (tableRef is QueryDerivedTable derivedMain)
         {
            if (string.IsNullOrEmpty(_queryDef.MainTable))
            {
               string alias = derivedMain.Alias?.Value ?? "Subquery";
               _queryDef.MainSchema = "dbo";
               _queryDef.MainTable = alias;
               _queryDef.MainAlias = alias;

               if (derivedMain.Alias != null)
               {
                  var subDef = ParseSubquery(derivedMain.QueryExpression);
                  _queryDef.Subqueries[alias] = subDef;
               }
            }
         }
         else if (tableRef is QualifiedJoin join)
         {
            ProcessTableReference(join.FirstTableReference);

            if (join.SecondTableReference is NamedTableReference targetTable)
            {
               var joinNode = new JoinNode
               {
                  TargetSchema = targetTable.SchemaObject.SchemaIdentifier?.Value ?? "dbo",
                  TargetTable = targetTable.SchemaObject.BaseIdentifier.Value,
                  JoinType = MapJoinType(join.QualifiedJoinType),
                  IsSubquery = false
               };

               if (targetTable.Alias != null) joinNode.TargetAlias = targetTable.Alias.Value;

               ExtractJoinColumns(join, joinNode);
               _queryDef.Joins.Add(joinNode);
            }
            else if (join.SecondTableReference is QueryDerivedTable targetDerived)
            {
               string alias = targetDerived.Alias?.Value ?? "Subquery";

               var joinNode = new JoinNode
               {
                  TargetSchema = "dbo",
                  TargetTable = alias,
                  TargetAlias = alias,
                  JoinType = MapJoinType(join.QualifiedJoinType),
                  IsSubquery = true
               };

               if (targetDerived.Alias != null)
               {
                  var subDef = ParseSubquery(targetDerived.QueryExpression);
                  _queryDef.Subqueries[alias] = subDef;
               }

               ExtractJoinColumns(join, joinNode);
               _queryDef.Joins.Add(joinNode);
            }
         }
         else if (tableRef is UnqualifiedJoin crossJoin)
         {
            ProcessTableReference(crossJoin.FirstTableReference);

            if (crossJoin.SecondTableReference is NamedTableReference targetTable)
            {
               var joinNode = new JoinNode
               {
                  TargetSchema = targetTable.SchemaObject.SchemaIdentifier?.Value ?? "dbo",
                  TargetTable = targetTable.SchemaObject.BaseIdentifier.Value,
                  JoinType = JoinType.Cross,
                  IsSubquery = false,
                  LeftColumn = new ColumnNode(),
                  RightColumn = new ColumnNode()
               };

               if (targetTable.Alias != null) joinNode.TargetAlias = targetTable.Alias.Value;
               _queryDef.Joins.Add(joinNode);
            }
            else if (crossJoin.SecondTableReference is QueryDerivedTable targetDerived)
            {
               string alias = targetDerived.Alias?.Value ?? "Subquery";
               var joinNode = new JoinNode
               {
                  TargetSchema = "dbo",
                  TargetTable = alias,
                  TargetAlias = alias,
                  JoinType = JoinType.Cross,
                  IsSubquery = true,
                  LeftColumn = new ColumnNode(),
                  RightColumn = new ColumnNode()
               };

               if (targetDerived.Alias != null)
               {
                  var subDef = ParseSubquery(targetDerived.QueryExpression);
                  _queryDef.Subqueries[alias] = subDef;
               }
               _queryDef.Joins.Add(joinNode);
            }
         }
      }

      private void ExtractJoinColumns(QualifiedJoin join, JoinNode joinNode)
      {
         bool isSimpleJoin = false;

         if (join.SearchCondition is BooleanComparisonExpression comp && comp.ComparisonType == BooleanComparisonType.Equals)
         {
            if (comp.FirstExpression is ColumnReferenceExpression leftCol && comp.SecondExpression is ColumnReferenceExpression rightCol)
            {
               joinNode.LeftColumn = ParseColumn(leftCol);
               joinNode.RightColumn = ParseColumn(rightCol);
               isSimpleJoin = true;
            }
         }

         if (!isSimpleJoin)
         {
            joinNode.IsCustomJoin = true;
            joinNode.CustomJoinSql = GetOriginalText(join.SearchCondition);
         }
      }

      private void ProcessConditionClause(BooleanExpression expr, string logicOperator, List<WhereNode> targetList)
      {
         if (expr == null) return;

         if (expr is BooleanParenthesisExpression parenExpr)
         {
            var groupNode = new WhereNode
            {
               LogicOperator = logicOperator,
               IsExpression = false
            };

            ProcessConditionClause(parenExpr.Expression, "", groupNode.NestedConditions);

            targetList.Add(groupNode);
            return;
         }

         if (expr is BooleanBinaryExpression binExpr)
         {
            string currentLogic = binExpr.BinaryExpressionType == BooleanBinaryExpressionType.And ? "AND" : "OR";
            ProcessConditionClause(binExpr.FirstExpression, logicOperator, targetList);
            ProcessConditionClause(binExpr.SecondExpression, currentLogic, targetList);
         }
         else if (expr is BooleanComparisonExpression compExpr)
         {
            var conditionNode = new WhereNode
            {
               LogicOperator = logicOperator,
               ConditionOperator = MapComparisonOperator(compExpr.ComparisonType),
               Value = GetOriginalText(compExpr.SecondExpression)
            };

            if (compExpr.FirstExpression is ColumnReferenceExpression colRef)
            {
               conditionNode.TableName = GetTableName(colRef);
               conditionNode.ColumnName = colRef.MultiPartIdentifier.Identifiers.Last().Value;
            }
            else
            {
               conditionNode.TableName = "";
               conditionNode.ColumnName = GetOriginalText(compExpr.FirstExpression);
               conditionNode.IsExpression = true;
            }
            targetList.Add(conditionNode);
         }
         else if (expr is LikePredicate likeExpr)
         {
            var conditionNode = new WhereNode
            {
               LogicOperator = logicOperator,
               ConditionOperator = "LIKE",
               Value = GetOriginalText(likeExpr.SecondExpression)
            };

            if (likeExpr.FirstExpression is ColumnReferenceExpression colRef)
            {
               conditionNode.TableName = GetTableName(colRef);
               conditionNode.ColumnName = colRef.MultiPartIdentifier.Identifiers.Last().Value;
            }
            else
            {
               conditionNode.TableName = "";
               conditionNode.ColumnName = GetOriginalText(likeExpr.FirstExpression);
               conditionNode.IsExpression = true;
            }
            targetList.Add(conditionNode);
         }
         else
         {
            targetList.Add(new WhereNode
            {
               LogicOperator = logicOperator,
               ColumnName = GetOriginalText(expr),
               IsExpression = true,
               ConditionOperator = "",
               Value = ""
            });
         }
      }

      private ColumnNode ParseColumn(ColumnReferenceExpression colRef)
      {
         return new ColumnNode
         {
            ColumnName = colRef.MultiPartIdentifier.Identifiers.Last().Value,
            TableName = GetTableName(colRef),
            IsVisible = true
         };
      }

      private string GetTableName(ColumnReferenceExpression colRef)
      {
         return colRef.MultiPartIdentifier.Identifiers.Count > 1
             ? colRef.MultiPartIdentifier.Identifiers[colRef.MultiPartIdentifier.Identifiers.Count - 2].Value
             : "";
      }

      private string ExtractLiteralValue(ScalarExpression expr)
      {
         if (expr is StringLiteral strVal) return strVal.Value;
         if (expr is IntegerLiteral intVal) return intVal.Value;
         if (expr is NumericLiteral numVal) return numVal.Value;
         return "";
      }

      private JoinType MapJoinType(QualifiedJoinType type)
      {
         return type switch
         {
            QualifiedJoinType.Inner => JoinType.Inner,
            QualifiedJoinType.LeftOuter => JoinType.Left,
            QualifiedJoinType.RightOuter => JoinType.Right,
            QualifiedJoinType.FullOuter => JoinType.Full,
            _ => JoinType.Inner
         };
      }

      private string MapComparisonOperator(BooleanComparisonType type)
      {
         return type switch
         {
            BooleanComparisonType.Equals => "=",
            BooleanComparisonType.NotEqualToBrackets => "<>",
            BooleanComparisonType.NotEqualToExclamation => "<>",
            BooleanComparisonType.GreaterThan => ">",
            BooleanComparisonType.GreaterThanOrEqualTo => ">=",
            BooleanComparisonType.LessThan => "<",
            BooleanComparisonType.LessThanOrEqualTo => "<=",
            _ => "="
         };
      }

      private SetOperationType MapSetOperation(BinaryQueryExpressionType type, bool isAll)
      {
         return type switch
         {
            BinaryQueryExpressionType.Union => isAll ? SetOperationType.UnionAll : SetOperationType.Union,
            BinaryQueryExpressionType.Except => SetOperationType.Except,
            BinaryQueryExpressionType.Intersect => SetOperationType.Intersect,
            _ => SetOperationType.None
         };
      }
   }
}