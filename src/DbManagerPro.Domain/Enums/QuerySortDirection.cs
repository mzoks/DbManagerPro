namespace DbManagerPro.Domain.Enums;

/// <summary>
/// Defines the sort direction (ORDER BY) within a generated query.
/// Also used to render directional sort arrows on column headers in the UI grid.
/// </summary>
public enum QuerySortDirection
{
   /// <summary>
   /// The column is not used for sorting.
   /// </summary>
   None = 0,

   /// <summary>
   /// Sort in ascending order (A-Z, 0-9). SQL equivalent: ASC.
   /// </summary>
   Ascending = 1,

   /// <summary>
   /// Sort in descending order (Z-A, 9-0). SQL equivalent: DESC.
   /// </summary>
   Descending = 2
}