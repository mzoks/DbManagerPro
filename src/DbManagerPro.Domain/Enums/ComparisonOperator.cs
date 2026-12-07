namespace DbManagerPro.Domain.Enums;

/// <summary>
/// Defines SQL comparison operators used in WHERE and HAVING clauses.
/// Values are explicitly assigned to ensure safe query serialization.
/// </summary>
public enum ComparisonOperator
{
   /// <summary>
   /// Equality operator (=).
   /// </summary>
   Equals = 0,

   /// <summary>
   /// Inequality operator (&lt;&gt; or !=).
   /// </summary>
   NotEquals = 1,

   /// <summary>
   /// Greater-than operator (&gt;).
   /// </summary>
   GreaterThan = 2,

   /// <summary>
   /// Greater-than-or-equal operator (&gt;=).
   /// </summary>
   GreaterThanOrEqual = 3,

   /// <summary>
   /// Less-than operator (&lt;).
   /// </summary>
   LessThan = 4,

   /// <summary>
   /// Less-than-or-equal operator (&lt;=).
   /// </summary>
   LessThanOrEqual = 5,

   /// <summary>
   /// Pattern matching operator (LIKE).
   /// </summary>
   Like = 6,

   /// <summary>
   /// Negated pattern matching operator (NOT LIKE).
   /// </summary>
   NotLike = 7,

   /// <summary>
   /// Set membership operator (IN).
   /// </summary>
   In = 8,

   /// <summary>
   /// Negated set membership operator (NOT IN).
   /// </summary>
   NotIn = 9,

   /// <summary>
   /// Null check operator (IS NULL).
   /// </summary>
   IsNull = 10,

   /// <summary>
   /// Non-null check operator (IS NOT NULL).
   /// </summary>
   IsNotNull = 11
}