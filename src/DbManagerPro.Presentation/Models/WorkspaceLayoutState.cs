namespace DbManagerPro.Presentation.Models;

/// <summary>
/// Stores the dimensions, visibility, and maximized states of all panels on the main workspace screen.
/// Persisted to browser LocalStorage to preserve the user's preferred screen layout across sessions.
/// </summary>
public class WorkspaceLayoutState
{
   // ==========================================
   // 1. PANEL DIMENSIONS (IN PIXELS)
   // ==========================================

   /// <summary>
   /// Width of the left sidebar panel (e.g., Object Explorer), in pixels.
   /// </summary>
   public double LeftWidth { get; set; } = 350;

   /// <summary>
   /// Width of the right sidebar panel (e.g., Properties), in pixels.
   /// </summary>
   public double RightWidth { get; set; } = 250;

   /// <summary>
   /// Height of the top workspace panel (e.g., VQE diagram or SQL text editor), in pixels.
   /// </summary>
   public double TopHeight { get; set; } = 400;

   // ==========================================
   // 2. PANEL VISIBILITY (TOGGLE STATES)
   // ==========================================

   /// <summary>
   /// Indicates whether the left sidebar panel is currently open.
   /// </summary>
   public bool IsLeftOpen { get; set; } = true;

   /// <summary>
   /// Indicates whether the right sidebar panel is currently open.
   /// </summary>
   public bool IsRightOpen { get; set; } = false;

   /// <summary>
   /// Indicates whether the top workspace panel (Editor/VQE) is currently open.
   /// </summary>
   public bool IsTopOpen { get; set; } = true;

   /// <summary>
   /// Indicates whether the bottom workspace panel (Results Grid, Messages) is currently open.
   /// </summary>
   public bool IsBottomOpen { get; set; } = true;

   // ==========================================
   // 3. FULLSCREEN / MAXIMIZED STATES
   // ==========================================

   /// <summary>
   /// Indicates whether the top panel is maximized across the entire workspace area.
   /// </summary>
   public bool IsTopMaximized { get; set; } = false;

   /// <summary>
   /// Indicates whether the bottom panel (query results) is maximized across the entire workspace area.
   /// </summary>
   public bool IsBottomMaximized { get; set; } = false;
}