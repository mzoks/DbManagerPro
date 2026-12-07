namespace DbManagerPro.Domain.Enums;

/// <summary>
/// Defines the types of SQL set operations used to combine the results of two or more queries.
/// </summary>
public enum SetOperationType
{
   /// <summary>
   /// No set operation applied (default state for the primary query).
   /// </summary>
   None = 0,

   /// <summary>
   /// UNION - Combines the result sets of two or more queries and removes duplicate rows.
   /// </summary>
   Union = 1,

   /// <summary>
   /// UNION ALL - Combines the result sets of two or more queries and retains all duplicates (typically more performant than UNION).
   /// </summary>
   UnionAll = 2,

   /// <summary>
   /// EXCEPT - Returns distinct rows from the first query that are not present in the second query's result set (known as MINUS in some database systems).
   /// </summary>
   Except = 3,

   /// <summary>
   /// INTERSECT - Returns only the distinct rows that are common to both (or all) queries.
   /// </summary>
   Intersect = 4
}