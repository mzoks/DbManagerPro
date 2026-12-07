namespace DbManagerPro.Domain.Enums;

/// <summary>
/// Defines the logical operators used to chain conditions in WHERE and HAVING clauses.
/// </summary>
public enum LogicalOperator
{
   /// <summary>
   /// Logical AND operator - requires both conditions to evaluate to true.
   /// </summary>
   And = 0,

   /// <summary>
   /// Logical OR operator - requires at least one condition to evaluate to true.
   /// </summary>
   Or = 1
}