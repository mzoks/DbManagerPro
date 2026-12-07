using System.Text.Json.Serialization;
using DbManagerPro.Domain.Enums;

namespace DbManagerPro.Domain.Entities.QueryBuilder;

// ==========================================
// 1. COLUMN NODE
// ==========================================

/// <summary>
/// Represents a single column in a user query.
/// Can appear in SELECT, WHERE, GROUP BY, or ORDER BY clauses.
/// </summary>
public class ColumnNode
{
   // ==========================================
   // 1. COLUMN IDENTIFICATION (Database)
   // ==========================================

   public string SchemaName { get; set; } = "dbo";

   /// <summary>
   /// Name of the physical table or its alias.
   /// </summary>
   public string TableName { get; set; } = string.Empty;

   public string ColumnName { get; set; } = string.Empty;

   /// <summary>
   /// Data type retrieved from the database schema (e.g., "int", "datetime", "varchar").
   /// </summary>
   public string DataType { get; set; } = string.Empty;

   /// <summary>
   /// Returns the fully qualified column name in [SchemaName].[TableName].[ColumnName] format.
   /// </summary>
   [JsonIgnore]
   public string FullName => $"[{SchemaName}].[{TableName}].[{ColumnName}]";

   // ==========================================
   // 2. SQL GENERATION AND LOGIC
   // ==========================================

   /// <summary>
   /// Determines whether the column is included in the SELECT clause (visible in the results grid).
   /// </summary>
   public bool IsVisible { get; set; } = false;

   /// <summary>
   /// User-defined column alias (SELECT column AS Alias).
   /// </summary>
   public string Alias { get; set; } = string.Empty;

   /// <summary>
   /// Determines whether the column is treated as a custom SQL expression.
   /// </summary>
   public bool IsExpression { get; set; } = false;

   /// <summary>
   /// Manually entered SQL expression (e.g., "SUM(Age)" or "A + B"). Used when IsExpression is true.
   /// </summary>
   public string CustomExpression { get; set; } = string.Empty;

   // --- Aggregation and Grouping ---
   public AggregateFunction Aggregate { get; set; } = AggregateFunction.None;

   /// <summary>
   /// Explicitly includes the column in the GROUP BY clause.
   /// </summary>
   public bool IsGroupBy { get; set; } = false;

   // --- Sorting ---
   public QuerySortDirection Sort { get; set; } = QuerySortDirection.None;

   /// <summary>
   /// Sorting priority when multiple columns are sorted (1 = first, 2 = second, etc.).
   /// </summary>
   public int SortOrder { get; set; } = 0;

   // ==========================================
   // 3. RESULTS GRID PRESENTATION (UI)
   // ==========================================

   /// <summary>
   /// Fixed column width in pixels. If null, the grid component calculates the width automatically.
   /// </summary>
   public int? GridWidth { get; set; }

   /// <summary>
   /// C# or SQL format string (e.g., "N2" for numbers, "dd.MM.yyyy" for dates).
   /// </summary>
   public string DisplayFormat { get; set; } = string.Empty;

   public TextAlignment Alignment { get; set; } = TextAlignment.Left;
}

// ==========================================
// 2. JOIN NODE
// ==========================================

/// <summary>
/// Represents a JOIN relationship between the primary table and a target table or subquery.
/// </summary>
public class JoinNode
{
   public JoinType JoinType { get; set; } = JoinType.Inner;

   public string TargetSchema { get; set; } = "dbo";
   public string TargetTable { get; set; } = string.Empty;
   public string? TargetAlias { get; set; }

   /// <summary>
   /// Indicates whether the JOIN targets a physical table or a subquery.
   /// </summary>
   public bool IsSubquery { get; set; } = false;

   // --- Join Conditions (ON clause) ---

   /// <summary>
   /// Indicates whether a manually written JOIN condition is used instead of standard column matching.
   /// </summary>
   public bool IsCustomJoin { get; set; } = false;

   public string CustomJoinSql { get; set; } = string.Empty;

   /// <summary>
   /// Column on the left side of the equality expression in the ON condition.
   /// </summary>
   public ColumnNode LeftColumn { get; set; } = new();

   /// <summary>
   /// Column on the right side of the equality expression in the ON condition.
   /// </summary>
   public ColumnNode RightColumn { get; set; } = new();
}

// ==========================================
// 3. CONDITION NODE
// ==========================================

/// <summary>
/// Represents a single condition in a WHERE or HAVING clause (e.g., Age > 18).
/// Supports grouping (parentheses) via the NestedConditions list.
/// </summary>
public class ConditionNode
{
   /// <summary>
   /// Logical operator (AND / OR) linking this condition to the preceding condition at the same level.
   /// </summary>
   public LogicalOperator LogicChain { get; set; } = LogicalOperator.And;

   public ColumnNode Column { get; set; } = new();
   public ComparisonOperator Operator { get; set; } = ComparisonOperator.Equals;

   /// <summary>
   /// Value against which the column is compared.
   /// </summary>
   public object? Value { get; set; }

   /// <summary>
   /// Nested conditions translated into parenthesized groups in SQL (e.g., AND (A = 1 OR B = 2)).
   /// </summary>
   public List<ConditionNode> NestedConditions { get; set; } = new();
}

// ==========================================
// 4. ORDER BY NODE
// ==========================================

/// <summary>
/// Represents a sorting rule (ORDER BY) defined on a single column.
/// </summary>
public class OrderByNode
{
   public ColumnNode Column { get; set; } = new();
   public QuerySortDirection Direction { get; set; } = QuerySortDirection.Ascending;
}