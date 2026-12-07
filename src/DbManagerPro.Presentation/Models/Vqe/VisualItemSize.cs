namespace DbManagerPro.Presentation.Models.Vqe;

/// <summary>
/// UI representation (ViewModel) of an element's dimensions on the visual canvas (e.g., a visual table).
/// Stores the width and height required for rendering and calculating relationship attachment points on the diagram.
/// </summary>
public class VisualItemSize
{
   // ==========================================
   // 1. DIMENSIONS (IN PIXELS)
   // ==========================================

   /// <summary>
   /// Width of the visual element on the canvas (defaults to 250px).
   /// </summary>
   public double Width { get; set; } = 250;

   /// <summary>
   /// Height of the visual element on the canvas (defaults to 250px).
   /// </summary>
   public double Height { get; set; } = 250;
}