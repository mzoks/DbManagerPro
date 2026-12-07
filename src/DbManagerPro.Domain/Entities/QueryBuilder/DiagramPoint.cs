namespace DbManagerPro.Domain.Entities.QueryBuilder;

/// <summary>
/// Domain entity representing a 2D point for persisting visual diagram coordinates.
/// Used within QueryDefinition to store table positions on the canvas so they are restored in the exact same place when loading a project.
/// </summary>
public class DiagramPoint
{
   // ==========================================
   // 1. COORDINATES
   // ==========================================

   /// <summary>
   /// X coordinate of the saved position.
   /// </summary>
   public double X { get; set; }

   /// <summary>
   /// Y coordinate of the saved position.
   /// </summary>
   public double Y { get; set; }
}