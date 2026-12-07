using DbManagerPro.Domain.Enums;

namespace DbManagerPro.Domain.Entities.QueryBuilder;

/// <summary>
/// Represents a SQL set operation (UNION, UNION ALL, INTERSECT, EXCEPT).
/// Enables chaining multiple independent queries into a single unified result set.
/// </summary>
public class SetOperationNode
{
   // ==========================================
   // 1. OPERATION AND QUERY DEFINITION
   // ==========================================

   /// <summary>
   /// The set operation type linking the preceding query with this one (e.g., UNION, INTERSECT).
   /// </summary>
   public SetOperationType OperationType { get; set; } = SetOperationType.Union;

   /// <summary>
   /// A completely independent AST query (with its own tables, columns, and conditions)
   /// combined with the main query via this set operation.
   /// </summary>
   public QueryDefinition Query { get; set; } = new();
}