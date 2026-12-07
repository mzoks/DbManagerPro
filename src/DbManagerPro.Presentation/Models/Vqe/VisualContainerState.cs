namespace DbManagerPro.Presentation.Models.Vqe;

/// <summary>
/// UI representation (ViewModel) of the position and dimensions of a subquery or CTE container
/// on the visual diagram canvas. Maintains coordinates required for absolute CSS positioning.
/// </summary>
public class VisualContainerState
{
   // ==========================================
   // 1. POSITION (X, Y COORDINATES)
   // ==========================================

   /// <summary>
   /// Horizontal X coordinate of the container relative to the left edge of the canvas (in pixels).
   /// </summary>
   public double X { get; set; } = 400;

   /// <summary>
   /// Vertical Y coordinate of the container relative to the top edge of the canvas (in pixels).
   /// </summary>
   public double Y { get; set; } = 100;

   // ==========================================
   // 2. DIMENSIONS (WIDTH AND HEIGHT)
   // ==========================================

   /// <summary>
   /// Width of the subquery container (in pixels).
   /// </summary>
   public double Width { get; set; } = 450;

   /// <summary>
   /// Height of the subquery container (in pixels).
   /// </summary>
   public double Height { get; set; } = 350;
}