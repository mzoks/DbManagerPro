namespace DbManagerPro.Presentation.Models.Vqe;

/// <summary>
/// UI representation (ViewModel) of a 2D point on the visual canvas.
/// Used to define X and Y coordinates for elements, SVG relationship connections, and pointer tracking during drag-and-drop operations.
/// </summary>
public class VisualPoint
{
   // ==========================================
   // 1. COORDINATES (IN PIXELS)
   // ==========================================

   /// <summary>
   /// Position along the horizontal (X) axis of the canvas.
   /// </summary>
   public double X { get; set; }

   /// <summary>
   /// Position along the vertical (Y) axis of the canvas.
   /// </summary>
   public double Y { get; set; }
}