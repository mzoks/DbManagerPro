namespace DbManagerPro.Domain.Enums;

/// <summary>
/// Defines the SQL aggregate functions that can be applied to a column in the visual query builder.
/// </summary>
public enum AggregateFunction
{
   /// <summary>
   /// No aggregate function is applied to the column (default state).
   /// </summary>
   None = 0,

   /// <summary>
   /// SQL COUNT() function - counts the number of rows.
   /// </summary>
   Count = 1,

   /// <summary>
   /// SQL SUM() function - calculates the total sum of values.
   /// </summary>
   Sum = 2,

   /// <summary>
   /// SQL AVG() function - calculates the average value.
   /// </summary>
   Avg = 3,

   /// <summary>
   /// SQL MIN() function - finds the minimum value.
   /// </summary>
   Min = 4,

   /// <summary>
   /// SQL MAX() function - finds the maximum value.
   /// </summary>
   Max = 5
}