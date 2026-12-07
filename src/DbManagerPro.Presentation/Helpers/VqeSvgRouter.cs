using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DbManagerPro.Presentation.Models.Vqe;

namespace DbManagerPro.Presentation.Helpers;

/// <summary>
/// Mathematical helper class for calculating anchor coordinates and SVG path geometry
/// for relationship lines (<see cref="VisualRelationship"/>) connecting tables (<see cref="VisualTable"/>)
/// on the Visual Query Editor (VQE) canvas.
/// </summary>
public static class VqeSvgRouter
{
   // ==========================================
   // 1. LAYOUT & ROUTING CONSTANTS
   // ==========================================

   private const double HeaderTopPadding = 30.0;
   private const double VerticalLineSpacing = 16.0;
   private const int MaxVerticalOffsetSlots = 6;

   private const double HorizontalMidSpacing = 12.0;
   private const int MaxMidOffsetSlots = 5;

   // ==========================================
   // 2. ENDPOINT COORDINATE CALCULATION
   // ==========================================

   /// <summary>
   /// Calculates the start and end coordinates <c>(X1, Y1, X2, Y2)</c> for a relationship line connecting two tables.
   /// The line always attaches to the inner facing edges (right edge of the left table to left edge of the right table).
   /// </summary>
   public static (double X1, double Y1, double X2, double Y2) GetLineCoordinates(
      VisualRelationship rel,
      int index,
      IEnumerable<VisualTable> tables)
   {
      if (rel == null || tables == null)
         return (0, 0, 0, 0);

      var tableList = tables as IList<VisualTable> ?? tables.ToList();
      var sourceTable = tableList.FirstOrDefault(t => t.Id == rel.SourceTableId);
      var targetTable = tableList.FirstOrDefault(t => t.Id == rel.TargetTableId);

      if (sourceTable == null || targetTable == null)
         return (0, 0, 0, 0);

      // Stagger vertical attachment points so multiple relationships between the same tables do not overlap
      double yOffset = (index % MaxVerticalOffsetSlots) * VerticalLineSpacing;

      // Offset from the top edge to clear the table header bar
      double sourceY = sourceTable.Position.Y + HeaderTopPadding + yOffset;
      double targetY = targetTable.Position.Y + HeaderTopPadding + yOffset;

      double sourceX;
      double targetX;

      // Determine relative horizontal placement (left vs. right)
      if (sourceTable.Position.X < targetTable.Position.X)
      {
         // Source table is on the left: exit from its right edge, enter target's left edge
         sourceX = sourceTable.Position.X + sourceTable.Size.Width;
         targetX = targetTable.Position.X;
      }
      else
      {
         // Source table is on the right: exit from its left edge, enter target's right edge
         sourceX = sourceTable.Position.X;
         targetX = targetTable.Position.X + targetTable.Size.Width;
      }

      return (sourceX, sourceY, targetX, targetY);
   }

   // ==========================================
   // 3. ORTHOGONAL SVG PATH GENERATION
   // ==========================================

   /// <summary>
   /// Generates an orthogonal (90-degree stepped) SVG <c>path</c> data string (<c>d</c> attribute)
   /// composed exclusively of horizontal and vertical segments.
   /// </summary>
   public static string GetOrthogonalPath(
      VisualRelationship rel,
      int index,
      IEnumerable<VisualTable> tables)
   {
      var coords = GetLineCoordinates(rel, index, tables);

      if (coords == (0, 0, 0, 0))
         return string.Empty;

      // Use InvariantCulture so decimal points are formatted with '.' rather than locale-specific commas
      string x1 = coords.X1.ToString(CultureInfo.InvariantCulture);
      string y1 = coords.Y1.ToString(CultureInfo.InvariantCulture);
      string x2 = coords.X2.ToString(CultureInfo.InvariantCulture);
      string y2 = coords.Y2.ToString(CultureInfo.InvariantCulture);

      // Stagger the vertical bend X-coordinate when multiple relationships run in parallel
      double midOffset = (index % MaxMidOffsetSlots) * HorizontalMidSpacing;
      double midXVal = ((coords.X1 + coords.X2) / 2.0) + midOffset;
      string midX = midXVal.ToString(CultureInfo.InvariantCulture);

      // Path: Move to start (M) -> Horizontal to midpoint (L) -> Vertical to target Y (L) -> Horizontal to target X (L)
      return $"M {x1} {y1} L {midX} {y1} L {midX} {y2} L {x2} {y2}";
   }
}