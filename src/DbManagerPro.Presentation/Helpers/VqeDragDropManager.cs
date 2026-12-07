using System;
using System.Collections.Generic;
using DbManagerPro.Presentation.Models.Vqe;
using Microsoft.AspNetCore.Components.Web;

namespace DbManagerPro.Presentation.Helpers;

/// <summary>
/// Manages drag-and-drop and resize interaction state and coordinate calculations
/// for tables and containers within the Visual Query Editor (VQE) diagram canvas.
/// </summary>
public class VqeDragDropManager
{
   // ==========================================
   // 1. CONSTANTS (MINIMUM DIMENSIONS)
   // ==========================================

   private const double MinTableWidth = 200;
   private const double MinTableHeight = 100;
   private const double MinContainerWidth = 400;
   private const double MinContainerHeight = 300;

   // ==========================================
   // 2. ACTIVE TARGET STATE
   // ==========================================

   private VisualTable? _draggingTable;
   private VisualTable? _resizingTable;
   private string? _draggingContainerKey;
   private string? _resizingContainerKey;

   // ==========================================
   // 3. INITIAL POINTER & ELEMENT COORDINATES
   // ==========================================

   // Pointer screen coordinates when the interaction started
   private double _startX;
   private double _startY;

   // Original element position (X, Y)
   private double _initialX;
   private double _initialY;

   // Original element dimensions (Width, Height)
   private double _initialW;
   private double _initialH;

   // ==========================================
   // 4. PUBLIC PROPERTIES
   // ==========================================

   /// <summary>
   /// Returns <c>true</c> if any table or container drag or resize operation is currently active.
   /// </summary>
   public bool IsDraggingState =>
      _draggingTable != null ||
      _resizingTable != null ||
      _draggingContainerKey != null ||
      _resizingContainerKey != null;

   // ==========================================
   // 5. INTERACTION START METHODS
   // ==========================================

   /// <summary>
   /// Begins dragging a visual table across the canvas.
   /// </summary>
   public void StartDragTable(PointerEventArgs e, VisualTable table)
   {
      if (e.Button != 0) return; // Left mouse button only

      Reset();
      _draggingTable = table;
      _startX = e.ClientX;
      _startY = e.ClientY;
      _initialX = table.Position.X;
      _initialY = table.Position.Y;
   }

   /// <summary>
   /// Begins resizing a visual table on the canvas.
   /// </summary>
   public void StartResizeTable(PointerEventArgs e, VisualTable table)
   {
      if (e.Button != 0) return;

      Reset();
      _resizingTable = table;
      _startX = e.ClientX;
      _startY = e.ClientY;
      _initialW = table.Size.Width;
      _initialH = table.Size.Height;
   }

   /// <summary>
   /// Begins dragging a subquery or CTE container across the canvas.
   /// </summary>
   public void StartDragContainer(PointerEventArgs e, string key, VisualContainerState state)
   {
      if (e.Button != 0) return;

      Reset();
      _draggingContainerKey = key;
      _startX = e.ClientX;
      _startY = e.ClientY;
      _initialX = state.X;
      _initialY = state.Y;
   }

   /// <summary>
   /// Begins resizing a subquery or CTE container on the canvas.
   /// </summary>
   public void StartResizeContainer(PointerEventArgs e, string key, VisualContainerState state)
   {
      if (e.Button != 0) return;

      Reset();
      _resizingContainerKey = key;
      _startX = e.ClientX;
      _startY = e.ClientY;
      _initialW = state.Width;
      _initialH = state.Height;
   }

   // ==========================================
   // 6. POINTER MOVE HANDLING
   // ==========================================

   /// <summary>
   /// Recalculates element positions and dimensions based on pointer movement.
   /// Pointer delta is divided by <paramref name="zoomLevel"/> so elements track the cursor accurately
   /// regardless of whether the canvas is zoomed in or out.
   /// </summary>
   public void HandlePointerMove(
      PointerEventArgs e,
      double zoomLevel,
      Dictionary<string, VisualContainerState> containerStates)
   {
      if (!IsDraggingState || (e.ClientX == 0 && e.ClientY == 0))
         return;

      double effectiveZoom = zoomLevel > 0 ? zoomLevel : 1.0;
      double deltaX = (e.ClientX - _startX) / effectiveZoom;
      double deltaY = (e.ClientY - _startY) / effectiveZoom;

      if (_resizingTable != null)
      {
         _resizingTable.Size.Width = Math.Max(MinTableWidth, _initialW + deltaX);
         _resizingTable.Size.Height = Math.Max(MinTableHeight, _initialH + deltaY);
      }
      else if (_draggingTable != null)
      {
         _draggingTable.Position.X = _initialX + deltaX;
         _draggingTable.Position.Y = _initialY + deltaY;
      }
      else if (_resizingContainerKey != null && containerStates.TryGetValue(_resizingContainerKey, out var resState))
      {
         resState.Width = Math.Max(MinContainerWidth, _initialW + deltaX);
         resState.Height = Math.Max(MinContainerHeight, _initialH + deltaY);
      }
      else if (_draggingContainerKey != null && containerStates.TryGetValue(_draggingContainerKey, out var dragState))
      {
         dragState.X = _initialX + deltaX;
         dragState.Y = _initialY + deltaY;
      }
   }

   // ==========================================
   // 7. INTERACTION RESET
   // ==========================================

   /// <summary>
   /// Clears all active drag and resize references when the interaction ends.
   /// </summary>
   public void Reset()
   {
      _draggingTable = null;
      _resizingTable = null;
      _draggingContainerKey = null;
      _resizingContainerKey = null;
   }
}