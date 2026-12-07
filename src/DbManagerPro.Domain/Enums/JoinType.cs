namespace DbManagerPro.Domain.Enums;

/// <summary>
/// Defines the types of SQL JOIN operations used to combine tables in the query builder.
/// Determines how the relationship between entities behaves during SQL code generation.
/// </summary>
public enum JoinType
{
   /// <summary>
   /// INNER JOIN - Returns only rows that have matching values in both tables.
   /// </summary>
   Inner = 0,

   /// <summary>
   /// LEFT (OUTER) JOIN - Returns all rows from the left (source) table,
   /// along with matching rows from the right (target) table.
   /// </summary>
   Left = 1,

   /// <summary>
   /// RIGHT (OUTER) JOIN - Returns all rows from the right (target) table,
   /// along with matching rows from the left (source) table.
   /// </summary>
   Right = 2,

   /// <summary>
   /// FULL (OUTER) JOIN - Returns all rows when there is a match in either of the tables.
   /// </summary>
   Full = 3,

   /// <summary>
   /// CROSS JOIN - Returns the Cartesian product of both tables (pairs every row from the left table with every row from the right table).
   /// </summary>
   Cross = 4
}