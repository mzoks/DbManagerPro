namespace DbManagerPro.Domain.Enums;

/// <summary>
/// Defines the level of detail for visually displaying tables in the Visual Query Editor (VQE).
/// Allows the user to reduce visual clutter on the canvas when working with a large number of tables.
/// </summary>
public enum TableViewMode
{
   /// <summary>
   /// Displays only the table header (name), hiding all columns. The most compact view.
   /// </summary>
   Minimal = 0,

   /// <summary>
   /// Displays the table header and only the columns that represent primary keys (PK) or foreign keys (FK).
   /// Ideal for clearly inspecting relationships between entities.
   /// </summary>
   KeysOnly = 1,

   /// <summary>
   /// Displays the table header along with the complete list of all its columns.
   /// </summary>
   Full = 2
}