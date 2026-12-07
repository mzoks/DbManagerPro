using DbManagerPro.Domain.Enums;

namespace DbManagerPro.Domain.Entities.QueryBuilder;

// ==========================================
// 1. QUERY DEFINITION (Root AST Container)
// ==========================================

/// <summary>
/// Root container representing the complete SQL query (AST - Abstract Syntax Tree)
/// as well as the visual diagram state on screen.
/// </summary>
public class QueryDefinition
{
   // --- Basic Settings ---

   public QueryType Type { get; set; } = QueryType.Select;

   /// <summary>
   /// Indicates whether the query uses a DISTINCT clause.
   /// </summary>
   public bool IsDistinct { get; set; }

   /// <summary>
   /// Row count limit (TOP clause). If null, all rows are returned.
   /// </summary>
   public int? TopRows { get; set; } = 50;

   /// <summary>
   /// Determines whether TopRows represents a percentage (TOP X PERCENT) instead of a fixed row count.
   /// </summary>
   public bool TopPercent { get; set; } = false;

   // --- Primary Table (FROM Clause) ---

   public string MainSchema { get; set; } = "dbo";
   public string MainTable { get; set; } = string.Empty;
   public string? MainAlias { get; set; }

   // --- Query Clauses ---

   public List<ColumnNode> SelectColumns { get; set; } = new();
   public List<JoinNode> Joins { get; set; } = new();

   /// <summary>
   /// Row-level data filtering conditions (WHERE clause), tailored for straightforward binding in the visual editor.
   /// </summary>
   public List<WhereNode> WhereConditions { get; set; } = new();

   /// <summary>
   /// Grouped data filtering conditions (HAVING clause).
   /// </summary>
   public List<WhereNode> HavingConditions { get; set; } = new();

   /// <summary>
   /// Result sorting rules (ORDER BY clause).
   /// </summary>
   public List<SortNode> SortConditions { get; set; } = new();

   // --- Subqueries and Set Operations ---

   /// <summary>
   /// Dictionary of all subqueries used within this query (either in FROM or JOIN).
   /// The key is the subquery alias (e.g., "OrdersSubquery"), and the value is the complete nested QueryDefinition.
   /// </summary>
   public Dictionary<string, QueryDefinition> Subqueries { get; set; } = new();

   /// <summary>
   /// List of set operations (UNION, UNION ALL, INTERSECT, EXCEPT).
   /// </summary>
   public List<SetOperationNode> SetOperations { get; set; } = new();

   // --- Visual Diagram State (UI Coordinates) ---

   /// <summary>
   /// Stores table positions (X, Y coordinates) on the diagram canvas.
   /// </summary>
   public Dictionary<string, DiagramPoint> TablePositions { get; set; } = new();

   /// <summary>
   /// Coordinates where an expanded subquery container is rendered next to the main canvas.
   /// If null, this instance represents the root query.
   /// </summary>
   public DiagramPoint? ContainerPosition { get; set; }
}

// ==========================================
// 2. WHERE NODE (Conditions)
// ==========================================

/// <summary>
/// Represents a single filter condition (used in WHERE or HAVING clauses),
/// optimized for simple rendering in a Blazor UI grid.
/// </summary>
public class WhereNode
{
   /// <summary>
   /// Logical operator (AND / OR) linking this condition to the preceding one.
   /// </summary>
   public string LogicOperator { get; set; } = "AND";

   public string TableName { get; set; } = string.Empty;
   public string ColumnName { get; set; } = string.Empty;

   /// <summary>
   /// Comparison operator (e.g., "=", ">", "LIKE", "IS NULL").
   /// </summary>
   public string ConditionOperator { get; set; } = "=";

   public string Value { get; set; } = string.Empty;

   /// <summary>
   /// When true, prevents wrapping the value/column in square brackets [] (treated as a raw SQL expression or function).
   /// </summary>
   public bool IsExpression { get; set; } = false;

   /// <summary>
   /// List storing conditions grouped inside parentheses (nested conditions).
   /// </summary>
   public List<WhereNode> NestedConditions { get; set; } = new();
}

// ==========================================
// 3. SORT NODE (Sorting)
// ==========================================

/// <summary>
/// Represents a sorting rule (ORDER BY) optimized for the visual editor.
/// </summary>
public class SortNode
{
   public string TableName { get; set; } = string.Empty;
   public string ColumnName { get; set; } = string.Empty;

   /// <summary>
   /// Sort direction ("ASC" for ascending, "DESC" for descending).
   /// </summary>
   public string Direction { get; set; } = "ASC";
}